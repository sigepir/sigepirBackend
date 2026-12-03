using PNSR.SGPI.Application.DTOs.Ssp;

namespace PNSR.SGPI.Application.Interfaces;

/// <summary>
/// Caso de uso de consulta y sincronización paginada contra la API de Monitoreo del SSP-MVCS.
/// Recorre páginas respetando la regla de paginación por proyecto (y no por filas en secciones 1-N)
/// y excluye temporalmente cualquier lógica de proyectos paralizados.
/// </summary>
public interface ISspSincronizacionService
{
    /// <summary>
    /// Consulta una sección específica (tipo 1 al 10) para un único <paramref name="idProyecto"/>.
    /// </summary>
    Task<object> ConsultarProyectoPorSeccionAsync(
        int idProyecto,
        SspSeccionTipo tipo,
        CancellationToken ct = default);

    /// <summary>
    /// Recorre todas las páginas de una sección (tipo 1 al 10) hasta agotar los proyectos disponibles.
    /// </summary>
    Task<SspSincronizacionSeccionResultDto> SincronizarSeccionAsync(
        SspSeccionTipo tipo,
        int? pageSize = null,
        CancellationToken ct = default);

    /// <summary>
    /// Obtiene de forma fuertemente tipada todos los registros paginados de una sección.
    /// </summary>
    Task<IReadOnlyList<T>> DescargarSeccionCompletaAsync<T>(
        SspSeccionTipo tipo,
        Func<T, int?> projectIdSelector,
        int? pageSize = null,
        CancellationToken ct = default);
}
