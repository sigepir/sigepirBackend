using PNSR.SGPI.Domain.Services;

namespace PNSR.SGPI.Application.DTOs;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyDictionary<string, int>? Facets = null);

public sealed record ProyectoFilterQuery(
    int Page = 1,
    int PageSize = 25,
    string? Q = null,
    string? Uo = null,
    string? TipoCartera = null,
    string? Dep = null,
    string? Prov = null,
    string? Dist = null,
    string? Etapa = null,
    string? Est = null,
    string? Niv = null,
    string? Culm = null,
    string? Pri = null,
    bool Mine = false,
    string Sort = "riesgo");

public sealed record ProyectoResumenDto(
    string Cui,
    string Corto,
    string Nombre,
    string Uo,
    string TipoCartera,
    string Etapa,
    string Mod,
    string Estado,
    string? Dep,
    string? Prov,
    string? Dist,
    decimal Pim,
    decimal Dev,
    decimal? Fis,
    decimal? Prog,
    string Culm,
    string Pri,
    string? RiesgoNivel,
    int AlertasCriticas,
    bool TieneDiscrepanciaAvance,
    int Version,
    double? Lat = null,
    double? Lng = null,
    string? Zona = null,
    int Benef = 0,
    int Conex = 0,
    decimal CostoInversion = 0m,
    decimal DeficitEstimado = 0m,
    decimal? Ritmo = null,
    decimal DevMes = 0m,
    DateOnly? FinObra = null,
    decimal Pia = 0m,
    decimal Certificado = 0m,
    decimal Comprometido = 0m,
    string? ContratoJson = null,
    string? Asig = null,
    IReadOnlyList<HitoDto>? Hitos = null,
    IReadOnlyList<CurvaSPuntoDto>? CurvaS = null,
    string? AsigV = null,
    string? Subunidad = null,
    string? EstadoObra = null,
    bool Paralizada = false,
    bool EsSaldoObra = false,
    decimal? ProyeccionFinAnio = null,
    string? FuentePresupuesto = null,
    DateOnly? FechaActualizacionPresupuesto = null,
    string? FuenteCurvaS = null,
    DateOnly? FechaActualizacionCurvaS = null);

public sealed record PresupuestoDto(
    short Anio,
    decimal Pia,
    decimal Pim,
    decimal Certificado,
    decimal Comprometido,
    decimal Devengado,
    decimal Girado,
    string? EstadoSsi,
    string? FuenteCodigo = null,
    DateOnly? FechaCorte = null);

public sealed record CurvaSPuntoDto(
    DateOnly Fecha,
    decimal Prog,
    decimal Fis,
    decimal Fin);

public sealed record HitoDto(
    long Id,
    string Codigo,
    string Tipo,
    string Descripcion,
    DateOnly FechaProgramada,
    DateOnly? FechaReal,
    string Estado,
    int Version,
    string EstadoValidacion = "VALIDADO",
    long? UsuarioRegistroId = null,
    DateTimeOffset? FechaRegistro = null,
    long? UsuarioValidacionId = null,
    DateTimeOffset? FechaValidacion = null);

public sealed record CrearHitoRequest(
    string Descripcion,
    string Tipo,
    DateOnly FechaProgramada);

public sealed record ValidarHitoRequest(
    bool Aprobar,
    string? Motivo = null);

public sealed record ContrasteFuenteDto(
    long Id,
    string MetricaCodigo,
    DateOnly FechaCorte,
    string FuentePrimaria,
    decimal ValorPrimario,
    string FuenteSecundaria,
    decimal ValorSecundario,
    decimal DiferenciaAbs,
    decimal UmbralAplicado,
    bool SuperaUmbral,
    string EstadoConciliacion,
    string? ComentarioConciliacion);

