using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.ValueObjects;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Cliente oficial de Datos Abiertos del MEF (CKAN Datastore + respaldo JSON de InvierteWS/SSI + carga controlada CSV) — Decisión D2.
/// </summary>
public sealed class MefPublicDataClient(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<MefPublicDataClient> logger) : IMefPublicDataClient
{
    public async Task<IReadOnlyList<MefPresupuestoPayload>> FetchFromCkanAsync(
        IEnumerable<string> cuis,
        short anio,
        CancellationToken ct = default)
    {
        var cuiSet = cuis.Where(c => Cui.TryCreate(c, out _)).ToHashSet();
        if (cuiSet.Count == 0) return [];

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var results = new List<MefPresupuestoPayload>();
        var resourceId = configuration["ExternalApis:MefCkanGastoResourceId"];

        if (!string.IsNullOrWhiteSpace(resourceId))
        {
            var client = httpClientFactory.CreateClient("MefDatosAbiertosClient");
            foreach (var cui in cuiSet)
            {
                try
                {
                    var url = $"DatosAbiertos/v1/datastore_search?resource_id={Uri.EscapeDataString(resourceId)}&q={Uri.EscapeDataString(cui)}&limit=100";
                    using var doc = await client.GetFromJsonAsync<JsonDocument>(url, ct);
                    if (doc is null || !doc.RootElement.TryGetProperty("result", out var res)
                        || !res.TryGetProperty("records", out var records))
                        continue;

                    decimal pia = 0, pim = 0, cert = 0, comp = 0, dev = 0, gir = 0;
                    var matched = false;

                    foreach (var rec in records.EnumerateArray())
                    {
                        var prod = rec.TryGetProperty("PRODUCTO_PROYECTO", out var pp) ? pp.GetString() : null;
                        if (!string.Equals(prod?.Trim(), cui, StringComparison.Ordinal)) continue;
                        matched = true;
                        pia += ReadDecimal(rec, "MONTO_PIA");
                        pim += ReadDecimal(rec, "MONTO_PIM");
                        cert += ReadDecimal(rec, "MONTO_CERTIFICADO");
                        comp += ReadDecimal(rec, "MONTO_COMPROMETIDO_ANUAL");
                        dev += ReadDecimal(rec, "MONTO_DEVENGADO");
                        gir += ReadDecimal(rec, "MONTO_GIRADO");
                    }

                    if (matched)
                    {
                        results.Add(new MefPresupuestoPayload(cui, anio, 0, pia, pim, cert, comp, dev, gir, "ACTIVO", today));
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Error consultando CKAN Datos Abiertos MEF para CUI {Cui}", cui);
                }
            }
        }

        // Si CKAN no está configurado o no devolvió resultados, consultar en vivo los servicios JSON de OGEI-MVCS / SSI InvierteWS
        if (results.Count == 0 && httpClientFactory is not null)
        {
            try
            {
                var ogeiClient = httpClientFactory.CreateClient("PortalGisMvcsClient");
                var invUrl = $"OGEI/Mapa_Inversiones_MEF/MapServer/0/query?where={Uri.EscapeDataString("programa='PNSR'")}&outFields=producto_proyecto,estado,subestado,monto_pia,monto_pim,monto_certificado,monto_comprometido_anual,monto_devengado,monto_girado&returnGeometry=false&resultRecordCount=1000&f=json";
                using var doc = await ogeiClient.GetFromJsonAsync<JsonDocument>(invUrl, ct);
                if (doc is not null && doc.RootElement.TryGetProperty("features", out var features) && features.ValueKind == JsonValueKind.Array)
                {
                    foreach (var feat in features.EnumerateArray())
                    {
                        if (!feat.TryGetProperty("attributes", out var attr)) continue;
                        var cuiRaw = ReadString(attr, "producto_proyecto");
                        if (string.IsNullOrWhiteSpace(cuiRaw) || !cuiSet.Contains(cuiRaw)) continue;

                        results.Add(new MefPresupuestoPayload(
                            Cui: cuiRaw,
                            Anio: anio,
                            Mes: 0,
                            Pia: ReadDecimal(attr, "monto_pia"),
                            Pim: ReadDecimal(attr, "monto_pim"),
                            Certificado: ReadDecimal(attr, "monto_certificado"),
                            Comprometido: ReadDecimal(attr, "monto_comprometido_anual"),
                            Devengado: ReadDecimal(attr, "monto_devengado"),
                            Girado: ReadDecimal(attr, "monto_girado"),
                            EstadoSsi: ReadString(attr, "subestado") ?? ReadString(attr, "estado") ?? "ACTIVO",
                            FechaCorte: today));
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "No se pudo consultar el respaldo presupuestal SIAF desde OGEI-MVCS.");
            }
        }

        return results;
    }

    /// <summary>
    /// Adaptador de carga controlada por archivo CSV oficial del MEF (respaldo operativo D2).
    /// Columnas esperadas: CUI,ANIO,MES,PIA,PIM,CERTIFICADO,COMPROMETIDO,DEVENGADO,GIRADO[,ESTADO_SSI]
    /// </summary>
    public async Task<IReadOnlyList<MefPresupuestoPayload>> ParseCsvAsync(Stream csvStream, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var list = new List<MefPresupuestoPayload>();
        using var reader = new StreamReader(csvStream, leaveOpen: true);

        var headerLine = await reader.ReadLineAsync(ct);
        if (string.IsNullOrWhiteSpace(headerLine)) return list;

        var sep = headerLine.Contains(';') ? ';' : ',';

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var cols = line.Split(sep);
            if (cols.Length < 8) continue;

            var cui = cols[0].Trim().Trim('"');
            if (!Cui.TryCreate(cui, out _)) continue;

            short.TryParse(cols[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var anio);
            short.TryParse(cols[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var mes);
            decimal.TryParse(cols[3].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var pia);
            decimal.TryParse(cols[4].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var pim);
            decimal.TryParse(cols[5].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var cert);
            decimal.TryParse(cols[6].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var comp);
            decimal.TryParse(cols[7].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var dev);
            decimal gir = 0;
            if (cols.Length > 8) decimal.TryParse(cols[8].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out gir);
            var estadoSsi = cols.Length > 9 ? cols[9].Trim().Trim('"') : "ACTIVO";

            if (anio is < 2000 or > 2100) anio = (short)today.Year;
            if (mes is < 0 or > 12) mes = 0;

            list.Add(new MefPresupuestoPayload(cui, anio, mes, pia, pim, cert, comp, dev, gir, estadoSsi, today));
        }

        return list;
    }

    internal static decimal ReadDecimal(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val)) return 0m;
        if (val.ValueKind == JsonValueKind.Number && val.TryGetDecimal(out var d)) return d;
        if (val.ValueKind == JsonValueKind.String && decimal.TryParse(val.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var ds)) return ds;
        return 0m;
    }

    internal static string? ReadString(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val)) return null;
        return val.ValueKind switch
        {
            JsonValueKind.String => val.GetString()?.Trim(),
            JsonValueKind.Number => val.GetRawText(),
            _ => null
        };
    }
}

