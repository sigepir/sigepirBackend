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
                decimal? costoActualizadoSsi = null;
                decimal? devAcumSsi = null;
                string estadoSsi = "ACTIVO";

                // 0. Detalle oficial SSI-MEF (COSTO_ACTUALIZADO, DEV_ACUMULADO, ESTADO)
                using (var formDet = new FormUrlEncodedContent([
                    new KeyValuePair<string, string>("id", cui),
                    new KeyValuePair<string, string>("tipo", "SSI")
                ]))
                using (var respDet = await client.PostAsync("Dashboard/traeDetInvSSI", formDet, ct))
                {
                    if (respDet.IsSuccessStatusCode)
                    {
                        var rawDet = await respDet.Content.ReadAsStringAsync(ct);
                        if (!string.IsNullOrWhiteSpace(rawDet) && rawDet.Length > 2)
                        {
                            using var docDet = JsonDocument.Parse(rawDet);
                            JsonElement? detRow = docDet.RootElement.ValueKind switch
                            {
                                JsonValueKind.Array when docDet.RootElement.GetArrayLength() > 0 => docDet.RootElement[0],
                                JsonValueKind.Object => docDet.RootElement,
                                _ => null
                            };
                            if (detRow.HasValue)
                            {
                                var dr = detRow.Value;
                                var costo = ReadDecimal(dr, "COSTO_ACTUALIZADO");
                                if (costo > 0m) costoActualizadoSsi = costo;
                                var devAcum = ReadDecimal(dr, "DEV_ACUMULADO");
                                if (devAcum > 0m) devAcumSsi = devAcum;
                                var est = ReadString(dr, "ESTADO");
                                if (!string.IsNullOrWhiteSpace(est)) estadoSsi = est;
                            }
                        }
                    }
                }

                // 1. Acumulado anual SIAF (tipo=DEV2)
                var addedAnnual = false;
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

                                    bag.Add(new MefPresupuestoPayload(
                                        cui, anio, 0, pia, pim, cert, comp, dev, gir,
                                        estadoSsi, today, costoActualizadoSsi, devAcumSsi));
                                    addedAnnual = true;
                                }
                            }
                        }
                    }
                }

                // Si el CUI no tuvo PIM/Devengado en el año vigente (ej. obra paralizada), igual propagar Costo Actualizado SSI-MEF
                if (!addedAnnual && costoActualizadoSsi.HasValue)
                {
                    bag.Add(new MefPresupuestoPayload(
                        cui, anio, 0, 0m, 0m, 0m, 0m, 0m, 0m,
                        estadoSsi, today, costoActualizadoSsi, devAcumSsi));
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
/// Cliente público oficial de Contrataciones Abiertas OECE / SEACE (paquetes mensuales JSON OCDS 1.1 vía /api/v1/files con validación SHA).
/// Única fuente SEACE habilitada para producción: sin login, sin timeouts por CUI y sin pasos manuales.
/// </summary>
public sealed partial class SeaceOcdsClient(
    IHttpClientFactory httpClientFactory,
    TimeProvider timeProvider,
    ILogger<SeaceOcdsClient> logger) : ISeaceClient
{
    private sealed record OeceMonthlyPackage(string Id, string JsonZipUrl, string? ShaUrl);

    public async Task<SeaceOeceSyncResult> FetchLatestOecePackagesAsync(
        IReadOnlySet<string> targetCuis,
        string? lastCompositeSha = null,
        int lookbackMonths = 2,
        CancellationToken ct = default)
    {
        if (targetCuis.Count == 0)
            return new SeaceOeceSyncResult([], lastCompositeSha, 0, 0, "Sin CUIs objetivo para cruzar con OECE/SEACE.");

        var monthsToInspect = Math.Clamp(lookbackMonths, 1, 12);
        var client = httpClientFactory.CreateClient("SeaceClient");
        var peruZone = ResolvePeruTimeZone();
        var todayPeru = TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), peruZone);

        var years = new HashSet<int> { todayPeru.Year };
        if (todayPeru.Month <= monthsToInspect)
            years.Add(todayPeru.Year - 1);

        var packages = new List<OeceMonthlyPackage>();
        foreach (var year in years.OrderByDescending(y => y))
        {
            try
            {
                using var response = await client.GetAsync($"files?sourceId=seace_v3&year={year}", ct);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("OECE /files año {Year} respondió HTTP {Status}.", year, (int)response.StatusCode);
                    continue;
                }

                using var doc = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: ct);
                if (doc is null || !doc.RootElement.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (var item in results.EnumerateArray())
                {
                    var id = MefPublicDataClient.ReadString(item, "id");
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    if (!item.TryGetProperty("files", out var files) || files.ValueKind != JsonValueKind.Object) continue;
                    var jsonUrl = MefPublicDataClient.ReadString(files, "json");
                    if (string.IsNullOrWhiteSpace(jsonUrl)) continue;
                    var shaUrl = MefPublicDataClient.ReadString(files, "sha");
                    packages.Add(new OeceMonthlyPackage(id, jsonUrl, shaUrl));
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error consultando catálogo mensual OECE para el año {Year}.", year);
            }
        }

        var selected = packages
            .OrderByDescending(p => p.Id, StringComparer.OrdinalIgnoreCase)
            .Take(monthsToInspect)
            .ToList();

        if (selected.Count == 0)
            return new SeaceOeceSyncResult([], lastCompositeSha, 0, 0, "OECE no devolvió paquetes mensuales JSON OCDS disponibles.");

        var latestPkgDate = ParsePackageDateFromId(selected[0].Id);

        // 1. Verificar SHA remoto de cada paquete seleccionado antes de descargar ZIPs
        var shaTokens = new List<string>(selected.Count);
        foreach (var pkg in selected)
        {
            var shaVal = await FetchPackageShaAsync(client, pkg, ct);
            shaTokens.Add($"{pkg.Id}:{shaVal}");
        }

        var compositeSha = ComputeSha256Hex(string.Join('|', shaTokens));
        if (!string.IsNullOrWhiteSpace(lastCompositeSha)
            && string.Equals(lastCompositeSha, compositeSha, StringComparison.OrdinalIgnoreCase))
        {
            var ids = string.Join(", ", selected.Select(p => p.Id));
            return new SeaceOeceSyncResult(
                [],
                compositeSha,
                selected.Count,
                0,
                $"Sin cambios en OECE ({ids}); verificación SHA idéntica al último lote.",
                latestPkgDate);
        }

        // 2. Descargar y parsear los ZIP JSON OCDS 1.1 seleccionados
        var allMatches = new List<SeaceContratoPayload>();
        var downloaded = 0;
        foreach (var pkg in selected)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var zipResponse = await client.GetAsync(pkg.JsonZipUrl, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!zipResponse.IsSuccessStatusCode)
                {
                    logger.LogWarning("No se pudo descargar paquete OECE {Id} (HTTP {Status}).", pkg.Id, (int)zipResponse.StatusCode);
                    continue;
                }

                await using var netStream = await zipResponse.Content.ReadAsStreamAsync(ct);
                var matches = await ParseOcdsZipOrJsonStreamAsync(netStream, targetCuis, ct);
                allMatches.AddRange(matches);
                downloaded++;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Error descargando o procesando paquete JSON OCDS OECE {Id}.", pkg.Id);
            }
        }

        // Deduplicar por (Cui, CodigoContrato) priorizando el registro con mayor detalle
        var deduped = allMatches
            .GroupBy(c => (c.Cui.ToUpperInvariant(), c.CodigoContrato.ToUpperInvariant()))
            .Select(g => g
                .OrderByDescending(x => x.MontoContratado > 0 ? 1 : 0)
                .ThenByDescending(x => x.FechaBuenaPro.HasValue ? 1 : 0)
                .ThenByDescending(x => !string.IsNullOrWhiteSpace(x.Ejecutor) ? 1 : 0)
                .First())
            .ToList();

        var summary = $"Paquetes OECE JSON OCDS procesados: {downloaded}/{selected.Count} ({string.Join(", ", selected.Select(p => p.Id))}); {deduped.Count} procesos/contratos cruzados con CUIs SIGEPIR.";
        return new SeaceOeceSyncResult(deduped, compositeSha, selected.Count, downloaded, summary, latestPkgDate);
    }

    private static DateOnly? ParsePackageDateFromId(string? packageId)
    {
        if (string.IsNullOrWhiteSpace(packageId)) return null;
        // Formato esperado: seace_v3-YYYY-MM -> último día de ese mes (o 1 del mes si es el mes actual)
        var parts = packageId.Split('-');
        if (parts.Length >= 3
            && int.TryParse(parts[^2], out var year)
            && int.TryParse(parts[^1], out var month)
            && year is >= 2015 and <= 2100
            && month is >= 1 and <= 12)
        {
            return new DateOnly(year, month, 1);
        }
        return null;
    }

    internal static async Task<IReadOnlyList<SeaceContratoPayload>> ParseOcdsZipOrJsonStreamAsync(
        Stream stream,
        IReadOnlySet<string> targetCuis,
        CancellationToken ct = default)
    {
        if (targetCuis.Count == 0) return [];

        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        if (bytes.Length == 0) return [];

        var results = new List<SeaceContratoPayload>();
        var isZip = bytes.Length >= 4 && bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04;
        if (isZip)
        {
            using var zipStream = new MemoryStream(bytes);
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);
            foreach (var entry in archive.Entries)
            {
                ct.ThrowIfCancellationRequested();
                if (!entry.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                await using var entryStream = entry.Open();
                await ParseOcdsJsonStreamAsync(entryStream, targetCuis, results, ct);
            }
            return results;
        }

        using var jsonStream = new MemoryStream(bytes);
        await ParseOcdsJsonStreamAsync(jsonStream, targetCuis, results, ct);
        return results;
    }

    private async Task<string> FetchPackageShaAsync(HttpClient client, OeceMonthlyPackage pkg, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(pkg.ShaUrl)) return "no-sha";
        try
        {
            using var resp = await client.GetAsync(pkg.ShaUrl, ct);
            if (!resp.IsSuccessStatusCode) return $"http-{(int)resp.StatusCode}";
            var content = (await resp.Content.ReadAsStringAsync(ct)).Trim();
            return string.IsNullOrWhiteSpace(content) ? "empty-sha" : content;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "No se pudo consultar SHA para paquete OECE {Id}.", pkg.Id);
            return "err-sha";
        }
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
            var budgetDesc = planning.ValueKind == JsonValueKind.Object && planning.TryGetProperty("budget", out var b0) && b0.ValueKind == JsonValueKind.Object
                ? MefPublicDataClient.ReadString(b0, "description")
                : null;
            var projectId = planning.ValueKind == JsonValueKind.Object && planning.TryGetProperty("budget", out var b) && b.ValueKind == JsonValueKind.Object
                ? MefPublicDataClient.ReadString(b, "projectID")
                : null;

            var cui = ExtractMatchingCui(targetCuis, projectId, title, desc, budgetDesc);
            if (cui is null) continue;

            var estadoProceso = tender.ValueKind == JsonValueKind.Object ? MefPublicDataClient.ReadString(tender, "status") : null;
            var fechaConv = tender.ValueKind == JsonValueKind.Object && tender.TryGetProperty("tenderPeriod", out var tp) && tp.ValueKind == JsonValueKind.Object
                ? ParseDateOnly(MefPublicDataClient.ReadString(tp, "startDate"))
                : null;
            var urlProceso = ExtractFirstDocumentUrl(tender);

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
                urlProceso = ExtractFirstDocumentUrl(c0) ?? urlProceso;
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
                UrlProceso: urlProceso));
        }
    }

    private static string? ExtractFirstDocumentUrl(JsonElement container)
    {
        if (container.ValueKind != JsonValueKind.Object) return null;
        if (!container.TryGetProperty("documents", out var docs) || docs.ValueKind != JsonValueKind.Array) return null;
        foreach (var doc in docs.EnumerateArray())
        {
            var url = MefPublicDataClient.ReadString(doc, "url");
            if (!string.IsNullOrWhiteSpace(url)) return url;
        }
        return null;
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

    private static string ComputeSha256Hex(string input)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static TimeZoneInfo ResolvePeruTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Lima"); }
        catch
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"); }
            catch { return TimeZoneInfo.CreateCustomTimeZone("Peru", TimeSpan.FromHours(-5), "Peru", "Peru"); }
        }
    }

    [GeneratedRegex(@"\b2\d{6}\b", RegexOptions.CultureInvariant)]
    private static partial Regex CuiSevenDigitsRegex();
}
