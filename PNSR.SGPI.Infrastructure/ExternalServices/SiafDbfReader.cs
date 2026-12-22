using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Lector nativo en C# puro (solo lectura, cero bloqueos) de los archivos Visual FoxPro (.DBF) del SIAF-SP:
/// - meta.DBF (ANO_EJE, SEC_EJEC, SEC_FUNC, ACT_PROY)
/// - gasto.DBF (PIA, PIM = PRESUPUEST + MODIFICACI, MONTO_CERT, MONTO_COMP/COMPROMISO, DEVENGADO, GIRADO)
/// - gasto_acumulado.dbf (MES 01..12, DEVENGADO, GIRADO — Curva S Financiera)
/// No requiere drivers FoxPro ODBC/OLEDB de 32 bits en IIS 64-bit y copia cada archivo en modo FileShare.ReadWrite
/// antes de procesarlo para no interferir nunca con el SIAF operativo.
/// </summary>
public static class SiafDbfReader
{
    public static async Task<IReadOnlyList<MefPresupuestoPayload>> ReadPresupuestoAsync(
        SiafDbfOptions opts,
        ISet<string> cuiSet,
        short anio,
        DateOnly fallbackDate,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (!opts.IsConfigured || cuiSet.Count == 0)
            return [];

        var folder = opts.FolderPath.Trim().TrimEnd('\\', '/');
        EnsureSmbConnectionIfNeeded(opts, folder, logger);

        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException($"No se pudo acceder a la carpeta SIAF DBF: '{folder}'.");

        var metaPath = FindFileCaseInsensitive(folder, "meta.dbf")
            ?? throw new FileNotFoundException($"No se encontró 'meta.DBF' en '{folder}'.");
        var gastoPath = FindFileCaseInsensitive(folder, "gasto.dbf")
            ?? throw new FileNotFoundException($"No se encontró 'gasto.DBF' en '{folder}'.");
        var acumPath = FindFileCaseInsensitive(folder, "gasto_acumulado.dbf");

        var fechaCorte = DateOnly.FromDateTime(File.GetLastWriteTime(gastoPath));
        if (fechaCorte.Year < 2000) fechaCorte = fallbackDate;

        var secEjecNorm = NormalizeNumericCode(string.IsNullOrWhiteSpace(opts.SecEjec) ? "001443" : opts.SecEjec);
        var anioStr = anio.ToString(CultureInfo.InvariantCulture);

        var tempDir = Path.Combine(Path.GetTempPath(), $"sigepir_siaf_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var localMeta = await CopyReadOnlySafeAsync(metaPath, tempDir, "meta.dbf", ct);
            var localGasto = await CopyReadOnlySafeAsync(gastoPath, tempDir, "gasto.dbf", ct);
            var localAcum = acumPath is not null
                ? await CopyReadOnlySafeAsync(acumPath, tempDir, "gasto_acumulado.dbf", ct)
                : null;

            // 1. Leer meta.DBF -> mapa SEC_FUNC -> CUI (solo año solicitado, UE 1443 y CUIs de la cartera)
            var secFuncToCui = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ReadDbfRecords(localMeta, ct, row =>
            {
                if (!MatchesYear(row.GetString("ANO_EJE"), anioStr)) return;
                if (!MatchesSecEjec(row.GetString("SEC_EJEC"), secEjecNorm)) return;

                var cui = row.GetString("ACT_PROY").Trim();
                if (cui.Length != 7 || !cui.StartsWith('2') || !cuiSet.Contains(cui)) return;

                var secFunc = NormalizeNumericCode(row.GetString("SEC_FUNC"));
                if (!string.IsNullOrEmpty(secFunc))
                    secFuncToCui[secFunc] = cui;
            });

            if (secFuncToCui.Count == 0)
            {
                logger.LogInformation("SiafDbfReader: 0 metas coincidentes para año {Anio} y UE {Ue} en '{Folder}'.", anio, secEjecNorm, folder);
                return [];
            }

            // 2. Leer gasto.DBF -> agregados anuales (Mes = 0) por CUI
            var annualByCui = new Dictionary<string, AnnualAgg>(StringComparer.OrdinalIgnoreCase);
            ReadDbfRecords(localGasto, ct, row =>
            {
                if (!MatchesYear(row.GetString("ANO_EJE"), anioStr)) return;
                if (!MatchesSecEjec(row.GetString("SEC_EJEC"), secEjecNorm)) return;

                var secFunc = NormalizeNumericCode(row.GetString("SEC_FUNC"));
                if (!secFuncToCui.TryGetValue(secFunc, out var cui)) return;

                var pia = row.GetDecimal("PRESUPUEST", "PRESUPUESTO");
                var mod = row.GetDecimal("MODIFICACI", "MODIFICACION");
                var cert = row.GetDecimal("MONTO_CERT", "MONTO_CERTIFICADO");
                var compAnual = row.GetDecimal("MONTO_COMP", "MONTO_COMPROMETIDO_ANUAL");
                var compFallback = row.GetDecimal("COMPROMISO");
                var dev = row.GetDecimal("DEVENGADO");
                var gir = row.GetDecimal("GIRADO");

                if (!annualByCui.TryGetValue(cui, out var agg))
                {
                    agg = new AnnualAgg();
                    annualByCui[cui] = agg;
                }

                agg.Pia += pia;
                agg.Pim += pia + mod;
                agg.Certificado += cert;
                agg.Comprometido += compAnual > 0m ? compAnual : compFallback;
                agg.Devengado += dev;
                agg.Girado += gir;
            });

            var results = new List<MefPresupuestoPayload>(annualByCui.Count * 2);
            foreach (var (cui, agg) in annualByCui)
            {
                results.Add(new MefPresupuestoPayload(
                    Cui: cui,
                    Anio: anio,
                    Mes: 0,
                    Pia: Math.Round(agg.Pia, 2),
                    Pim: Math.Round(agg.Pim, 2),
                    Certificado: Math.Round(agg.Certificado, 2),
                    Comprometido: Math.Round(agg.Comprometido, 2),
                    Devengado: Math.Round(agg.Devengado, 2),
                    Girado: Math.Round(agg.Girado, 2),
                    EstadoSsi: "SIAF_OGEI",
                    FechaCorte: fechaCorte));
            }

            // 3. Leer gasto_acumulado.dbf -> devengado y girado mensual (Mes = 1..12)
            if (localAcum is not null)
            {
                var monthlyByKey = new Dictionary<(string Cui, short Mes), (decimal Dev, decimal Gir)>();
                ReadDbfRecords(localAcum, ct, row =>
                {
                    if (!MatchesYear(row.GetString("ANO_EJE"), anioStr)) return;
                    if (!MatchesSecEjec(row.GetString("SEC_EJEC"), secEjecNorm)) return;

                    var secFunc = NormalizeNumericCode(row.GetString("SEC_FUNC"));
                    if (!secFuncToCui.TryGetValue(secFunc, out var cui)) return;

                    var mesRaw = row.GetString("MES").Trim();
                    if (!short.TryParse(mesRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var mes) || mes is < 1 or > 12)
                        return;

                    var dev = row.GetDecimal("DEVENGADO");
                    var gir = row.GetDecimal("GIRADO");

                    var key = (cui, mes);
                    monthlyByKey.TryGetValue(key, out var prev);
                    monthlyByKey[key] = (prev.Dev + dev, prev.Gir + gir);
                });

                foreach (var ((cui, mes), totals) in monthlyByKey)
                {
                    results.Add(new MefPresupuestoPayload(
                        Cui: cui,
                        Anio: anio,
                        Mes: mes,
                        Pia: 0m,
                        Pim: 0m,
                        Certificado: 0m,
                        Comprometido: 0m,
                        Devengado: Math.Round(totals.Dev, 2),
                        Girado: Math.Round(totals.Gir, 2),
                        EstadoSsi: "SIAF_OGEI",
                        FechaCorte: fechaCorte));
                }
            }

            logger.LogInformation(
                "SiafDbfReader: lectura completada para año {Anio} desde '{Folder}' -> {Cuis} CUIs anuales, {TotalRows} filas (corte {FechaCorte}).",
                anio, folder, annualByCui.Count, results.Count, fechaCorte);

            return results;
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
            catch
            {
                // Ignorar errores de limpieza en carpeta temporal
            }
        }
    }

