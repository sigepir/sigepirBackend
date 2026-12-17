using System.Collections.Concurrent;
using System.Globalization;
using System.IO.Compression;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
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
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Error consultando CKAN Datos Abiertos MEF para CUI {Cui}", cui);
                }
            }
        }

        if (results.Count == 0)
        {
            await FetchFromInvierteSsiAsync(cuiSet, anio, today, results, ct);
        }

        return results;
    }

    /// <summary>
    /// Consulta directa en paralelo controlado al servicio oficial SSI de Invierte.pe
    /// (`POST invierteWS/Dashboard/traeDevengSSI`, tipo=DEV2 para anual y tipo=MES para mensual):
    /// - Presupuesto anual (Mes=0): MTO_PIA, MTO_PIM, MTO_CERT, MTO_COMPROM, MTO_DEVEN, MTO_GIRADO.
    /// - Serie mensual (Mes=1..12): MTO_DEVEN por COD_MES para tendencia mensual del Dashboard.
    /// </summary>
    private async Task FetchFromInvierteSsiAsync(
        HashSet<string> cuiSet,
        short anio,
        DateOnly today,
        List<MefPresupuestoPayload> destination,
        CancellationToken ct)
    {
        var client = httpClientFactory.CreateClient("InvierteSsiWsClient");
        var bag = new ConcurrentBag<MefPresupuestoPayload>();
        var anioStr = anio.ToString(CultureInfo.InvariantCulture);
        using var gate = new SemaphoreSlim(6, 6);

        var tasks = cuiSet.Select(async cui =>
        {
            await gate.WaitAsync(ct);
            try
            {
                decimal pimAnio = 0m;

                // 1. Acumulado anual SIAF (tipo=DEV2)
                using (var form = new FormUrlEncodedContent([
                    new KeyValuePair<string, string>("id", cui),
                    new KeyValuePair<string, string>("tipo", "DEV2")
                ]))
                using (var resp = await client.PostAsync("Dashboard/traeDevengSSI", form, ct))
                {
                    if (resp.IsSuccessStatusCode)
                    {
                        var raw = await resp.Content.ReadAsStringAsync(ct);
                        if (!string.IsNullOrWhiteSpace(raw) && raw.Length > 2)
                        {
                            using var doc = JsonDocument.Parse(raw);
                            if (doc.RootElement.ValueKind == JsonValueKind.Array)
                            {
                                JsonElement? targetRow = null;
                                foreach (var row in doc.RootElement.EnumerateArray())
                                {
                                    var rowAnio = ReadString(row, "NUM_ANIO");
                                    if (string.Equals(rowAnio, anioStr, StringComparison.Ordinal))
                                    {
                                        targetRow = row;
                                        break;
                                    }
                                }

                                if (targetRow.HasValue)
                                {
                                    var r = targetRow.Value;
                                    var pia = ReadDecimal(r, "MTO_PIA");
                                    var pim = ReadDecimal(r, "MTO_PIM");
                                    var cert = ReadDecimal(r, "MTO_CERT");
                                    var comp = ReadDecimal(r, "MTO_COMPROM");
                                    var dev = ReadDecimal(r, "MTO_DEVEN");
                                    var gir = ReadDecimal(r, "MTO_GIRADO");
                                    pimAnio = pim;

                                    bag.Add(new MefPresupuestoPayload(cui, anio, 0, pia, pim, cert, comp, dev, gir, "ACTIVO", today));
                                }
                            }
                        }
                    }
                }

                // 2. Serie mensual (tipo=MES)
                using (var formMes = new FormUrlEncodedContent([
                    new KeyValuePair<string, string>("id", cui),
                    new KeyValuePair<string, string>("tipo", "MES")
                ]))
                using (var respMes = await client.PostAsync("Dashboard/traeDevengSSI", formMes, ct))
                {
                    if (respMes.IsSuccessStatusCode)
                    {
                        var rawMes = await respMes.Content.ReadAsStringAsync(ct);
                        if (!string.IsNullOrWhiteSpace(rawMes) && rawMes.Length > 2)
                        {
                            using var docMes = JsonDocument.Parse(rawMes);
                            if (docMes.RootElement.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var row in docMes.RootElement.EnumerateArray())
                                {
                                    var rowAnio = ReadString(row, "NUM_ANIO");
                                    if (!string.Equals(rowAnio, anioStr, StringComparison.Ordinal)) continue;
                                    var mesInt = (int)ReadDecimal(row, "COD_MES");
                                    if (mesInt is < 1 or > 12) continue;

                                    var devMes = ReadDecimal(row, "MTO_DEVEN");
                                    if (devMes > 0m)
                                    {
                                        bag.Add(new MefPresupuestoPayload(cui, anio, (short)mesInt, 0m, pimAnio, 0m, 0m, devMes, 0m, "ACTIVO", today));
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error consultando SSI InvierteWS (traeDevengSSI) para CUI {Cui}", cui);
            }
            finally
            {
                gate.Release();
            }
        });

        await Task.WhenAll(tasks);
        destination.AddRange(bag);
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
        var validCuis = cuis.Where(c => Cui.TryCreate(c, out _)).Distinct().ToList();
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
                var avFis = MefPublicDataClient.ReadDecimal(first, "PORC_AVANCE_FIS");
                var avFisAlt = avFis > 0m ? avFis : MefPublicDataClient.ReadDecimal(first, "AVANCE_FISICO");
                decimal? avance = avFisAlt > 0m ? Math.Round(Math.Clamp(avFisAlt, 0m, 100m), 2) : null;
                var estado = MefPublicDataClient.ReadString(first, "ULT_ESTADO_SITUACIONAL")
                             ?? MefPublicDataClient.ReadString(first, "ULT_EST_SITUACIONAL")
                             ?? MefPublicDataClient.ReadString(first, "REG_SEGUIMIENTO")
                             ?? "ACTIVO";

                list.Add(new InvierteF12BPayload(cui, avance, estado, today));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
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
/// Cliente público de Contrataciones Abiertas OECE / SEACE (OCDS + importador batch CSV/JSON/ZIP oficial).
/// </summary>
public sealed partial class SeaceOcdsClient(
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

    /// <summary>
    /// Procesa archivos masivos oficiales descargados de Contrataciones Abiertas OECE / SEACE
    /// en formato ZIP (conteniendo CSV o JSON OCDS 1.1), JSON OCDS o CSV plano, filtrando únicamente
    /// los procesos/contratos correspondientes a los CUIs vigentes en SIGEPIR.
    /// </summary>
    public async Task<IReadOnlyList<SeaceContratoPayload>> ParseOeceBulkAsync(
        Stream fileStream,
        string? fileName,
        IReadOnlySet<string> targetCuis,
        CancellationToken ct = default)
    {
        if (targetCuis.Count == 0) return [];

        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        if (bytes.Length == 0) return [];

        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        var isZip = ext == ".zip" || (bytes.Length >= 4 && bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04);
        var results = new List<SeaceContratoPayload>();

        if (isZip)
        {
            using var zipStream = new MemoryStream(bytes);
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);
            foreach (var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();
                var entryExt = Path.GetExtension(entry.Name).ToLowerInvariant();
                if (entryExt is not (".csv" or ".json")) continue;

                await using var entryStream = entry.Open();
                if (entryExt == ".json")
                    await ParseOcdsJsonStreamAsync(entryStream, targetCuis, results, ct);
                else
                    await ParseOeceCsvStreamAsync(entryStream, targetCuis, results, ct);
            }
            return results;
        }

        using var contentStream = new MemoryStream(bytes);
        var looksJson = ext == ".json" || FirstNonWhitespaceByte(bytes) is (byte)'{' or (byte)'[';
        if (looksJson)
            await ParseOcdsJsonStreamAsync(contentStream, targetCuis, results, ct);
        else
            await ParseOeceCsvStreamAsync(contentStream, targetCuis, results, ct);

        return results;
    }

    private static async Task ParseOcdsJsonStreamAsync(
        Stream jsonStream,
        IReadOnlySet<string> targetCuis,
        List<SeaceContratoPayload> destination,
        CancellationToken ct)
    {
        using var doc = await JsonDocument.ParseAsync(jsonStream, cancellationToken: ct);
        var root = doc.RootElement;

        IEnumerable<JsonElement> items = root.ValueKind switch
        {
            JsonValueKind.Array => root.EnumerateArray(),
            JsonValueKind.Object when root.TryGetProperty("records", out var recs) && recs.ValueKind == JsonValueKind.Array => recs.EnumerateArray(),
            JsonValueKind.Object when root.TryGetProperty("releases", out var rels) && rels.ValueKind == JsonValueKind.Array => rels.EnumerateArray(),
            _ => []
        };

        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            var release = item.ValueKind == JsonValueKind.Object && item.TryGetProperty("compiledRelease", out var cr)
                ? cr
                : item;
            if (release.ValueKind != JsonValueKind.Object) continue;

            var tender = release.TryGetProperty("tender", out var t) && t.ValueKind == JsonValueKind.Object ? t : default;
            var planning = release.TryGetProperty("planning", out var pl) && pl.ValueKind == JsonValueKind.Object ? pl : default;
            var title = tender.ValueKind == JsonValueKind.Object ? MefPublicDataClient.ReadString(tender, "title") : null;
            var desc = tender.ValueKind == JsonValueKind.Object ? MefPublicDataClient.ReadString(tender, "description") : null;
            var projectId = planning.ValueKind == JsonValueKind.Object && planning.TryGetProperty("budget", out var b) && b.ValueKind == JsonValueKind.Object
                ? MefPublicDataClient.ReadString(b, "projectID")
                : null;

            var cui = ExtractMatchingCui(targetCuis, projectId, title, desc);
            if (cui is null) continue;

            var estadoProceso = tender.ValueKind == JsonValueKind.Object ? MefPublicDataClient.ReadString(tender, "status") : null;
            var fechaConv = tender.ValueKind == JsonValueKind.Object && tender.TryGetProperty("tenderPeriod", out var tp) && tp.ValueKind == JsonValueKind.Object
                ? ParseDateOnly(MefPublicDataClient.ReadString(tp, "startDate"))
                : null;

            DateOnly? fechaBuenaPro = null;
            string ejecutor = string.Empty;
            string? ruc = null;
            decimal monto = 0m;

            if (release.TryGetProperty("awards", out var awards) && awards.ValueKind == JsonValueKind.Array && awards.GetArrayLength() > 0)
            {
                var aw = awards[0];
                fechaBuenaPro = ParseDateOnly(MefPublicDataClient.ReadString(aw, "date"));
                if (aw.TryGetProperty("value", out var av) && av.ValueKind == JsonValueKind.Object)
                    monto = MefPublicDataClient.ReadDecimal(av, "amount");
                if (aw.TryGetProperty("suppliers", out var sups) && sups.ValueKind == JsonValueKind.Array && sups.GetArrayLength() > 0)
                {
                    ejecutor = MefPublicDataClient.ReadString(sups[0], "name") ?? string.Empty;
                    ruc = MefPublicDataClient.ReadString(sups[0], "id")?.Replace("PE-RUC-", string.Empty);
                }
            }

            string codigoContrato = MefPublicDataClient.ReadString(release, "ocid") ?? title ?? "SEACE";
            DateOnly? fIni = null;
            DateOnly? fFin = null;
            if (release.TryGetProperty("contracts", out var contracts) && contracts.ValueKind == JsonValueKind.Array && contracts.GetArrayLength() > 0)
            {
                var c0 = contracts[0];
                codigoContrato = MefPublicDataClient.ReadString(c0, "id") ?? codigoContrato;
                if (c0.TryGetProperty("value", out var cv) && cv.ValueKind == JsonValueKind.Object && monto == 0m)
                    monto = MefPublicDataClient.ReadDecimal(cv, "amount");
                if (c0.TryGetProperty("period", out var cp) && cp.ValueKind == JsonValueKind.Object)
                {
                    fIni = ParseDateOnly(MefPublicDataClient.ReadString(cp, "startDate"));
                    fFin = ParseDateOnly(MefPublicDataClient.ReadString(cp, "endDate"));
                }
            }

            destination.Add(new SeaceContratoPayload(
                Cui: cui,
                CodigoContrato: codigoContrato,
                Ejecutor: ejecutor,
                RucEjecutor: ruc,
                MontoContratado: monto,
                FechaInicio: fIni,
                FechaTermino: fFin,
                Nomenclatura: title,
                EstadoProceso: estadoProceso ?? "REGISTRADO",
                FechaConvocatoria: fechaConv,
                FechaBuenaPro: fechaBuenaPro,
                UrlProceso: null));
        }
    }

    private static async Task ParseOeceCsvStreamAsync(
        Stream csvStream,
        IReadOnlySet<string> targetCuis,
        List<SeaceContratoPayload> destination,
        CancellationToken ct)
    {
        using var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var headerLine = await reader.ReadLineAsync(ct);
        if (string.IsNullOrWhiteSpace(headerLine)) return;

        var sep = headerLine.Contains(';') && !headerLine.Contains(',') ? ';' : ',';
        var headers = SplitCsvLine(headerLine, sep)
            .Select((h, idx) => (Key: h.Trim().Trim('"').ToUpperInvariant(), Index: idx))
            .GroupBy(x => x.Key)
            .ToDictionary(g => g.Key, g => g.First().Index);

        int Col(params string[] names)
        {
            foreach (var n in names)
                if (headers.TryGetValue(n, out var idx)) return idx;
            return -1;
        }

        var idxCui = Col("CUI", "CODIGO_UNICO", "COD_UNICO", "PROJECT_ID", "CODIGOPROYECTO");
        var idxNom = Col("NOMENCLATURA", "PROCESO", "TENDER_TITLE", "DESCRIPCION_PROCESO");
        var idxDesc = Col("DESCRIPCION", "OBJETO", "TENDER_DESCRIPTION", "DESCRIPCION_ITEM");
        var idxContrato = Col("NUM_CONTRATO", "CODIGO_CONTRATO", "NRO_CONTRATO", "OCID", "CONTRACT_ID");
        var idxProv = Col("PROVEEDOR", "CONTRATISTA", "EJECUTOR", "POSTOR_GANADOR", "SUPPLIER_NAME");
        var idxRuc = Col("RUC", "RUC_PROVEEDOR", "RUC_CONTRATISTA", "SUPPLIER_ID");
        var idxMonto = Col("MONTO_CONTRATADO", "MONTO_ADJUDICADO", "MONTO", "CONTRACT_VALUE", "MONTO_REFERENCIAL");
        var idxEstado = Col("ESTADO_PROCESO", "ESTADO", "ESTADO_ITEM", "TENDER_STATUS");
        var idxFConv = Col("FECHA_CONVOCATORIA", "FEC_CONVOCATORIA", "TENDER_START_DATE");
        var idxFBuenaPro = Col("FECHA_BUENA_PRO", "FEC_BUENA_PRO", "AWARD_DATE");
        var idxFIni = Col("FECHA_INICIO", "FEC_INICIO", "FECHA_SUSCRIPCION", "CONTRACT_START_DATE");
        var idxFFin = Col("FECHA_FIN", "FEC_FIN", "FECHA_TERMINO", "CONTRACT_END_DATE");
        var idxUrl = Col("URL", "URL_PROCESO", "ENLACE");

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line)) continue;

            var cols = SplitCsvLine(line, sep);
            string? Get(int i) => i >= 0 && i < cols.Count ? cols[i].Trim().Trim('"') : null;

            var cui = ExtractMatchingCui(targetCuis, Get(idxCui), Get(idxNom), Get(idxDesc));
            if (cui is null) continue;

            decimal.TryParse(Get(idxMonto), NumberStyles.Number, CultureInfo.InvariantCulture, out var monto);
            var nom = Get(idxNom);
            var contrato = Get(idxContrato) ?? nom ?? "SEACE";

            destination.Add(new SeaceContratoPayload(
                Cui: cui,
                CodigoContrato: contrato,
                Ejecutor: Get(idxProv) ?? string.Empty,
                RucEjecutor: Get(idxRuc),
                MontoContratado: monto,
                FechaInicio: ParseDateOnly(Get(idxFIni)),
                FechaTermino: ParseDateOnly(Get(idxFFin)),
                Nomenclatura: nom,
                EstadoProceso: Get(idxEstado) ?? "REGISTRADO",
                FechaConvocatoria: ParseDateOnly(Get(idxFConv)),
                FechaBuenaPro: ParseDateOnly(Get(idxFBuenaPro)),
                UrlProceso: Get(idxUrl)));
        }
    }

    private static string? ExtractMatchingCui(IReadOnlySet<string> targetCuis, params string?[] candidates)
    {
        foreach (var raw in candidates)
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var trimmed = raw.Trim();
            if (targetCuis.Contains(trimmed)) return trimmed;

            foreach (Match m in CuiSevenDigitsRegex().Matches(trimmed))
            {
                if (targetCuis.Contains(m.Value))
                    return m.Value;
            }
        }
        return null;
    }

    private static DateOnly? ParseDateOnly(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (DateOnly.TryParse(raw.Length >= 10 ? raw[..10] : raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
            return DateOnly.FromDateTime(dto.UtcDateTime);
        return null;
    }

    private static byte FirstNonWhitespaceByte(byte[] bytes)
    {
        foreach (var b in bytes)
        {
            if (b is not ((byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n' or 0xEF or 0xBB or 0xBF))
                return b;
        }
        return 0;
    }

    private static List<string> SplitCsvLine(string line, char sep)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (ch == sep && !inQuotes)
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }

        result.Add(current.ToString());
        return result;
    }

    [GeneratedRegex(@"\b2\d{6}\b", RegexOptions.CultureInvariant)]
    private static partial Regex CuiSevenDigitsRegex();
}
