using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.ExternalServices.Ssp;

/// <summary>
/// Proveedor thread-safe del token Bearer JWT emitido por la API SSP-MVCS.
/// </summary>
public interface ISspTokenProvider
{
    /// <summary>
    /// Obtiene un token JWT vigente desde caché o invocando POST /api/v1/auth/login.
    /// </summary>
    Task<string> GetTokenAsync(bool forceRefresh = false, CancellationToken ct = default);

    /// <summary>
    /// Invalida el token en caché solo si coincide con el token que provocó un 401 Unauthorized,
    /// evitando que múltiples hilos invaliden un token ya renovado por otro hilo.
    /// </summary>
    Task InvalidateTokenAsync(string? rejectedToken, CancellationToken ct = default);
}

/// <summary>
/// Implementación thread-safe con <see cref="SemaphoreSlim"/> que cachea el JWT hasta cerca
/// de <c>data.expiresAt</c> y lo renueva automáticamente cuando expira o tras recibir 401 Unauthorized.
/// </summary>
public sealed class SspTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<SspOptions> optionsAccessor,
    TimeProvider timeProvider,
    ILogger<SspTokenProvider> logger) : ISspTokenProvider, IDisposable
{
    public const string AuthHttpClientName = "SspMonitoreoAuthClient";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private string? _cachedToken;
    private DateTimeOffset _expiresAtUtc = DateTimeOffset.MinValue;

    public async Task<string> GetTokenAsync(bool forceRefresh = false, CancellationToken ct = default)
    {
        var opts = optionsAccessor.Value;
        var margin = TimeSpan.FromSeconds(Math.Max(15, opts.TokenSafetyMarginSeconds));

        // Lectura rápida sin bloqueo si el token sigue vigente dentro del margen de seguridad
        if (!forceRefresh && HasValidCachedToken(margin))
        {
            return _cachedToken!;
        }

        await _syncLock.WaitAsync(ct);
        try
        {
            // Doble verificación (double-checked locking) por si otro hilo ya renovó el token
            if (!forceRefresh && HasValidCachedToken(margin))
            {
                return _cachedToken!;
            }

            if (string.IsNullOrWhiteSpace(opts.Usuario) || string.IsNullOrWhiteSpace(opts.Clave))
            {
                throw new InvalidOperationException(
                    "Las credenciales 'SspApi:Usuario' y 'SspApi:Clave' no están configuradas para autenticar contra la API SSP-MVCS.");
            }

            var client = httpClientFactory.CreateClient(AuthHttpClientName);
            var request = new SspLoginRequestDto(opts.Usuario, opts.Clave);

            logger.LogInformation("SspTokenProvider: solicitando nuevo token JWT a POST auth/login del SSP-MVCS.");

            using var response = await client.PostAsJsonAsync("auth/login", request, JsonOptions, ct);
            var rawBody = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "SspTokenProvider: fallo HTTP {StatusCode} en auth/login del SSP-MVCS. Respuesta: {Body}",
                    (int)response.StatusCode, rawBody);
                throw new HttpRequestException(
                    $"Error al autenticar contra la API SSP-MVCS (HTTP {(int)response.StatusCode}).",
                    null,
                    response.StatusCode);
            }

            var envelope = JsonSerializer.Deserialize<SspApiResponse<SspLoginResponseDto>>(rawBody, JsonOptions);
            if (envelope is null || !envelope.Success || envelope.Data is null || string.IsNullOrWhiteSpace(envelope.Data.Token))
            {
                var errDetail = envelope?.Errors is { Count: > 0 }
                    ? string.Join(" | ", envelope.Errors)
                    : envelope?.Message ?? "Respuesta de autenticación vacía o inválida.";
                throw new InvalidOperationException($"Autenticación SSP-MVCS rechazada: {errDetail}");
            }

            _cachedToken = envelope.Data.Token;
            // Si expiresAt viene válido se usa directamente; en caso contrario se asume 30 min conservadores
            _expiresAtUtc = envelope.Data.ExpiresAt > timeProvider.GetUtcNow()
                ? envelope.Data.ExpiresAt.ToUniversalTime()
                : timeProvider.GetUtcNow().AddMinutes(30);

            logger.LogInformation(
                "SspTokenProvider: token SSP-MVCS obtenido para usuarioId={UsuarioId} ({Nombre}); expira en {ExpiresAt:O}.",
                envelope.Data.UsuarioId, envelope.Data.Nombre, _expiresAtUtc);

            return _cachedToken;
        }
        finally
        {
            _syncLock.Release();
        }
    }

    public async Task InvalidateTokenAsync(string? rejectedToken, CancellationToken ct = default)
    {
        await _syncLock.WaitAsync(ct);
        try
        {
            if (string.IsNullOrEmpty(rejectedToken) || string.Equals(_cachedToken, rejectedToken, StringComparison.Ordinal))
            {
                _cachedToken = null;
                _expiresAtUtc = DateTimeOffset.MinValue;
                logger.LogWarning("SspTokenProvider: token SSP-MVCS en caché invalidado tras 401 Unauthorized.");
            }
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private bool HasValidCachedToken(TimeSpan safetyMargin) =>
        !string.IsNullOrWhiteSpace(_cachedToken) &&
        timeProvider.GetUtcNow().Add(safetyMargin) < _expiresAtUtc;

    public void Dispose() => _syncLock.Dispose();
}
