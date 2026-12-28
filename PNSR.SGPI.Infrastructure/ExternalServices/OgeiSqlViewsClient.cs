using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.ValueObjects;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Adaptador SQL Server de solo lectura para consumir las 3 vistas curadas de OGEI-MVCS (SIAF y SIGA):
/// - dbo.vw_SIGEPIR_SIAF_Presupuesto
/// - dbo.vw_SIGEPIR_SIAF_DevengadoMensual
/// - dbo.vw_SIGEPIR_SIGA_ContratosProcesos
/// </summary>
public sealed partial class OgeiSqlViewsClient(
    IOptions<OgeiDataViewsOptions> options,
    TimeProvider timeProvider,
    ILogger<OgeiSqlViewsClient> logger) : ISiafOgeiViewClient, ISigaOgeiViewClient
{
    bool ISiafOgeiViewClient.IsEnabled =>
        options.Value.Enabled && (options.Value.SiafDbf.IsConfigured || !string.IsNullOrWhiteSpace(options.Value.ConnectionString));

    bool ISigaOgeiViewClient.IsEnabled =>
        options.Value.Enabled && !string.IsNullOrWhiteSpace(options.Value.EffectiveSigaConnectionString);

    public bool IsEnabled =>
        options.Value.Enabled && (options.Value.SiafDbf.IsConfigured || !string.IsNullOrWhiteSpace(options.Value.ConnectionString));

    public async Task<IReadOnlyList<MefPresupuestoPayload>> FetchPresupuestoAsync(
        IEnumerable<string> cuis,
        short anio,
        CancellationToken ct = default)
    {
        if (!IsEnabled)
        {
            logger.LogInformation("OgeiSqlViewsClient deshabilitado (OgeiDataViews:Enabled=false o ConnectionString vacío).");
            return [];
        }

        var cuiSet = cuis.Where(c => Cui.TryCreate(c, out _)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (cuiSet.Count == 0) return [];

        var cfg = options.Value;
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        // Si está habilitada la lectura directa de archivos Visual FoxPro (.DBF) de SIAF, tiene prioridad
        if (cfg.SiafDbf.IsConfigured)
        {
            return await SiafDbfReader.ReadPresupuestoAsync(cfg.SiafDbf, cuiSet, anio, today, logger, ct);
        }

        var annualView = QuoteSafeViewName(cfg.SiafPresupuestoView);
        var monthlyView = QuoteSafeViewName(cfg.SiafDevengadoMensualView);
        var results = new List<MefPresupuestoPayload>();

        await using var conn = new SqlConnection(cfg.ConnectionString);
        await conn.OpenAsync(ct);

        // 1. Vista anual (Mes = 0) — READ UNCOMMITTED para no tomar ni esperar bloqueos en BD productiva OGEI
        var annualSql = $"""
            SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
            SELECT Cui, AnioEje, Pia, Pim, Certificado, CompromisoAnual, Devengado, Girado, FechaCorte
            FROM {annualView}
            WHERE AnioEje = @Anio
            """;
        await using (var cmd = new SqlCommand(annualSql, conn) { CommandTimeout = Math.Clamp(cfg.CommandTimeoutSeconds, 10, 300) })
        {
            cmd.Parameters.Add("@Anio", SqlDbType.SmallInt).Value = anio;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var cui = ReadString(reader, "Cui");
                if (string.IsNullOrWhiteSpace(cui) || !cuiSet.Contains(cui)) continue;

                results.Add(new MefPresupuestoPayload(
                    Cui: cui,
                    Anio: ReadShort(reader, "AnioEje", anio),
                    Mes: 0,
                    Pia: ReadDecimal(reader, "Pia"),
                    Pim: ReadDecimal(reader, "Pim"),
                    Certificado: ReadDecimal(reader, "Certificado"),
                    Comprometido: ReadDecimal(reader, "CompromisoAnual"),
                    Devengado: ReadDecimal(reader, "Devengado"),
                    Girado: ReadDecimal(reader, "Girado"),
                    EstadoSsi: "SIAF_OGEI",
                    FechaCorte: ReadDateOnly(reader, "FechaCorte") ?? today));
            }
        }

        // 2. Vista mensual (Mes = 1..12)
        var monthlySql = $"""
            SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
            SELECT Cui, AnioEje, MesEje, DevengadoMes, GiradoMes
            FROM {monthlyView}
            WHERE AnioEje = @Anio
            """;
        try
        {
            await using var cmd = new SqlCommand(monthlySql, conn) { CommandTimeout = Math.Clamp(cfg.CommandTimeoutSeconds, 10, 300) };
            cmd.Parameters.Add("@Anio", SqlDbType.SmallInt).Value = anio;
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                var cui = ReadString(reader, "Cui");
                var mes = ReadShort(reader, "MesEje", 0);
                if (string.IsNullOrWhiteSpace(cui) || !cuiSet.Contains(cui) || mes is < 1 or > 12) continue;

                results.Add(new MefPresupuestoPayload(
                    Cui: cui,
                    Anio: ReadShort(reader, "AnioEje", anio),
                    Mes: mes,
                    Pia: 0m,
                    Pim: 0m,
                    Certificado: 0m,
                    Comprometido: 0m,
                    Devengado: ReadDecimal(reader, "DevengadoMes"),
                    Girado: ReadDecimal(reader, "GiradoMes"),
                    EstadoSsi: "SIAF_OGEI",
                    FechaCorte: today));
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo consultar la vista mensual SIAF ({View}); se conservan los acumulados anuales.", cfg.SiafDevengadoMensualView);
        }

        return results;
    }

    public async Task<IReadOnlyList<SigaContratoProcesoPayload>> FetchContratosProcesosAsync(
        IEnumerable<string> cuis,
        short anio,
        CancellationToken ct = default)
    {
        var cfg = options.Value;
        var sigaConnStr = cfg.EffectiveSigaConnectionString;
        if (!cfg.Enabled || string.IsNullOrWhiteSpace(sigaConnStr))
        {
            logger.LogInformation("OgeiSqlViewsClient SIGA deshabilitado (OgeiDataViews:Enabled=false o SigaConnectionString/ConnectionString vacío).");
            return [];
        }

        var cuiSet = cuis.Where(c => Cui.TryCreate(c, out _)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (cuiSet.Count == 0) return [];

        var sigaView = QuoteSafeViewName(cfg.SigaContratosProcesosView);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var results = new List<SigaContratoProcesoPayload>();

        await using var conn = new SqlConnection(sigaConnStr);
        await conn.OpenAsync(ct);

        // READ UNCOMMITTED evita esperar bloqueos de escritura de usuarios activos del SIGA (SRV_SIGAMEF)
        var sql = $"""
            SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
            SELECT *
            FROM {sigaView}
            WHERE AnioEje >= @AnioMin
            """;

        await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = Math.Clamp(cfg.CommandTimeoutSeconds, 10, 300) };
        cmd.Parameters.Add("@AnioMin", SqlDbType.SmallInt).Value = (short)(anio - 1);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var hasRucCol = HasColumn(reader, "RucProveedor");

        while (await reader.ReadAsync(ct))
        {
            var cui = ReadString(reader, "Cui");
            if (string.IsNullOrWhiteSpace(cui) || !cuiSet.Contains(cui)) continue;

            results.Add(new SigaContratoProcesoPayload(
                Cui: cui,
                AnioEje: ReadShort(reader, "AnioEje", anio),
                TipoDocumento: ReadString(reader, "TipoDocumento") ?? "CONTRATO",
                NumeroDocumento: ReadString(reader, "NumeroContratoOrden") ?? string.Empty,
                NomenclaturaProceso: ReadString(reader, "NomenclaturaProceso"),
                Proveedor: ReadString(reader, "Proveedor"),
                MontoContratado: ReadDecimal(reader, "MontoContratado"),
                Estado: ReadString(reader, "Estado") ?? "VIGENTE",
                FechaInicio: ReadDateOnly(reader, "FechaInicio"),
                FechaFin: ReadDateOnly(reader, "FechaFin"),
                FechaCorte: today,
                RucProveedor: hasRucCol ? ReadString(reader, "RucProveedor") : null));
        }

        return results;
    }

    internal static string QuoteSafeViewName(string rawName)
    {
        var clean = (rawName ?? string.Empty).Trim().Replace("[", string.Empty).Replace("]", string.Empty);
        if (!SafeTwoPartNameRegex().IsMatch(clean))
            throw new InvalidOperationException($"Nombre de vista SQL inválido en OgeiDataViews: '{rawName}'. Use formato 'esquema.vista'.");

        var parts = clean.Split('.');
        return parts.Length == 2 ? $"[{parts[0]}].[{parts[1]}]" : $"[dbo].[{parts[0]}]";
    }

    private static bool HasColumn(SqlDataReader r, string col)
    {
        for (var i = 0; i < r.FieldCount; i++)
        {
            if (string.Equals(r.GetName(i), col, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static string? ReadString(SqlDataReader r, string col)
    {
        var ord = r.GetOrdinal(col);
        return r.IsDBNull(ord) ? null : Convert.ToString(r.GetValue(ord))?.Trim();
    }

    private static short ReadShort(SqlDataReader r, string col, short fallback)
    {
        var ord = r.GetOrdinal(col);
        return r.IsDBNull(ord) ? fallback : Convert.ToInt16(r.GetValue(ord));
    }

    private static decimal ReadDecimal(SqlDataReader r, string col)
    {
        var ord = r.GetOrdinal(col);
        return r.IsDBNull(ord) ? 0m : Convert.ToDecimal(r.GetValue(ord));
    }

    private static DateOnly? ReadDateOnly(SqlDataReader r, string col)
    {
        var ord = r.GetOrdinal(col);
        if (r.IsDBNull(ord)) return null;
        var val = r.GetValue(ord);
        return val switch
        {
            DateOnly d => d,
            DateTime dt => DateOnly.FromDateTime(dt),
            string s when DateOnly.TryParse(s, out var parsed) => parsed,
            _ => null
        };
    }

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)?$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeTwoPartNameRegex();
}
