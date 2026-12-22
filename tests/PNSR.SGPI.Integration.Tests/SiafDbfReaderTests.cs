using System.Buffers.Binary;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.ExternalServices;
using Xunit;

namespace PNSR.SGPI.Integration.Tests;

public sealed class SiafDbfReaderTests
{
    [Fact]
    public async Task ReadPresupuestoAsync_AggregatesAnnualAndMonthlyAndSkipsDeletedRows()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"siaf_dbf_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            // 1. meta.DBF: 2 metas para CUI 2259273 (UE 001443, año 2026) + 1 borrada + 1 otra UE
            WriteDbf(
                Path.Combine(tempDir, "meta.DBF"),
                [("ANO_EJE", 'C', 4), ("SEC_EJEC", 'C', 6), ("SEC_FUNC", 'C', 4), ("ACT_PROY", 'C', 7)],
                [
                    (false, ["2026", "001443", "0015", "2259273"]),
                    (false, ["2026", "001443", "0016", "2259273"]),
                    (true,  ["2026", "001443", "0017", "2259273"]), // borrada en FoxPro ('*')
                    (false, ["2026", "009999", "0018", "2259273"]), // otra UE
                ]);

            // 2. gasto.DBF: 2 registros activos + 1 en meta borrada
            WriteDbf(
                Path.Combine(tempDir, "gasto.DBF"),
                [
                    ("ANO_EJE", 'C', 4),
                    ("SEC_EJEC", 'C', 6),
                    ("SEC_FUNC", 'C', 4),
                    ("PRESUPUEST", 'N', 15),
                    ("MODIFICACI", 'N', 15),
                    ("MONTO_CERT", 'N', 15),
                    ("MONTO_COMP", 'N', 15),
                    ("COMPROMISO", 'N', 15),
                    ("DEVENGADO", 'N', 15),
                    ("GIRADO", 'N', 15),
                ],
                [
                    (false, ["2026", "001443", "0015", "100000.00", "50000.00", "120000.00", "110000.00", "0.00", "80000.50", "75000.00"]),
                    (false, ["2026", "1443",   "16",   "20000.00",  "-5000.00", "15000.00",  "0.00",      "12000.00", "10000.25", "10000.25"]),
                    (false, ["2026", "001443", "0017", "999999.00", "0.00",     "0.00",      "0.00",      "0.00", "0.00", "0.00"]), // meta borrada
                    (true,  ["2026", "001443", "0015", "500000.00", "0.00",     "0.00",      "0.00",      "0.00", "0.00", "0.00"]), // gasto borrado
                ]);

            // 3. gasto_acumulado.dbf: meses 01 y 02
            WriteDbf(
                Path.Combine(tempDir, "gasto_acumulado.dbf"),
                [
                    ("ANO_EJE", 'C', 4),
                    ("SEC_EJEC", 'C', 6),
                    ("SEC_FUNC", 'C', 4),
                    ("MES", 'C', 2),
                    ("DEVENGADO", 'N', 15),
                    ("GIRADO", 'N', 15),
                ],
                [
                    (false, ["2026", "001443", "0015", "01", "30000.00", "25000.00"]),
                    (false, ["2026", "001443", "0016", "01", "10000.25", "10000.25"]),
                    (false, ["2026", "001443", "0015", "02", "50000.50", "50000.00"]),
                ]);

            var opts = new SiafDbfOptions
            {
                Enabled = true,
                FolderPath = tempDir,
                SecEjec = "001443"
            };

            var rows = await SiafDbfReader.ReadPresupuestoAsync(
                opts,
                new HashSet<string>(["2259273"]),
                2026,
                new DateOnly(2026, 12, 22),
                NullLogger.Instance);

            Assert.Equal(3, rows.Count);

            var annual = Assert.Single(rows, r => r.Mes == 0);
            Assert.Equal("2259273", annual.Cui);
            Assert.Equal(120000.00m, annual.Pia);
            Assert.Equal(165000.00m, annual.Pim); // 100k+50k + 20k-5k
            Assert.Equal(135000.00m, annual.Certificado);
            Assert.Equal(122000.00m, annual.Comprometido); // 110k + fallback 12k
            Assert.Equal(90000.75m, annual.Devengado);
            Assert.Equal(85000.25m, annual.Girado);
            Assert.Equal("SIAF_OGEI", annual.EstadoSsi);

            var mes1 = Assert.Single(rows, r => r.Mes == 1);
            Assert.Equal(40000.25m, mes1.Devengado);
            Assert.Equal(35000.25m, mes1.Girado);

            var mes2 = Assert.Single(rows, r => r.Mes == 2);
            Assert.Equal(50000.50m, mes2.Devengado);
            Assert.Equal(50000.00m, mes2.Girado);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void ExtractUncShareRoot_ParsesShareCorrectly()
    {
        Assert.Equal(
            @"\\192.168.74.170\siaf_sp$",
            SiafDbfReader.ExtractUncShareRoot(@"\\192.168.74.170\siaf_sp$\SIAF_VFP\DATA"));
    }

    private static void WriteDbf(
        string path,
        IReadOnlyList<(string Name, char Type, byte Length)> fields,
        IReadOnlyList<(bool Deleted, string[] Values)> records)
    {
        var headerLen = (ushort)(32 + fields.Count * 32 + 1);
        var recordLen = (ushort)(1 + fields.Sum(f => f.Length));

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        var header = new byte[32];
        header[0] = 0x30; // Visual FoxPro
        header[1] = 26;
        header[2] = 12;
        header[3] = 21;
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(4, 4), (uint)records.Count);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(8, 2), headerLen);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(10, 2), recordLen);
        fs.Write(header);

        foreach (var (name, type, length) in fields)
        {
            var desc = new byte[32];
            var nameBytes = Encoding.ASCII.GetBytes(name);
            Array.Copy(nameBytes, desc, Math.Min(nameBytes.Length, 11));
            desc[11] = (byte)type;
            desc[16] = length;
            fs.Write(desc);
        }

        fs.WriteByte(0x0D); // End of header

        foreach (var (deleted, values) in records)
        {
            fs.WriteByte(deleted ? (byte)'*' : (byte)' ');
            for (var i = 0; i < fields.Count; i++)
            {
                var (_, type, length) = fields[i];
                var raw = values[i];
                var padded = type == 'N'
                    ? raw.PadLeft(length, ' ')
                    : raw.PadRight(length, ' ');
                var bytes = Encoding.ASCII.GetBytes(padded[..length]);
                fs.Write(bytes);
            }
        }

        fs.WriteByte(0x1A); // EOF
    }
}
