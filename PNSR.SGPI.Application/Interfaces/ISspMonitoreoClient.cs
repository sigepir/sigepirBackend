using PNSR.SGPI.Application.DTOs.Ssp;

namespace PNSR.SGPI.Application.Interfaces;

/// <summary>
/// Puerto de salida para consultar la API oficial de Información del SSP del MVCS
/// (GET /api/v1/pnsr/monitoreo) por sección (tipo 1 al 10), paginado o por proyecto puntual.
/// </summary>
public interface ISspMonitoreoClient
{
    /// <summary>
    /// Método genérico seguro para consultar cualquier sección (tipo 1 al 10) de /pnsr/monitoreo.
    /// Si <paramref name="idProyecto"/> tiene valor, la API ignora la paginación y consulta solo ese proyecto.
    /// </summary>
    Task<IReadOnlyList<T>> ConsultarSeccionAsync<T>(
        SspSeccionTipo tipo,
        int? idProyecto = null,
        int? pageNumber = null,
        int? pageSize = null,
        CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoDatosGeneralesDto>> ObtenerDatosGeneralesAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoFinanciamientoDto>> ObtenerFinanciamientoAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoContratoDto>> ObtenerContratosAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoAvanceSeguimientoDto>> ObtenerAvancesSeguimientoAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoLiquidacionDto>> ObtenerLiquidacionAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoAdelantoDto>> ObtenerAdelantosAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoCartaFianzaDto>> ObtenerCartasFianzaAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoValorizacionDto>> ObtenerValorizacionesAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoAmpliacionPresupuestoDto>> ObtenerAmpliacionesPresupuestosAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);

    Task<IReadOnlyList<SspProyectoMetaSaneamientoDto>> ObtenerMetasSaneamientoAsync(
        int? idProyecto = null, int? pageNumber = null, int? pageSize = null, CancellationToken ct = default);
}
