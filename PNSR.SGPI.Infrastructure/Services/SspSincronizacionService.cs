using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure.Configuration;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// Consulta y sincronización paginada contra la API de Monitoreo del SSP-MVCS.
/// En secciones 1-N (tipos 6, 7 y 8), pageSize cuenta proyectos distintos, no filas.
/// La lógica de proyectos paralizados permanece excluida mientras el módulo SSP está en ajuste.
/// </summary>
public sealed class SspSincronizacionService(
    ISspMonitoreoClient sspClient,
    IOptions<SspOptions> optionsAccessor,
    TimeProvider timeProvider,
    ILogger<SspSincronizacionService> logger) : ISspSincronizacionService
{
    private static bool EsSeccionUnoAMuchos(SspSeccionTipo tipo) =>
        tipo is SspSeccionTipo.Adelantos or SspSeccionTipo.CartasFianza or SspSeccionTipo.Valorizaciones;

    public async Task<object> ConsultarProyectoPorSeccionAsync(
        int idProyecto,
        SspSeccionTipo tipo,
        CancellationToken ct = default)
    {
        if (idProyecto <= 0)
            throw new ArgumentOutOfRangeException(nameof(idProyecto), "El idProyecto debe ser mayor que cero.");

        // Al consultar por idProyecto se omite paginación según contrato oficial del SSP
        return tipo switch
        {
            SspSeccionTipo.DatosGeneralesUbicacion => await sspClient.ObtenerDatosGeneralesAsync(idProyecto, ct: ct),
            SspSeccionTipo.FinanciamientoMefPia => await sspClient.ObtenerFinanciamientoAsync(idProyecto, ct: ct),
            SspSeccionTipo.ContratosObraSupervision => await sspClient.ObtenerContratosAsync(idProyecto, ct: ct),
            SspSeccionTipo.AvancesPlazosSeguimiento => await sspClient.ObtenerAvancesSeguimientoAsync(idProyecto, ct: ct),
            SspSeccionTipo.LiquidacionRecepcion => await sspClient.ObtenerLiquidacionAsync(idProyecto, ct: ct),
            SspSeccionTipo.Adelantos => await sspClient.ObtenerAdelantosAsync(idProyecto, ct: ct),
            SspSeccionTipo.CartasFianza => await sspClient.ObtenerCartasFianzaAsync(idProyecto, ct: ct),
            SspSeccionTipo.Valorizaciones => await sspClient.ObtenerValorizacionesAsync(idProyecto, ct: ct),
            // EXCLUSIÓN TEMPORAL: tipo 9 se consulta solo como datos de ampliaciones/presupuestos sin lógica de paralizados
            SspSeccionTipo.AmpliacionesPresupuestos => await sspClient.ObtenerAmpliacionesPresupuestosAsync(idProyecto, ct: ct),
            SspSeccionTipo.MetasSaneamiento => await sspClient.ObtenerMetasSaneamientoAsync(idProyecto, ct: ct),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de sección SSP inválido (debe estar entre 1 y 10).")
        };
    }

    public Task<SspSincronizacionSeccionResultDto> SincronizarSeccionAsync(
        SspSeccionTipo tipo,
        int? pageSize = null,
        CancellationToken ct = default)
    {
        return tipo switch
        {
            SspSeccionTipo.DatosGeneralesUbicacion =>
                EjecutarSyncTipadoAsync<SspProyectoDatosGeneralesDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.FinanciamientoMefPia =>
                EjecutarSyncTipadoAsync<SspProyectoFinanciamientoDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.ContratosObraSupervision =>
                EjecutarSyncTipadoAsync<SspProyectoContratoDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.AvancesPlazosSeguimiento =>
                EjecutarSyncTipadoAsync<SspProyectoAvanceSeguimientoDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.LiquidacionRecepcion =>
                EjecutarSyncTipadoAsync<SspProyectoLiquidacionDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.Adelantos =>
                EjecutarSyncTipadoAsync<SspProyectoAdelantoDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.CartasFianza =>
                EjecutarSyncTipadoAsync<SspProyectoCartaFianzaDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.Valorizaciones =>
                EjecutarSyncTipadoAsync<SspProyectoValorizacionDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.AmpliacionesPresupuestos =>
                EjecutarSyncTipadoAsync<SspProyectoAmpliacionPresupuestoDto>(tipo, x => x.IdProyecto, pageSize, ct),
            SspSeccionTipo.MetasSaneamiento =>
                EjecutarSyncTipadoAsync<SspProyectoMetaSaneamientoDto>(tipo, x => x.IdProyecto, pageSize, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de sección SSP inválido (debe estar entre 1 y 10).")
        };
    }

    public async Task<IReadOnlyList<T>> DescargarSeccionCompletaAsync<T>(
        SspSeccionTipo tipo,
        Func<T, int?> projectIdSelector,
        int? pageSize = null,
        CancellationToken ct = default)
    {
        var (items, _, _) = await PaginarSeccionAsync(tipo, projectIdSelector, pageSize, ct);
        return items;
    }

    private async Task<SspSincronizacionSeccionResultDto> EjecutarSyncTipadoAsync<T>(
        SspSeccionTipo tipo,
        Func<T, int?> projectIdSelector,
        int? pageSize,
        CancellationToken ct)
    {
        var (items, pages, distinctProjects) = await PaginarSeccionAsync(tipo, projectIdSelector, pageSize, ct);
        var esUnoAMuchos = EsSeccionUnoAMuchos(tipo);

        var observacion = tipo is SspSeccionTipo.AvancesPlazosSeguimiento or SspSeccionTipo.AmpliacionesPresupuestos
            ? "Sincronización completada. Lógica de proyectos paralizados excluida temporalmente (módulo SSP en modificación)."
            : esUnoAMuchos
                ? "Sincronización 1-N completada respetando paginación por proyectos distintos."
                : "Sincronización 1-1 completada correctamente.";

        return new SspSincronizacionSeccionResultDto(
            Tipo: tipo,
            PaginasConsultadas: pages,
            TotalFilasObtenidas: items.Count,
            TotalProyectosDistintos: distinctProjects,
            EsSeccionUnoAMuchos: esUnoAMuchos,
            EjecutadoEn: timeProvider.GetUtcNow(),
            Observacion: observacion);
    }

    private async Task<(List<T> Items, int PaginasConsultadas, int TotalProyectosDistintos)> PaginarSeccionAsync<T>(
        SspSeccionTipo tipo,
        Func<T, int?> projectIdSelector,
        int? pageSize,
        CancellationToken ct)
    {
        var opts = optionsAccessor.Value;
        var effectivePageSize = Math.Clamp(pageSize ?? opts.DefaultPageSize, 1, 500);
        var maxPages = Math.Max(1, opts.MaxPagesGuard);
        var esUnoAMuchos = EsSeccionUnoAMuchos(tipo);

        var acumulado = new List<T>();
        var proyectosVistos = new HashSet<int>();
        var pageNumber = 1;
        var pagesFetched = 0;

        while (pageNumber <= maxPages)
        {
            ct.ThrowIfCancellationRequested();

            var batch = await sspClient.ConsultarSeccionAsync<T>(
                tipo: tipo,
                idProyecto: null,
                pageNumber: pageNumber,
                pageSize: effectivePageSize,
                ct: ct);

            pagesFetched++;

            // Si la página viene vacía, ya no existen más registros
            if (batch.Count == 0)
            {
                break;
            }

            var proyectosEnPagina = new HashSet<int>();
            foreach (var row in batch)
            {
                var pid = projectIdSelector(row);
                if (pid.HasValue)
                {
                    proyectosEnPagina.Add(pid.Value);
                }
            }

            // Protección contra bucles si la API repitiera exactamente los mismos proyectos de páginas previas
            var nuevosProyectos = proyectosEnPagina.Count(id => !proyectosVistos.Contains(id));
            if (proyectosEnPagina.Count > 0 && nuevosProyectos == 0)
            {
                logger.LogWarning(
                    "SspSincronizacionService: página {Page} de tipo={Tipo} repitió proyectos ya descargados; deteniendo paginación.",
                    pageNumber, (int)tipo);
                break;
            }

            acumulado.AddRange(batch);
            foreach (var pid in proyectosEnPagina)
            {
                proyectosVistos.Add(pid);
            }

            // REGLA DE FIN DE PAGINACIÓN:
            // - En secciones 1-1: cuando batch.Count < effectivePageSize se llegó a la última página.
            // - En secciones 1-N (tipo 6, 7, 8): una página de 50 proyectos puede traer >50 filas (ej. 120 cartas fianza)
            //   o <50 filas si varios proyectos no tienen filas. Evaluamos proyectos distintos en la página < pageSize
            //   (y como respaldo batch.Count < pageSize cuando no hay idProyecto).
            var llegoAlFinal = esUnoAMuchos
                ? (proyectosEnPagina.Count > 0 ? proyectosEnPagina.Count < effectivePageSize : batch.Count < effectivePageSize)
                : batch.Count < effectivePageSize;

            if (llegoAlFinal)
            {
                break;
            }

            pageNumber++;
        }

        logger.LogInformation(
            "SspSincronizacionService: tipo={Tipo} completado en {Pages} páginas ({Rows} filas, {Projects} proyectos distintos).",
            (int)tipo, pagesFetched, acumulado.Count, proyectosVistos.Count);

        return (acumulado, pagesFetched, proyectosVistos.Count);
    }
}