/// <summary>
/// Cliente público de Datos Abiertos INVIERTE.PE (Formato 12-B via InvierteWS JSON `Ssi/traeInfSeguimF12B` y respaldo CKAN) — Decisión D2/D3.
/// </summary>
public sealed class InviertePeClient(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<InviertePeClient> logger) : IInviertePeClient
{
    public async Task<IReadOnlyList<InvierteF12BPayload>> FetchFormato12BAsync(IEnumerable<string> cuis, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var list = new List<InvierteF12BPayload>();
        var validCuis = cuis.Where(c => Cui.TryCreate(c, out _)).Distinct().Take(25).ToList();
        if (validCuis.Count == 0 || httpClientFactory is null) return list;

        var ssiClient = httpClientFactory.CreateClient("InvierteSsiWsClient");
        foreach (var cui in validCuis)
        {
            try
            {
                using var formContent = new FormUrlEncodedContent([new KeyValuePair<string, string>("id", cui)]);
                using var response = await ssiClient.PostAsync("Ssi/traeInfSeguimF12B", formContent, ct);
                if (!response.IsSuccessStatusCode) continue;

                using var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: ct);
                if (doc is null || doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0)
                    continue;

                var first = doc.RootElement[0];
                var avFin = MefPublicDataClient.ReadDecimal(first, "PORC_AVANCE_EJEC");
                var avFis = MefPublicDataClient.ReadDecimal(first, "AVANCE_FISICO");
                var avance = avFis > 0m ? avFis : (avFin > 0m ? Math.Round(Math.Min(100m, avFin), 2) : (decimal?)null);
                var estado = MefPublicDataClient.ReadString(first, "ULT_EST_SITUACIONAL")
                             ?? MefPublicDataClient.ReadString(first, "REG_SEGUIMIENTO")
                             ?? "ACTIVO";

                list.Add(new InvierteF12BPayload(cui, avance, estado, today));
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error consultando InvierteWS Formato 12-B para CUI {Cui}", cui);
            }
        }

        var resourceId = configuration["ExternalApis:MefCkanF12BResourceId"];
        if (list.Count == 0 && !string.IsNullOrWhiteSpace(resourceId))
        {
            var ckanClient = httpClientFactory.CreateClient("MefDatosAbiertosClient");
            foreach (var cui in validCuis)
            {
                try
                {
                    var url = $"DatosAbiertos/v1/datastore_search?resource_id={Uri.EscapeDataString(resourceId)}&q={Uri.EscapeDataString(cui)}&limit=10";
                    using var doc = await ckanClient.GetFromJsonAsync<JsonDocument>(url, ct);
                    if (doc is null || !doc.RootElement.TryGetProperty("result", out var res)
                        || !res.TryGetProperty("records", out var records))
                        continue;

                    foreach (var rec in records.EnumerateArray())
                    {
                        var cod = MefPublicDataClient.ReadString(rec, "CODIGO_UNICO");
                        if (!string.Equals(cod, cui, StringComparison.Ordinal)) continue;
                        var avance = MefPublicDataClient.ReadDecimal(rec, "AVANCE_FISICO");
                        var estado = MefPublicDataClient.ReadString(rec, "ESTADO");
                        list.Add(new InvierteF12BPayload(cui, avance > 0 ? avance : null, estado, today));
                        break;
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Error consultando CKAN F12B para CUI {Cui}", cui);
                }
            }
        }

        return list;
    }
}

/// <summary>
/// Cliente público de Contrataciones Abiertas OECE / SEACE (OCDS).
/// </summary>
public sealed class SeaceOcdsClient(
    IHttpClientFactory httpClientFactory,
    ILogger<SeaceOcdsClient> logger) : ISeaceClient
{
    public async Task<IReadOnlyList<SeaceContratoPayload>> FetchContractsByCuiAsync(string cui, CancellationToken ct = default)
    {
        if (!Cui.TryCreate(cui, out _)) return [];
        try
        {
            var client = httpClientFactory.CreateClient("SeaceClient");
            var response = await client.GetAsync($"contratos?cui={Uri.EscapeDataString(cui)}", ct);
            if (!response.IsSuccessStatusCode) return [];
            var items = await response.Content.ReadFromJsonAsync<List<SeaceContratoPayload>>(cancellationToken: ct);
            return items ?? [];
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error consultando Contrataciones Abiertas SEACE/OECE para CUI {Cui}", cui);
            return [];
        }
    }
}
