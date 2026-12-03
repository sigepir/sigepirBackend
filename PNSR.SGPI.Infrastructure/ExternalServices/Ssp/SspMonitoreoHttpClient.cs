using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.ExternalServices.Ssp;

/// <summary>
/// Cliente HTTP tipado para GET /api/v1/pnsr/monitoreo (SSP-MVCS) con renovación de JWT en 401
/// y reintentos con backoff exponencial ante fallos transitorios.
/// </summary>
public sealed class SspMonitoreoHttpClient(
    HttpClient httpClient,
    ISspTokenProvider tokenProvider,
    IOptions<SspOptions> optionsAccessor,
    ILogger<SspMonitoreoHttpClient> logger) : ISspMonitoreoClient
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonSerializerOptions();

    public async Task<IReadOnlyList<T>> ConsultarSeccionAsync<T>(
        SspSeccionTipo tipo,
        int? idProyecto = null,
        int? pageNumber = null,
        int? pageSize = null,
        CancellationToken ct = default)
    {
        if (!Enum.IsDefined(tipo))
            throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "El parámetro 'tipo' debe estar entre 1 y 10.");

        var opts = optionsAccessor.Value;
        var relativeUrl = BuildMonitoreoRelativeUrl(tipo, idProyecto, pageNumber, pageSize, opts.DefaultPageSize);
        var maxRetries = Math.Max(0, opts.MaxRetryAttempts);
        var retriedAfter401 = false;

        for (var attempt = 0; ; attempt++)
        {
            var token = await tokenProvider.GetTokenAsync(forceRefresh: false, ct);

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

                // Renovación automática de token cuando el SSP responde 401 Unauthorized (1 solo reintento de auth)
                if (response.StatusCode == HttpStatusCode.Unauthorized && !retriedAfter401)
                {
                    retriedAfter401 = true;
                    logger.LogWarning(
                        "SspMonitoreoHttpClient: HTTP 401 consultando {Url}. Renovando token JWT y reintentando.",
                        relativeUrl);
                    await tokenProvider.InvalidateTokenAsync(token, ct);
                    await tokenProvider.GetTokenAsync(forceRefresh: true, ct);
                    continue;
                }

                // Reintento con backoff exponencial para fallos transitorios (429 o 5xx)
                if (IsTransientStatus(response.StatusCode) && attempt < maxRetries)
                {
                    var delay = ComputeBackoffDelay(attempt);
                    logger.LogWarning(
                        "SspMonitoreoHttpClient: HTTP {StatusCode} transitorio en {Url}. Reintento {Attempt}/{Max} en {DelayMs} ms.",
                        (int)response.StatusCode, relativeUrl, attempt + 1, maxRetries, (int)delay.TotalMilliseconds);
                    await Task.Delay(delay, ct);
                    continue;
                }

                var body = await response.Content.ReadAsStringAsync(ct);

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogError(
                        "SspMonitoreoHttpClient: error HTTP {StatusCode} en {Url}. Respuesta: {Body}",
                        (int)response.StatusCode, relativeUrl, body);
                    throw new HttpRequestException(
                        $"La API SSP-MVCS respondió HTTP {(int)response.StatusCode} para '{relativeUrl}'.",
                        null,
                        response.StatusCode);
                }

                var envelope = JsonSerializer.Deserialize<SspApiResponse<List<T>>>(body, JsonOptions);
                if (envelope is null)
                {
                    throw new InvalidOperationException($"No se pudo deserializar la respuesta JSON del SSP para '{relativeUrl}'.");
                }

                if (!envelope.Success)
                {
                    var errors = envelope.Errors is { Count: > 0 }
                        ? string.Join(" | ", envelope.Errors)
                        : envelope.Message ?? "Error no especificado por la API SSP.";
                    logger.LogError(
                        "SspMonitoreoHttpClient: API SSP devolvió success=false en {Url}. Detalle: {Errors}",
                        relativeUrl, errors);
                    throw new InvalidOperationException($"La API SSP-MVCS indicó error (success=false): {errors}");
                }

                return envelope.Data ?? [];
            }
            catch (HttpRequestException ex) when (attempt < maxRetries && ex.StatusCode is null)
            {
                var delay = ComputeBackoffDelay(attempt);
                logger.LogWarning(
                    ex,
                    "SspMonitoreoHttpClient: fallo de red en {Url}. Reintento {Attempt}/{Max} en {DelayMs} ms.",
                    relativeUrl, attempt + 1, maxRetries, (int)delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested && attempt < maxRetries)
            {
                var delay = ComputeBackoffDelay(attempt);
                logger.LogWarning(
                    ex,
                    "SspMonitoreoHttpClient: timeout en {Url}. Reintento {Attempt}/{Max} en {DelayMs} ms.",
                    relativeUrl, attempt + 1, maxRetries, (int)delay.TotalMilliseconds);
                await Task.Delay(delay, ct);
            }
        }
    }

    public Task<IReadOnlyList<SspProyectoDatosGeneralesDto>> ObtenerDatosGeneralesAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoDatosGeneralesDto>(SspSeccionTipo.DatosGeneralesUbicacion, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoFinanciamientoDto>> ObtenerFinanciamientoAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoFinanciamientoDto>(SspSeccionTipo.FinanciamientoMefPia, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoContratoDto>> ObtenerContratosAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoContratoDto>(SspSeccionTipo.ContratosObraSupervision, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoAvanceSeguimientoDto>> ObtenerAvancesSeguimientoAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoAvanceSeguimientoDto>(SspSeccionTipo.AvancesPlazosSeguimiento, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoLiquidacionDto>> ObtenerLiquidacionAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoLiquidacionDto>(SspSeccionTipo.LiquidacionRecepcion, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoAdelantoDto>> ObtenerAdelantosAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoAdelantoDto>(SspSeccionTipo.Adelantos, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoCartaFianzaDto>> ObtenerCartasFianzaAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoCartaFianzaDto>(SspSeccionTipo.CartasFianza, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoValorizacionDto>> ObtenerValorizacionesAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoValorizacionDto>(SspSeccionTipo.Valorizaciones, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoAmpliacionPresupuestoDto>> ObtenerAmpliacionesPresupuestosAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoAmpliacionPresupuestoDto>(SspSeccionTipo.AmpliacionesPresupuestos, idProyecto, pageNumber, pageSize, ct);

    public Task<IReadOnlyList<SspProyectoMetaSaneamientoDto>> ObtenerMetasSaneamientoAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default) =>
        ConsultarSeccionAsync<SspProyectoMetaSaneamientoDto>(SspSeccionTipo.MetasSaneamiento, idProyecto, pageNumber, pageSize, ct);

    private static string BuildMonitoreoRelativeUrl(
        SspSeccionTipo tipo,
        int? idProyecto,
        int? pageNumber,
        int? pageSize,
        int defaultPageSize)
    {
        var query = new List<string> { $"tipo={(int)tipo}" };

        if (idProyecto.HasValue)
        {
            // Cuando se envía idProyecto la API SSP ignora paginación y consulta un proyecto específico
            query.Add($"idProyecto={idProyecto.Value}");
        }
        else
        {
            var page = Math.Max(1, pageNumber ?? 1);
            var size = Math.Clamp(pageSize ?? defaultPageSize, 1, 500);
            query.Add($"pageNumber={page}");
            query.Add($"pageSize={size}");
        }

        return $"pnsr/monitoreo?{string.Join('&', query)}";
    }

    private static bool IsTransientStatus(HttpStatusCode statusCode) =>
        statusCode == HttpStatusCode.TooManyRequests ||
        statusCode == HttpStatusCode.RequestTimeout ||
        (int)statusCode >= 500;

    private static TimeSpan ComputeBackoffDelay(int attempt)
    {
        var baseMs = 400 * Math.Pow(2, attempt);
        var jitterMs = Random.Shared.Next(50, 250);
        return TimeSpan.FromMilliseconds(Math.Min(8000, baseMs + jitterMs));
    }

    private static JsonSerializerOptions CreateJsonSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };
        options.Converters.Add(new FlexibleNullableBoolConverter());
        options.Converters.Add(new FlexibleNullableDateTimeConverter());
        return options;
    }

    /// <summary>
    /// Convierte flags que el SSP puede enviar como bool, 0/1 o "S"/"N"/"true"/"false".
    /// </summary>
    private sealed class FlexibleNullableBoolConverter : JsonConverter<bool?>
    {
        public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return reader.TokenType switch
            {
                JsonTokenType.Null => null,
                JsonTokenType.True => true,
                JsonTokenType.False => false,
                JsonTokenType.Number => reader.TryGetInt32(out var n) ? n != 0 : null,
                JsonTokenType.String => ParseBoolString(reader.GetString()),
                _ => null
            };
        }

        public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
        {
            if (value.HasValue) writer.WriteBooleanValue(value.Value);
            else writer.WriteNullValue();
        }

        private static bool? ParseBoolString(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            var s = raw.Trim();
            if (bool.TryParse(s, out var b)) return b;
            return s.ToUpperInvariant() switch
            {
                "1" or "S" or "SI" or "SÍ" or "Y" or "YES" => true,
                "0" or "N" or "NO" => false,
                _ => null
            };
        }
    }

    /// <summary>
    /// Convierte fechas ISO-8601 o cadenas vacías ("") sin lanzar excepción al deserializar.
    /// </summary>
    private sealed class FlexibleNullableDateTimeConverter : JsonConverter<DateTime?>
    {
        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return null;
            if (reader.TokenType == JsonTokenType.String)
            {
                var raw = reader.GetString();
                if (string.IsNullOrWhiteSpace(raw)) return null;
                if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                    return dt;
                if (DateTime.TryParse(raw, CultureInfo.GetCultureInfo("es-PE"), DateTimeStyles.None, out dt))
                    return dt;
                return null;
            }
            return reader.GetDateTime();
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (value.HasValue) writer.WriteStringValue(value.Value);
            else writer.WriteNullValue();
        }
    }
}