    private static async Task<string> CopyReadOnlySafeAsync(string sourcePath, string tempDir, string destFileName, CancellationToken ct)
    {
        var destPath = Path.Combine(tempDir, destFileName);
        await using var src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 131072, useAsync: true);
        await using var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 131072, useAsync: true);
        await src.CopyToAsync(dst, 131072, ct);
        return destPath;
    }

    private static string? FindFileCaseInsensitive(string folder, string fileName)
    {
        var direct = Path.Combine(folder, fileName);
        if (File.Exists(direct)) return direct;

        foreach (var path in Directory.EnumerateFiles(folder))
        {
            if (string.Equals(Path.GetFileName(path), fileName, StringComparison.OrdinalIgnoreCase))
                return path;
        }

        return null;
    }

    private static void ReadDbfRecords(string filePath, CancellationToken ct, Action<DbfRowAccessor> onRow)
    {
        using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 131072);
        var header = new byte[32];
        if (fs.Read(header, 0, 32) < 32)
            throw new InvalidDataException($"Archivo DBF inválido o vacío: '{Path.GetFileName(filePath)}'.");

        var recordCount = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(4, 4));
        var headerLength = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(8, 2));
        var recordLength = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(10, 2));

        if (recordCount == 0 || recordLength <= 1 || headerLength < 33)
            return;

        var fields = new Dictionary<string, DbfFieldDef>(StringComparer.OrdinalIgnoreCase);
        var fieldBuf = new byte[32];
        var currentOffset = 1; // Byte 0 de cada registro es el flag de borrado ('*' o ' ')

        while (fs.Position + 32 <= headerLength)
        {
            var firstByte = fs.ReadByte();
            if (firstByte < 0 || firstByte == 0x0D) break;

            fieldBuf[0] = (byte)firstByte;
            if (fs.Read(fieldBuf, 1, 31) < 31) break;

            var nameEnd = Array.IndexOf(fieldBuf, (byte)0, 0, 11);
            var nameLen = nameEnd >= 0 ? nameEnd : 11;
            var name = Encoding.ASCII.GetString(fieldBuf, 0, nameLen).Trim();
            var type = (char)fieldBuf[11];
            var length = fieldBuf[16];
            var decimals = fieldBuf[17];

            if (!string.IsNullOrEmpty(name) && length > 0)
            {
                fields[name] = new DbfFieldDef(name, type, currentOffset, length, decimals);
            }

            currentOffset += length;
        }

        fs.Seek(headerLength, SeekOrigin.Begin);
        var recordBuf = new byte[recordLength];
        var accessor = new DbfRowAccessor(fields, recordBuf);

        for (uint i = 0; i < recordCount; i++)
        {
            if ((i & 0x3FFF) == 0) ct.ThrowIfCancellationRequested();

            var read = ReadExact(fs, recordBuf);
            if (read < recordLength) break;

            // 0x1A = EOF marker en dBase/FoxPro; 0x2A ('*') = registro eliminado
            if (recordBuf[0] == 0x1A) break;
            if (recordBuf[0] == (byte)'*') continue;

            onRow(accessor);
        }
    }

    private static int ReadExact(Stream stream, byte[] buffer)
    {
        var total = 0;
        while (total < buffer.Length)
        {
            var n = stream.Read(buffer, total, buffer.Length - total);
            if (n == 0) break;
            total += n;
        }
        return total;
    }

    private static bool MatchesYear(string rawYear, string expectedYear)
    {
        var trimmed = rawYear.Trim();
        return string.Equals(trimmed, expectedYear, StringComparison.Ordinal);
    }

    private static bool MatchesSecEjec(string rawSecEjec, string expectedNorm)
        => string.Equals(NormalizeNumericCode(rawSecEjec), expectedNorm, StringComparison.Ordinal);

    private static string NormalizeNumericCode(string raw)
    {
        var trimmed = raw.Trim().TrimStart('0');
        return trimmed.Length == 0 && raw.Trim().Length > 0 ? "0" : trimmed;
    }

    private static void EnsureSmbConnectionIfNeeded(SiafDbfOptions opts, string folderPath, ILogger logger)
    {
        if (!OperatingSystem.IsWindows()) return;
        if (!folderPath.StartsWith(@"\\", StringComparison.Ordinal)) return;
        if (string.IsNullOrWhiteSpace(opts.Username)) return;

        var shareRoot = !string.IsNullOrWhiteSpace(opts.ShareRoot)
            ? opts.ShareRoot.Trim().TrimEnd('\\')
            : ExtractUncShareRoot(folderPath);

        if (string.IsNullOrWhiteSpace(shareRoot)) return;

        var fullUser = !string.IsNullOrWhiteSpace(opts.Domain) && !opts.Username.Contains('\\') && !opts.Username.Contains('@')
            ? $"{opts.Domain.Trim()}\\{opts.Username.Trim()}"
            : opts.Username.Trim();

        var resource = new NetResource
        {
            Scope = 2, // RESOURCE_GLOBALNET
            ResourceType = 1, // RESOURCETYPE_DISK
            DisplayType = 3, // RESOURCEDISPLAYTYPE_SHARE
            RemoteName = shareRoot
        };

        var rc = WNetAddConnection2W(ref resource, opts.Password, fullUser, 0);
        // 0 = OK, 85 = ERROR_ALREADY_ASSIGNED, 1219 = ERROR_SESSION_CREDENTIAL_CONFLICT (sesión ya activa)
        if (rc is not 0 and not 85 and not 1219)
        {
            logger.LogWarning("SiafDbfReader: WNetAddConnection2W hacia '{Share}' devolvió código Win32 {Code}.", shareRoot, rc);
        }
    }

    internal static string? ExtractUncShareRoot(string uncPath)
    {
        if (!uncPath.StartsWith(@"\\", StringComparison.Ordinal)) return null;
        var parts = uncPath[2..].Split('\\', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 ? $@"\\{parts[0]}\{parts[1]}" : null;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NetResource
    {
        public int Scope;
        public int ResourceType;
        public int DisplayType;
        public int Usage;
        public string? LocalName;
        public string? RemoteName;
        public string? Comment;
        public string? Provider;
    }

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    private static extern int WNetAddConnection2W(ref NetResource netResource, string? password, string? username, int flags);

    private sealed class AnnualAgg
    {
        public decimal Pia;
        public decimal Pim;
        public decimal Certificado;
        public decimal Comprometido;
        public decimal Devengado;
        public decimal Girado;
    }

    private readonly record struct DbfFieldDef(string Name, char Type, int Offset, int Length, int Decimals);

    private sealed class DbfRowAccessor(Dictionary<string, DbfFieldDef> fields, byte[] record)
    {
        public string GetString(string name, string? altName = null)
        {
            if (!TryGetField(name, altName, out var def)) return string.Empty;
            if (def.Offset + def.Length > record.Length) return string.Empty;

            return def.Type switch
            {
                'I' when def.Length == 4 => BinaryPrimitives.ReadInt32LittleEndian(record.AsSpan(def.Offset, 4)).ToString(CultureInfo.InvariantCulture),
                _ => Encoding.Latin1.GetString(record, def.Offset, def.Length).Trim()
            };
        }

        public decimal GetDecimal(string name, string? altName = null)
        {
            if (!TryGetField(name, altName, out var def)) return 0m;
            if (def.Offset + def.Length > record.Length) return 0m;

            switch (def.Type)
            {
                case 'Y' when def.Length == 8:
                    return BinaryPrimitives.ReadInt64LittleEndian(record.AsSpan(def.Offset, 8)) / 10000m;
                case 'I' when def.Length == 4:
                    return BinaryPrimitives.ReadInt32LittleEndian(record.AsSpan(def.Offset, 4));
                case 'B' when def.Length == 8:
                    var dbl = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(record.AsSpan(def.Offset, 8)));
                    return double.IsFinite(dbl) ? (decimal)dbl : 0m;
                default:
                    var text = Encoding.ASCII.GetString(record, def.Offset, def.Length).Trim();
                    if (text.Length == 0) return 0m;
                    return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var val) ? val : 0m;
            }
        }

        private bool TryGetField(string name, string? altName, out DbfFieldDef def)
        {
            if (fields.TryGetValue(name, out def)) return true;
            if (altName is not null && fields.TryGetValue(altName, out def)) return true;
            return false;
        }
    }
}
