// ============================================================================
// Archivo: IExternalIntegrationService.cs
// Capa:    PNSR.SGPI.Application - Interfaces
// Descripción: Define el contrato para la integración con APIs externas
//              gubernamentales (SEACE, SSI-MEF, SSP-MVCS).
// ============================================================================

namespace PNSR.SGPI.Application.Interfaces;

/// <summary>
/// Contrato de servicio para la integración con sistemas externos del Estado Peruano.
/// Cada método recibe un Código Único de Inversión (CUI) de 7 dígitos y retorna
/// los datos asociados al proyecto de inversión.
/// </summary>
public interface IExternalIntegrationService
{
    /// <summary>
    /// Obtiene los datos de contrataciones públicas desde el SEACE
    /// (Sistema Electrónico de Contrataciones del Estado).
    /// </summary>
    /// <param name="cui">Código Único de Inversión (7 dígitos).</param>
    /// <returns>Resultado con los datos de contratación del proyecto.</returns>
    Task<ExternalApiResponse> ObtenerDatosSeaceAsync(string cui);

    /// <summary>
    /// Obtiene los datos de seguimiento de inversiones desde el SSI del MEF
    /// (Sistema de Seguimiento de Inversiones del Ministerio de Economía y Finanzas).
    /// </summary>
    /// <param name="cui">Código Único de Inversión (7 dígitos).</param>
    /// <returns>Resultado con los datos financieros y de ejecución del proyecto.</returns>
    Task<ExternalApiResponse> ObtenerDatosMefAsync(string cui);

    /// <summary>
    /// Obtiene los datos del SSP del MVCS
    /// (Sistema de Seguimiento de Proyectos del Ministerio de Vivienda,
    /// Construcción y Saneamiento).
    /// </summary>
    /// <param name="cui">Código Único de Inversión (7 dígitos).</param>
    /// <returns>Resultado con los datos de seguimiento físico del proyecto.</returns>
    Task<ExternalApiResponse> ObtenerDatosSspAsync(string cui);
}

/// <summary>
/// Record que encapsula la respuesta genérica de las APIs externas.
/// Se utiliza como DTO de transferencia entre capas.
/// </summary>
/// <param name="Exitoso">Indica si la consulta fue exitosa.</param>
/// <param name="Mensaje">Mensaje descriptivo del resultado o del error.</param>
/// <param name="Datos">Objeto dinámico con los datos retornados por la API externa.</param>
public record ExternalApiResponse(
    bool Exitoso,
    string Mensaje,
    object? Datos = null
);