public sealed record ProyectoFicha360Dto(
    ProyectoResumenDto Resumen,
    PresupuestoDto? Presupuesto,
    ProjectProjectionResult Proyeccion,
    IaLecturaResult LecturaIa,
    decimal? Cpi,
    decimal? Spi,
    string? ContratoJson,
    int? Beneficiarios,
    int? Conexiones,
    decimal CostoInversion,
    decimal DeficitEstimado,
    DateOnly? FechaTerminoVigente,
    IReadOnlyList<CurvaSPuntoDto> CurvaS,
    IReadOnlyList<HitoDto> Hitos,
    IReadOnlyList<RiesgoResumenDto> Riesgos,
    IReadOnlyList<CompromisoDto> Compromisos,
    IReadOnlyList<ContrasteFuenteDto> Contrastes);

public sealed record LecturaIaProyectoDto(
    string Cui,
    string Texto,
    IReadOnlyList<string> Acciones,
    string Motor,
    string Modelo,
    bool UsaIaGenerativa,
    DateTimeOffset GeneradoEn);

public sealed record ReprogramarHitoRequest(
    DateOnly FechaNueva,
    string Motivo,
    string? DocumentoSustento);

public sealed record ConciliarContrasteRequest(
    string Decision,
    string Comentario);

public sealed record SeguimientoSemanalRequest(
    decimal? Fis,
    string Det,
    IReadOnlyList<long>? CompletedHitoIds,
    bool ReviewedRisks,
    long? ArchivoEvidenciaId);

public sealed record SeguimientoBandejaItemDto(
    string Cui,
    string Corto,
    string Uo,
    string Etapa,
    decimal? FisSsp,
    decimal? FisRegistrado,
    DateOnly? UltimaFecha,
    bool AlDia,
    string? Detalle,
    bool RevisoRiesgos,
    bool TieneDiscrepancia,
    string? Usuario = null,
    string? Evidencia = null,
    string? ValEstado = null,
    string? ValUsuario = null,
    DateOnly? ValFecha = null,
    string? ValObs = null);

public sealed record SeguimientoBandejaResponse(
    DateOnly FechaCorte,
    int TotalProyectos,
    int AlDiaCount,
    decimal CumplimientoPct,
    IReadOnlyList<SeguimientoBandejaItemDto> Items);

public sealed record DashboardResumenDto(
    DateOnly FechaCorte,
    int TotalProyectos,
    decimal PimTotal,
    decimal DevengadoTotal,
    decimal EjecucionPct,
    int PriorizadosCount,
    int RiesgosCriticosCount,
    int RiesgosAltosCount,
    int AlertasCriticasCount,
    int SeguimientoAlDiaCount,
    IReadOnlyList<DashboardUoResumenDto> PorUnidad,
    IReadOnlyList<DashboardMatrizCeldaDto> Matriz5x5);

public sealed record DashboardUoResumenDto(
    string UnidadCodigo,
    string Sigla,
    int ProyectosCount,
    decimal Pim,
    decimal Devengado,
    decimal EjecucionPct);

public sealed record DashboardMatrizCeldaDto(
    string Probabilidad,
    string Impacto,
    int Cantidad);

public sealed record BusquedaGlobalItemDto(
    string Tipo,
    string Id,
    string Cui,
    string Titulo,
    string Subtitulo);

public sealed record BusquedaGlobalResponse(
    string Query,
    IReadOnlyList<BusquedaGlobalItemDto> Resultados);

public sealed record ProyeccionMensualSemanaDto(
    DateOnly Fecha,
    decimal? Fis,
    string Hito);

public sealed record ProyeccionMensualDto(
    long Id,
    string Cui,
    string Ym,
    decimal? Fis,
    decimal Dev,
    DateOnly FechaRegistro,
    IReadOnlyList<ProyeccionMensualSemanaDto> Semanas);

public sealed record ProyeccionMensualRequest(
    string Ym,
    decimal? Fis,
    decimal Dev,
    IReadOnlyList<ProyeccionMensualSemanaDto> Semanas);

public sealed record CartaFianzaDto(
    long Id,
    string Tipo,
    string Origen,
    string Empresa,
    decimal Monto,
    DateOnly FechaVencimiento);

public sealed record ValorizacionDto(
    long Id,
    int Numero,
    string Periodo,
    decimal Monto,
    string Estado,
    DateOnly? FechaPago);
