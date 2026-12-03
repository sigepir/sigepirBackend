using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Authentication;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PNSR.SGPI.PoC.IntegracionesExternas;

public record ProbeResult(
    string Id,
    string NombreFuente,
    string Endpoint,
    string Metodo,
    string CuiConsultado,
    bool Exitoso,
    int? StatusCode,
    string StatusReason,
    long LatenciaMs,
    string? ContentType,
    long? ContentLengthBytes,
    string? ServerHeader,
    bool RequiereHeadersNavegador,
    bool DetectoCaptchaOWaf,
    string? ErrorTipo,
    string? ErrorDetalle,
    Dictionary<string, string> ResponseHeaders,
    string PayloadMuestraPath,
    string? ResumenCamposDetectados);

public static class Program
{
    private const string DefaultTestCui = "2303142"; // Proyecto PNSR PIASAR real (San Juan de Patara - Ayacucho)
    private const string SecondaryTestCui = "2328454"; // Proyecto PNSR Amazonía Rural (Puerto Alegre - Loreto)

    private static readonly JsonSerializerOptions JsonPrettyOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        var cui = args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]) && args[0] != "[CUI_DE_PRUEBA]"
            ? args[0].Trim()
            : DefaultTestCui;

        var baseDir = AppContext.BaseDirectory;
        var pocRoot = Path.GetFullPath(Path.Combine(baseDir, "..", "..", ".."));
        if (!File.Exists(Path.Combine(pocRoot, "PNSR.SGPI.PoC.IntegracionesExternas.csproj")))
        {
            pocRoot = Directory.GetCurrentDirectory();
        }

        var responsesDir = Path.Combine(pocRoot, "Responses");
        Directory.CreateDirectory(responsesDir);

        Console.WriteLine("================================================================================");
        Console.WriteLine(" PNSR SGPI - PoC Diagnóstico de Fuentes Públicas Externas (Sin PIDE)");
        Console.WriteLine($" Fecha/Hora UTC : {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        Console.WriteLine($" CUI Principal  : {cui} (Fallback/Secundario: {SecondaryTestCui})");
        Console.WriteLine($" Carpeta Salida : {responsesDir}");
        Console.WriteLine("================================================================================\n");

        var results = new List<ProbeResult>();

        // Configuración de HttpClient resiliente con Timeout estricto de 15 segundos
        var cookieContainer = new CookieContainer();
        using var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectTimeout = TimeSpan.FromSeconds(10),
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli,
            UseCookies = true,
            CookieContainer = cookieContainer,
            AllowAutoRedirect = true
        };

        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        // -------------------------------------------------------------------------
        // 1. API DE DATOS ABIERTOS DEL MEF (CKAN & PORTAL REST)
        // -------------------------------------------------------------------------
        Console.WriteLine("[1/4] Evaluando API de Datos Abiertos del MEF (CKAN Datastore & Portal REST)...");

        // 1A. Consulta CKAN Datastore Ejecución Presupuestal 2026 (Gasto Diario SIAF) con filters={"PRODUCTO_PROYECTO":"{CUI}"}
        const string mefGasto2026ResourceId = "615644aa-ef73-4358-b4e0-0c20931632f3";
        var ckanGastoFilterUrl = $"https://api.datosabiertos.mef.gob.pe/DatosAbiertos/v1/datastore_search?resource_id={mefGasto2026ResourceId}&filters={Uri.EscapeDataString($"{{\"PRODUCTO_PROYECTO\":\"{cui}\"}}")}&limit=10";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "01_mef_ckan_siaf_2026_datastore",
            nombreFuente: "MEF Datos Abiertos CKAN (datastore_search SIAF 2026)",
            url: ckanGastoFilterUrl,
            method: HttpMethod.Get,
            cui: cui,
            useBrowserHeaders: true,
            referer: "https://datosabiertos.mef.gob.pe/",
            formBody: null,
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 1B. API REST real del Portal de Datos Abiertos del MEF para descubrir datasets de Inversiones
        var mefPortalDatasetsUrl = "https://datosabiertos.mef.gob.pe/Rest/PortalWebDatasets/v1.0/getDatasets";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "02_mef_portal_rest_datasets_inversiones",
            nombreFuente: "MEF Portal Datos Abiertos REST (getDatasets 'inversiones')",
            url: mefPortalDatasetsUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: "https://datosabiertos.mef.gob.pe/dataset",
            formBody: null,
            jsonBody: """{"search":"inversiones","sort":"nameasc","tags":[],"formats":[],"categories":[],"page":1}""",
            customHeaders: new Dictionary<string, string> { ["Token"] = "" },
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 1C. API REST real del Portal de Datos Abiertos del MEF - Detalle de Recursos y Resource IDs (Detalle de Inversiones)
        var mefPortalDatasetDetailUrl = "https://datosabiertos.mef.gob.pe/Rest/PortalWebDatasetDetalle/v1.0/getDatasetDetalle";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "03_mef_portal_rest_recursos_detalle_inversiones",
            nombreFuente: "MEF Portal Datos Abiertos REST (getDatasetDetalle 'detalle-de-inversiones')",
            url: mefPortalDatasetDetailUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: "https://datosabiertos.mef.gob.pe/dataset/detalle-de-inversiones",
            formBody: null,
            jsonBody: """{"dataset":"detalle-de-inversiones"}""",
            customHeaders: new Dictionary<string, string> { ["Token"] = "" },
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 1D. API REST real del Portal de Datos Abiertos del MEF - Detalle de Recursos y Resource IDs (Formato 12B)
        results.Add(await ExecuteProbeAsync(
            client,
            id: "03b_mef_portal_rest_recursos_formato12b",
            nombreFuente: "MEF Portal Datos Abiertos REST (getDatasetDetalle 'formato-12b-de-de-inversiones')",
            url: mefPortalDatasetDetailUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: "https://datosabiertos.mef.gob.pe/dataset/formato-12b-de-de-inversiones",
            formBody: null,
            jsonBody: """{"dataset":"formato-12b-de-de-inversiones"}""",
            customHeaders: new Dictionary<string, string> { ["Token"] = "" },
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // -------------------------------------------------------------------------
        // 2. SSI (SISTEMA DE SEGUIMIENTO DE INVERSIONES - MEF / INVIERTE.PE)
        // -------------------------------------------------------------------------
        Console.WriteLine("\n[2/4] Evaluando Endpoints JSON del SSI (ofi5.mef.gob.pe/invierteWS & ssi)...");

        // 2A. Datos Generales, Institucionalidad, Viabilidad y Fase de Ejecución (traeDetInvSSI) - SIN headers de navegador
        var ssiDetInvUrl = "https://ofi5.mef.gob.pe/invierteWS/Ssi/traeDetInvSSI";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "04_ssi_traeDetInvSSI_sin_headers",
            nombreFuente: "SSI JSON - traeDetInvSSI (Datos Generales - Sin Headers Navegador)",
            url: ssiDetInvUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: false,
            referer: null,
            formBody: new Dictionary<string, string> { ["id"] = cui, ["tipo"] = "SIAF" },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 2B. Datos Generales, Institucionalidad, Viabilidad y Fase de Ejecución (traeDetInvSSI) - CON headers de navegador
        results.Add(await ExecuteProbeAsync(
            client,
            id: "05_ssi_traeDetInvSSI_con_headers",
            nombreFuente: "SSI JSON - traeDetInvSSI (Datos Generales - Con Headers AJAX)",
            url: ssiDetInvUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: $"https://ofi5.mef.gob.pe/ssi/Ssi/Index?codigo={cui}&tipo=2",
            formBody: new Dictionary<string, string> { ["id"] = cui, ["tipo"] = "SIAF" },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 2C. Ejecución Financiera SIAF Anual: PIA, PIM, Certificación, Compromiso Anual y Devengado (traeDevengSSI tipo=DEV2)
        var ssiDevengUrl = "https://ofi5.mef.gob.pe/invierteWS/Dashboard/traeDevengSSI";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "06_ssi_traeDevengSSI_anual_pia_pim_cert_comp_dev",
            nombreFuente: "SSI JSON - traeDevengSSI tipo=DEV2 (PIA, PIM, Cert, Comp, Dev por Año)",
            url: ssiDevengUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: $"https://ofi5.mef.gob.pe/ssi/Ssi/Index?codigo={cui}&tipo=2",
            formBody: new Dictionary<string, string> { ["id"] = cui, ["tipo"] = "DEV2" },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 2D. Resumen Financiero Acumulado y Año Actual (traeDevengSSI tipo=FINAN)
        results.Add(await ExecuteProbeAsync(
            client,
            id: "07_ssi_traeDevengSSI_resumen_finan",
            nombreFuente: "SSI JSON - traeDevengSSI tipo=FINAN (PIM Vigente, Devengado Acumulado)",
            url: ssiDevengUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: $"https://ofi5.mef.gob.pe/ssi/Ssi/Index?codigo={cui}&tipo=2",
            formBody: new Dictionary<string, string> { ["id"] = cui, ["tipo"] = "FINAN" },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 2E. Seguimiento Formato 12-B JSON: Avance Físico, Avance de Ejecución, Fecha Últ. Act. (traeInfSeguimF12B)
        var ssiF12BJsonUrl = "https://ofi5.mef.gob.pe/invierteWS/Ssi/traeInfSeguimF12B";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "08_ssi_traeInfSeguimF12B_json",
            nombreFuente: "SSI JSON - traeInfSeguimF12B (Formato 12-B Avance Físico y Ejecución)",
            url: ssiF12BJsonUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: $"https://ofi5.mef.gob.pe/inviertews/Repseguim/ResumF12B?codigo={cui}",
            formBody: new Dictionary<string, string> { ["id"] = cui },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // -------------------------------------------------------------------------
        // 3. OTRAS FUENTES PÚBLICAS RELEVANTES (INFOBRAS, SEACE, GEOINVIERTE)
        // -------------------------------------------------------------------------
        Console.WriteLine("\n[3/4] Evaluando Interoperabilidad DWH (SEACE, INFOBRAS, Obras Paralizadas, GeoInvierte)...");

        // 3A. Contratos SEACE vinculados al CUI vía DataWarehouse SSI (traeContratoSeaceDWH)
        var ssiSeaceDwhUrl = "https://ofi5.mef.gob.pe/invierteWS/Ssi/traeContratoSeaceDWH";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "09_ssi_dwh_contratos_seace",
            nombreFuente: "SSI/SEACE DWH JSON - traeContratoSeaceDWH (Contratos por CUI)",
            url: ssiSeaceDwhUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: $"https://ofi5.mef.gob.pe/ssi/Ssi/Index?codigo={cui}&tipo=2",
            formBody: new Dictionary<string, string> { ["id"] = cui, ["codsnip"] = "299025", ["vers"] = "v2" },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 3B. Obras INFOBRAS (Contraloría) vinculadas al CUI vía DataWarehouse SSI (traeDatosObraDWH)
        var ssiInfobrasDwhUrl = "https://ofi5.mef.gob.pe/ssi/Ssi/traeDatosObraDWH";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "10_ssi_dwh_infobras_contraloria",
            nombreFuente: "SSI/INFOBRAS DWH JSON - traeDatosObraDWH (Obras Contraloría por CUI)",
            url: ssiInfobrasDwhUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: $"https://ofi5.mef.gob.pe/ssi/Ssi/Index?codigo={cui}&tipo=2",
            formBody: new Dictionary<string, string> { ["id"] = cui },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 3C. Registro de Obras Paralizadas Ley 31589 (Avance Físico, Motivo, Código Infobras)
        var ssiParalizaUrl = "https://ofi5.mef.gob.pe/invierte/paraliza/traeListaParalizaPublico";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "11_ssi_obras_paralizadas_ley31589",
            nombreFuente: "Invierte.pe JSON - traeListaParalizaPublico (Obras Paralizadas e Infobras)",
            url: ssiParalizaUrl,
            method: HttpMethod.Post,
            cui: cui,
            useBrowserHeaders: true,
            referer: $"https://ofi5.mef.gob.pe/ssi/Ssi/Index?codigo={cui}&tipo=2",
            formBody: new Dictionary<string, string> { ["id"] = cui },
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 3D. GeoInvierte MEF (ArcGIS REST Service) - Coordenadas, Ubigeo (Departamento, Provincia, Distrito) por CUI
        var geoInvierteUrl = $"https://ws.mineco.gob.pe/server/rest/services/cartografia_pip_georef_edicion_lectura/MapServer/0/query?where=COD_UNICO%3D{cui}&outFields=*&returnGeometry=false&f=json";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "12_geoinvierte_arcgis_ubigeo",
            nombreFuente: "GeoInvierte MEF ArcGIS REST (Georreferenciación y Ubigeo por CUI)",
            url: geoInvierteUrl,
            method: HttpMethod.Get,
            cui: cui,
            useBrowserHeaders: true,
            referer: "https://ofi5.mef.gob.pe/ssi/",
            formBody: null,
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));
        await PoliteDelayAsync();

        // 3E. Contrataciones Abiertas OECE/SEACE (API OCDS)
        var seaceOcdsUrl = $"https://contratacionesabiertas.oece.gob.pe/api/v1/records?q={cui}&page=1";
        results.Add(await ExecuteProbeAsync(
            client,
            id: "13_seace_contrataciones_abiertas_ocds",
            nombreFuente: "Contrataciones Abiertas OECE/SEACE (API OCDS v1)",
            url: seaceOcdsUrl,
            method: HttpMethod.Get,
            cui: cui,
            useBrowserHeaders: true,
            referer: "https://contratacionesabiertas.oece.gob.pe/",
            formBody: null,
            jsonBody: null,
            customHeaders: null,
            responsesDir: responsesDir));

        // -------------------------------------------------------------------------
        // 4. GUARDAR RESUMEN CONSOLIDADO JSON
        // -------------------------------------------------------------------------
        Console.WriteLine("\n[4/4] Guardando reporte consolidado de telemetría...");
        var summaryPath = Path.Combine(responsesDir, "00_resumen_telemetria.json");
        var summaryJson = JsonSerializer.Serialize(results, JsonPrettyOptions);
        await File.WriteAllTextAsync(summaryPath, summaryJson, Encoding.UTF8);

        Console.WriteLine($"\nDiagnóstico finalizado. Resumen guardado en: {summaryPath}");
        return 0;
    }

    private static async Task<ProbeResult> ExecuteProbeAsync(
        HttpClient client,
        string id,
        string nombreFuente,
        string url,
        HttpMethod method,
        string cui,
        bool useBrowserHeaders,
        string? referer,
        Dictionary<string, string>? formBody,
        string? jsonBody,
        Dictionary<string, string>? customHeaders,
        string responsesDir)
    {
        Console.WriteLine($"  -> Ejecutando [{id}] {nombreFuente}");
        Console.WriteLine($"     {method.Method} {url}");

        using var request = new HttpRequestMessage(method, url);

        if (useBrowserHeaders)
        {
            request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
            request.Headers.Accept.ParseAdd("application/json, text/javascript, */*; q=0.01");
            request.Headers.AcceptLanguage.ParseAdd("es-PE,es;q=0.9,en;q=0.8");
            request.Headers.TryAddWithoutValidation("X-Requested-With", "XMLHttpRequest");
            if (!string.IsNullOrWhiteSpace(referer))
            {
                request.Headers.Referrer = new Uri(referer);
            }
        }
        else
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.UserAgent.ParseAdd("PNSR-SGPI-PoC/1.0 (.NET 10.0)");
        }

        if (customHeaders is not null)
        {
            foreach (var kv in customHeaders)
            {
                request.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
            }
        }

        if (formBody is not null)
        {
            request.Content = new FormUrlEncodedContent(formBody);
        }
        else if (jsonBody is not null)
        {
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        }

        var sw = Stopwatch.StartNew();
        int? statusCode = null;
        string statusReason = "N/A";
        string? contentType = null;
        long? contentLength = null;
        string? serverHeader = null;
        bool detectoCaptchaOWaf = false;
        string? errorTipo = null;
        string? errorDetalle = null;
        var responseHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string rawBody = string.Empty;
        string? resumenCampos = null;

        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead);
            sw.Stop();

            statusCode = (int)response.StatusCode;
            statusReason = response.ReasonPhrase ?? response.StatusCode.ToString();
            contentType = response.Content.Headers.ContentType?.ToString();
            serverHeader = response.Headers.Server.ToString();

            foreach (var h in response.Headers)
            {
                responseHeaders[h.Key] = string.Join("; ", h.Value);
            }
            foreach (var h in response.Content.Headers)
            {
                responseHeaders[h.Key] = string.Join("; ", h.Value);
            }

            var bytes = await response.Content.ReadAsByteArrayAsync();
            contentLength = bytes.Length;
            rawBody = Encoding.UTF8.GetString(bytes);

            detectoCaptchaOWaf = DetectWafOrCaptcha(statusCode.Value, rawBody);
            resumenCampos = AnalyzePayloadStructure(rawBody);

            Console.WriteLine($"     [HTTP {statusCode} {statusReason}] Latencia: {sw.ElapsedMilliseconds} ms | Tamaño: {contentLength} bytes | Content-Type: {contentType}");
            if (!string.IsNullOrEmpty(resumenCampos))
            {
                Console.WriteLine($"     Estructura: {resumenCampos}");
            }
        }
        catch (TaskCanceledException ex) when (!ex.CancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            errorTipo = "Timeout (15s)";
            errorDetalle = ex.Message;
            Console.WriteLine($"     [TIMEOUT] Excedió 15s ({sw.ElapsedMilliseconds} ms): {ex.Message}");
        }
        catch (HttpRequestException ex)
        {
            sw.Stop();
            statusCode = ex.StatusCode.HasValue ? (int)ex.StatusCode.Value : null;
            errorTipo = ex.InnerException is AuthenticationException
                ? "TLS/SSL AuthenticationException"
                : $"HttpRequestException ({ex.HttpRequestError})";
            errorDetalle = ex.InnerException is not null
                ? $"{ex.Message} | Inner: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}"
                : ex.Message;
            Console.WriteLine($"     [ERROR HTTP] {errorTipo} ({sw.ElapsedMilliseconds} ms): {errorDetalle}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            errorTipo = ex.GetType().Name;
            errorDetalle = ex.Message;
            Console.WriteLine($"     [EXCEPCIÓN] {errorTipo} ({sw.ElapsedMilliseconds} ms): {errorDetalle}");
        }

        var sampleFileName = $"{id}.json";
        var sampleFilePath = Path.Combine(responsesDir, sampleFileName);
        var truncatedPayload = FormatAndTruncatePayload(rawBody, maxChars: 16000);

        var envelope = new
        {
            probeId = id,
            fuente = nombreFuente,
            endpoint = url,
            metodo = method.Method,
            cuiConsultado = cui,
            timestampUtc = DateTime.UtcNow.ToString("O"),
            latenciaMs = sw.ElapsedMilliseconds,
            httpStatus = statusCode,
            httpReason = statusReason,
            contentType,
            contentLengthBytes = contentLength,
            requiereHeadersNavegador = useBrowserHeaders,
            detectoCaptchaOWaf,
            errorTipo,
            errorDetalle,
            resumenCampos,
            headersRespuesta = responseHeaders,
            bodyPreview = TryParseJsonElement(truncatedPayload) ?? (object)truncatedPayload
        };

        await File.WriteAllTextAsync(sampleFilePath, JsonSerializer.Serialize(envelope, JsonPrettyOptions), Encoding.UTF8);

        return new ProbeResult(
            Id: id,
            NombreFuente: nombreFuente,
            Endpoint: url,
            Metodo: method.Method,
            CuiConsultado: cui,
            Exitoso: statusCode is >= 200 and < 300 && errorTipo is null && !detectoCaptchaOWaf,
            StatusCode: statusCode,
            StatusReason: statusReason,
            LatenciaMs: sw.ElapsedMilliseconds,
            ContentType: contentType,
            ContentLengthBytes: contentLength,
            ServerHeader: serverHeader,
            RequiereHeadersNavegador: useBrowserHeaders,
            DetectoCaptchaOWaf: detectoCaptchaOWaf,
            ErrorTipo: errorTipo,
            ErrorDetalle: errorDetalle,
            ResponseHeaders: responseHeaders,
            PayloadMuestraPath: sampleFileName,
            ResumenCamposDetectados: resumenCampos);
    }

    private static bool DetectWafOrCaptcha(int statusCode, string body)
    {
        if (statusCode is 403 or 429 or 503) return true;
        if (string.IsNullOrWhiteSpace(body)) return false;

        var lower = body.AsSpan(0, Math.Min(body.Length, 4000)).ToString().ToLowerInvariant();
        return lower.Contains("g-recaptcha") ||
               lower.Contains("hcaptcha") ||
               lower.Contains("cf-turnstile") ||
               lower.Contains("incapsula incident") ||
               lower.Contains("access denied") ||
               lower.Contains("the requested url was rejected");
    }

    private static string? AnalyzePayloadStructure(string rawBody)
    {
        if (string.IsNullOrWhiteSpace(rawBody)) return "Respuesta vacía";

        var trimmed = rawBody.TrimStart();
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
        {
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    var props = root.EnumerateObject().Select(p => p.Name).Take(15).ToList();
                    if (root.TryGetProperty("result", out var res) && res.ValueKind == JsonValueKind.Object)
                    {
                        if (res.TryGetProperty("records", out var recs) && recs.ValueKind == JsonValueKind.Array)
                        {
                            var count = recs.GetArrayLength();
                            var firstCols = count > 0 && recs[0].ValueKind == JsonValueKind.Object
                                ? string.Join(", ", recs[0].EnumerateObject().Select(p => p.Name).Take(15))
                                : "sin registros";
                            return $"JSON CKAN Datastore ({count} registros). Columnas: [{firstCols}]";
                        }
                    }
                    return $"JSON Object. Propiedades raíz: [{string.Join(", ", props)}]";
                }
                if (root.ValueKind == JsonValueKind.Array)
                {
                    var len = root.GetArrayLength();
                    var cols = len > 0 && root[0].ValueKind == JsonValueKind.Object
                        ? string.Join(", ", root[0].EnumerateObject().Select(p => p.Name).Take(25))
                        : "array vacío o escalar";
                    return $"JSON Array[{len}]. Campos: [{cols}]";
                }
            }
            catch (Exception ex)
            {
                return $"JSON malformado o truncado ({ex.Message})";
            }
        }

        if (trimmed.StartsWith('<'))
        {
            var titleMatch = System.Text.RegularExpressions.Regex.Match(
                rawBody,
                @"<title[^>]*>(.*?)</title>",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Singleline);
            var title = titleMatch.Success ? titleMatch.Groups[1].Value.Trim() : "Sin <title>";
            return $"Documento HTML (Título: '{title}')";
        }

        return $"Texto plano ({rawBody.Length} caracteres)";
    }

    private static string FormatAndTruncatePayload(string rawBody, int maxChars)
    {
        if (string.IsNullOrEmpty(rawBody)) return string.Empty;
        if (rawBody.Length <= maxChars) return rawBody;
        return rawBody[..maxChars] + $"\n... [TRUNCADO A {maxChars} CARACTERES DE {rawBody.Length} TOTALES]";
    }

    private static JsonElement? TryParseJsonElement(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.TrimStart();
        if (!t.StartsWith('{') && !t.StartsWith('[')) return null;
        try
        {
            using var doc = JsonDocument.Parse(text);
            return doc.RootElement.Clone();
        }
        catch
        {
            return null;
        }
    }

    private static Task PoliteDelayAsync() => Task.Delay(TimeSpan.FromMilliseconds(1100));
}
