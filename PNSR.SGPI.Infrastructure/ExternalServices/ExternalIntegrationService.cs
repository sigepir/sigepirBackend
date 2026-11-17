// ============================================================================
// Archivo: ExternalIntegrationService.cs
// Capa:    PNSR.SGPI.Infrastructure - Servicios Externos
// Descripción: Implementación del servicio de integración con APIs externas
//              gubernamentales. Utiliza IHttpClientFactory para crear clientes
//              HTTP nombrados y consultar SEACE, SSI-MEF y SSP-MVCS.
// ============================================================================

using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Infrastructure.ExternalServices;

/// <summary>
/// Servicio que implementa la integración con las APIs externas del Estado Peruano.
/// Utiliza clientes HTTP nombrados registrados en el contenedor de DI.
/// </summary>
public partial class ExternalIntegrationService : IExternalIntegrationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ExternalIntegrationService> _logger;

    /// <summary>Expresión regular compilada para validar el formato del CUI (7 dígitos).</summary>
    [GeneratedRegex(@"^\d{7}$")]
    private static partial Regex CuiRegex();

    /// <summary>
    /// Constructor con inyección de dependencias.
    /// </summary>
    /// <param name="httpClientFactory">Fábrica de clientes HTTP.</param>
    /// <param name="logger">Logger para registro de eventos y errores.</param>
    public ExternalIntegrationService(
        IHttpClientFactory httpClientFactory,
        ILogger<ExternalIntegrationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ExternalApiResponse> ObtenerDatosSeaceAsync(string cui)
    {
        return await ConsultarApiExternaAsync("SeaceClient", cui, "SEACE");
    }

    /// <inheritdoc />
    public async Task<ExternalApiResponse> ObtenerDatosMefAsync(string cui)
    {
        return await ConsultarApiExternaAsync("SsiMefClient", cui, "SSI-MEF");
    }

    /// <inheritdoc />
    public async Task<ExternalApiResponse> ObtenerDatosSspAsync(string cui)
    {
        return await ConsultarApiExternaAsync("SspMvcsClient", cui, "SSP-MVCS");
    }

    // =========================================================================
    // Método privado reutilizable para consultar cualquier API externa
    // =========================================================================

    /// <summary>
    /// Realiza la consulta a una API externa utilizando el cliente HTTP nombrado.
    /// Incluye validación del CUI y manejo de excepciones.
    /// </summary>
    /// <param name="clientName">Nombre del cliente HTTP registrado en DI.</param>
    /// <param name="cui">Código Único de Inversión (7 dígitos).</param>
    /// <param name="nombreApi">Nombre descriptivo de la API (para logging).</param>
    /// <returns>Respuesta encapsulada con el resultado de la consulta.</returns>
    private async Task<ExternalApiResponse> ConsultarApiExternaAsync(
        string clientName,
        string cui,
        string nombreApi)
    {
        try
        {
            // Validación del formato del CUI
            if (string.IsNullOrWhiteSpace(cui) || !CuiRegex().IsMatch(cui))
            {
                _logger.LogWarning(
                    "CUI inválido '{Cui}' para consulta a {NombreApi}.", cui, nombreApi);

                return new ExternalApiResponse(
                    Exitoso: false,
                    Mensaje: $"El CUI '{cui}' no tiene el formato válido. Debe ser un código de 7 dígitos.");
            }

            _logger.LogInformation(
                "Consultando {NombreApi} con CUI: {Cui}...", nombreApi, cui);

            // Crea el cliente HTTP nombrado desde la fábrica
            var httpClient = _httpClientFactory.CreateClient(clientName);

            // Realiza la petición GET al endpoint de consulta por CUI
            var response = await httpClient.GetAsync($"proyectos/{cui}");

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "La API de {NombreApi} respondió con código {StatusCode} para CUI: {Cui}.",
                    nombreApi, (int)response.StatusCode, cui);

                return new ExternalApiResponse(
                    Exitoso: false,
                    Mensaje: $"La API de {nombreApi} respondió con código HTTP {(int)response.StatusCode}.");
            }

            // Deserializa la respuesta JSON
            var datos = await response.Content.ReadFromJsonAsync<object>();

            _logger.LogInformation(
                "Consulta exitosa a {NombreApi} para CUI: {Cui}.", nombreApi, cui);

            return new ExternalApiResponse(
                Exitoso: true,
                Mensaje: $"Datos obtenidos exitosamente desde {nombreApi}.",
                Datos: datos);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "Error de conexión al consultar {NombreApi} con CUI: {Cui}.", nombreApi, cui);

            return new ExternalApiResponse(
                Exitoso: false,
                Mensaje: $"Error de conexión con {nombreApi}: {ex.Message}");
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex,
                "Timeout al consultar {NombreApi} con CUI: {Cui}.", nombreApi, cui);

            return new ExternalApiResponse(
                Exitoso: false,
                Mensaje: $"La consulta a {nombreApi} excedió el tiempo de espera.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error inesperado al consultar {NombreApi} con CUI: {Cui}.", nombreApi, cui);

            return new ExternalApiResponse(
                Exitoso: false,
                Mensaje: $"Error inesperado al consultar {nombreApi}: {ex.Message}");
        }
    }
}
