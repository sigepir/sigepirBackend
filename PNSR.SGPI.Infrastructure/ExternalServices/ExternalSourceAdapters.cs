using System.Text.Json;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Adaptador desacoplado para Curva S oficial (Invierte.pe SSI mensual / SSP).
/// Listo para activar en cuanto OTI/MEF habilite el feed oficial de serie programada/física.
/// </summary>
public sealed class CurvaSOficialAdapter(
    IHttpClientFactory httpClientFactory,
    ILogger<CurvaSOficialAdapter> logger) : ICurvaSOficialClient
{
    public string SourceCode => "SSI_MEF_CURVA_S";

    public async Task<IReadOnlyList<SspCurvaSPayload>> FetchCurvaSByCuiAsync(string cui, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cui)) return [];
        try
        {
            var client = httpClientFactory.CreateClient("InvierteSsiWsClient");
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var anioVigente = today.Year;

            // Ejecutar DEV2 y MES en paralelo para reducir a la mitad la latencia contra MEF
            async Task<string?> PostSsiAsync(string tipo)
            {
                using var form = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["id"] = cui.Trim(),
                    ["tipo"] = tipo
                });
                using var resp = await client.PostAsync("Dashboard/traeDevengSSI", form, ct);
                return resp.IsSuccessStatusCode ? await resp.Content.ReadAsStringAsync(ct) : null;
            }

            var dev2Task = PostSsiAsync("DEV2");
            var mesTask = PostSsiAsync("MES");
            await Task.WhenAll(dev2Task, mesTask);

            var dev2Raw = await dev2Task;
            var raw = await mesTask;

            return ParseCurvaSFromSsiJson(dev2Raw, raw, today);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "CurvaSOficialAdapter: no se pudo consultar serie mensual para CUI {Cui}.", cui);
            return [];
        }
    }

    internal static IReadOnlyList<SspCurvaSPayload> ParseCurvaSFromSsiJson(string? dev2Raw, string? mesRaw, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(mesRaw) || mesRaw.Length <= 2) return [];

        var anioVigente = today.Year;
        var dev2ByYear = new Dictionary<int, (decimal Pim, decimal Dev)>();
        int targetYear = anioVigente;

        if (!string.IsNullOrWhiteSpace(dev2Raw) && dev2Raw.Length > 2)
        {
            using var dev2Doc = JsonDocument.Parse(dev2Raw);
            if (dev2Doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                var rows = dev2Doc.RootElement.EnumerateArray()
                    .Select(r => new
                    {
                        Anio = TryGetInt(r, "NUM_ANIO") ?? 0,
                        Pim = TryGetDecimal(r, "MTO_PIM") ?? 0m,
                        Dev = TryGetDecimal(r, "MTO_DEVEN") ?? 0m
                    })
                    .Where(x => x.Anio > 0)
                    .GroupBy(x => x.Anio)
                    .Select(g => new
                    {
                        Anio = g.Key,
                        Pim = g.Sum(x => x.Pim),
                        Dev = g.Sum(x => x.Dev)
                    })
                    .OrderByDescending(x => x.Anio)
                    .ToList();

                foreach (var r in rows)
                    dev2ByYear[r.Anio] = (r.Pim, r.Dev);

                var chosen = rows.FirstOrDefault(x => x.Anio == anioVigente && (x.Pim > 0m || x.Dev > 0m))
                    ?? rows.FirstOrDefault(x => x.Pim > 0m || x.Dev > 0m);
                if (chosen is not null)
                    targetYear = chosen.Anio;
            }
        }

        using var doc = JsonDocument.Parse(mesRaw);
        if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0) return [];

        var allMonthly = doc.RootElement.EnumerateArray()
            .Select(r => new
            {
                Anio = TryGetInt(r, "NUM_ANIO") ?? 0,
                Mes = TryGetInt(r, "COD_MES") ?? 0,
                Dev = TryGetDecimal(r, "MTO_DEVEN") ?? 0m,
                Prog = TryGetDecimal(r, "MTO_PROG") ?? 0m,
                Act = TryGetDecimal(r, "MTO_ACT") ?? 0m
            })
            .Where(x => x.Anio > 0 && x.Mes is >= 1 and <= 12)
            .ToList();

        if (allMonthly.Count == 0) return [];

        // Si el año elegido en DEV2 aún no tiene filas en MES, usar el último año con serie mensual real
        var yearRows = allMonthly.Where(x => x.Anio == targetYear).ToList();
        if (yearRows.Count == 0)
        {
            var fallbackYear = allMonthly
                .GroupBy(x => x.Anio)
                .OrderByDescending(g => g.Any(x => x.Dev > 0m || x.Prog > 0m || x.Act > 0m))
                .ThenByDescending(g => g.Key)
                .Select(g => g.Key)
                .First();
            targetYear = fallbackYear;
            yearRows = allMonthly.Where(x => x.Anio == targetYear).ToList();
        }

        var monthlyRows = yearRows
            .GroupBy(x => x.Mes)
            .Select(g => new
            {
                Mes = g.Key,
                Dev = g.Sum(x => x.Dev),
                Prog = g.Sum(x => x.Prog > 0m ? x.Prog : x.Act)
            })
            .OrderBy(x => x.Mes)
            .ToList();

        if (monthlyRows.Count == 0) return [];

        decimal pimAnio = 0m;
        if (dev2ByYear.TryGetValue(targetYear, out var dev2Target))
            pimAnio = dev2Target.Pim > 0m ? dev2Target.Pim : dev2Target.Dev;

        var totalDev = monthlyRows.Sum(x => x.Dev);
        var totalProg = monthlyRows.Sum(x => x.Prog);
        var denomFin = pimAnio > 0m ? pimAnio : (totalDev > 0m ? totalDev : 1m);
        var denomProg = totalProg > 0m ? totalProg : denomFin;

        var result = new List<SspCurvaSPayload>();
        decimal acumDev = 0m, acumProg = 0m;
        foreach (var m in monthlyRows)
        {
            acumDev += m.Dev;
            acumProg += m.Prog;
            var finPct = Math.Round(Math.Clamp(acumDev / denomFin * 100m, 0m, 100m), 2);
            var progPct = totalProg > 0m
                ? Math.Round(Math.Clamp(acumProg / denomProg * 100m, 0m, 100m), 2)
                : 0m;
            var lastDay = DateTime.DaysInMonth(targetYear, m.Mes);
            var day = (targetYear == today.Year && m.Mes == today.Month) ? Math.Min(lastDay, today.Day) : lastDay;
            var fecha = new DateOnly(targetYear, m.Mes, day);
            result.Add(new SspCurvaSPayload(fecha, progPct, 0m, finPct));
        }

        return result;
    }

    private static int? TryGetInt(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i)) return i;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var s)) return s;
        return null;
    }

    private static decimal? TryGetDecimal(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d)) return d;
        if (v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), out var s)) return s;
        return null;
    }
}

/// <summary>
/// Adaptador desacoplado para Valorizaciones oficiales desde SSP tipo=8 (listo cuando SSP habilite datos).
/// </summary>
public sealed class SspValorizacionesAdapter(
    ISspMonitoreoClient sspClient,
    ILogger<SspValorizacionesAdapter> logger) : IValorizacionesExternasClient
{
    public string SourceCode => "SSP_TIPO_8";

    public async Task<IReadOnlyList<ValorizacionExternaPayload>> FetchValorizacionesByCuiAsync(string cui, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(cui)) return [];
        try
        {
            var rows = await sspClient.ConsultarSeccionAsync<JsonElement>(
                SspSeccionTipo.Valorizaciones, idProyecto: null, pageNumber: 1, pageSize: 200, ct: ct);

            if (rows.Count == 0)
                return [];

            var list = new List<ValorizacionExternaPayload>();
            foreach (var row in rows)
            {
                var rowCui = row.TryGetProperty("codigoUnificado", out var cEl) ? cEl.ToString()?.Trim() : null;
                if (!string.Equals(rowCui, cui.Trim(), StringComparison.OrdinalIgnoreCase)) continue;

                var num = row.TryGetProperty("numeroValorizacion", out var nEl) ? nEl.ToString() ?? "VAL-01" : "VAL-01";
                var periodo = row.TryGetProperty("periodo", out var pEl) ? pEl.ToString() ?? string.Empty : string.Empty;
                var monto = row.TryGetProperty("monto", out var mEl) && mEl.TryGetDecimal(out var d) ? d : 0m;
                var estado = row.TryGetProperty("estado", out var eEl) ? eEl.ToString() ?? "Registrada" : "Registrada";
                DateOnly? fPago = row.TryGetProperty("fechaPago", out var fpEl) && DateOnly.TryParse(fpEl.GetString(), out var fp) ? fp : null;

                list.Add(new ValorizacionExternaPayload(cui.Trim(), num, periodo, monto, estado, fPago));
            }
            return list;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "SspValorizacionesAdapter: sin datos de valorizaciones para CUI {Cui}.", cui);
            return [];
        }
    }
}

/// <summary>
/// Adaptador desacoplado para Obras Paralizadas Ley 31589 (Invierte.pe / INFOBRAS) que permite
/// migrar desde carga Excel VMCS al endpoint oficial cuando se habilite en producción.
/// </summary>
public sealed class DestrabeFuenteExternaAdapter(
    IHttpClientFactory httpClientFactory,
    ILogger<DestrabeFuenteExternaAdapter> logger) : IDestrabeFuenteExterna
{
    public string SourceCode => "INVIERTE_PARALIZA_LEY31589";

    public async Task<IReadOnlyList<DestrabeExternoPayload>> FetchObrasParalizadasAsync(IEnumerable<string> cuis, CancellationToken ct = default)
    {
        var results = new List<DestrabeExternoPayload>();
        var client = httpClientFactory.CreateClient("InvierteSsiWsClient");

        foreach (var cui in cuis.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct(StringComparer.Ordinal))
        {
            try
            {
                using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = cui.Trim() });
                using var resp = await client.PostAsync("https://ofi5.mef.gob.pe/invierte/paraliza/traeListaParalizaPublico", content, ct);
                if (!resp.IsSuccessStatusCode) continue;

                var raw = await resp.Content.ReadAsStringAsync(ct);
                if (string.IsNullOrWhiteSpace(raw)) continue;

                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.ValueKind != JsonValueKind.Array) continue;

                foreach (var row in doc.RootElement.EnumerateArray())
                {
                    var codInfo = row.TryGetProperty("COD_INFO_OBRAS", out var ci) ? ci.ToString() : null;
                    var motivo = row.TryGetProperty("DES_MOTIVO", out var m) ? m.GetString() : null;
                    DateOnly? fPar = row.TryGetProperty("FEC_PARALIZA", out var fp) && DateOnly.TryParse(fp.GetString(), out var d) ? d : null;
                    decimal? avFis = row.TryGetProperty("VAL_AVANCE_FISICO", out var av) && av.TryGetDecimal(out var dec) ? dec : null;
                    var entidad = row.TryGetProperty("NOM_ENTIDAD", out var ent) ? ent.GetString() : null;

                    results.Add(new DestrabeExternoPayload(cui.Trim(), codInfo, "Paralizada", motivo, fPar, avFis, entidad));
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "DestrabeFuenteExternaAdapter: error consultando paralización para CUI {Cui}.", cui);
            }
        }

        return results;
    }
}
