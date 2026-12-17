namespace PNSR.SGPI.Application.DTOs;

public sealed record PlanAccionDto(
    long Id,
    short Orden,
    string T,
    string R,
    DateOnly? F,
    short Av,
    string Est,
    IReadOnlyList<long> ArchivoIds);

public sealed record PlanAccionUpsertDto(
    long? Id,
    string T,
    string R,
    DateOnly? F,
    short Av,
    string Est,
    long? ArchivoEvidenciaId);

public sealed record RiesgoResumenDto(
    long Id,
    string Codigo,
    string Cui,
    string ProyectoCorto,
    string Uo,
    string P,
    string I,
    decimal Puntaje,
    string Nivel,
    bool Mitigable,
    string Estado,
    string? Val,
    string Evento,
    IReadOnlyList<string> Cats,
    int AccionesCount,
    int Version,
    string? Hito = null,
    string? Resp = null,
    DateOnly? Flim = null,
    int AccionesAtendidasCount = 0,
    string? UsuarioRegistro = null,
    string? ValUsuario = null,
    DateOnly? ValFecha = null);

public sealed record RiesgoHistorialDto(
    long Id,
    DateOnly FechaEvento,
    string P,
    string I,
    decimal Puntaje,
    string Nota,
    string Usuario);

public sealed record RiesgoDetalleDto(
    RiesgoResumenDto Resumen,
    long? HitoId,
    string Comp,
    string Origen,
    string Causa,
    string Consec,
    string? Estrategia,
    string? Resp,
    DateOnly? Flim,
    string? Obs,
    string? Rech,
    DateOnly FechaRegistro,
    IReadOnlyList<PlanAccionDto> Acc,
    IReadOnlyList<RiesgoHistorialDto> Historial);

public sealed record RiesgoUpsertRequest(
    string Cui,
    long? HitoId,
    string? Comp,
    IReadOnlyList<string> Cats,
    string? Origen,
    bool Mitigable,
    string Causa,
    string Evento,
    string Consec,
    string P,
    string I,
    string? Estado,
    string? Estrategia,
    string? Resp,
    DateOnly? Flim,
    IReadOnlyList<PlanAccionUpsertDto>? Acc,
    int? Version);

public sealed record RechazarRiesgoRequest(string Motivo);
public sealed record ObservarRiesgoRequest(string Observacion);

public sealed record CompromisoDto(
    long Id,
    string Codigo,
    string Cui,
    string ProyectoCorto,
    string Uo,
    string Prob,
    string Dec,
    string Resp,
    DateOnly F,
    string Est,
    DateOnly FechaRegistro,
    IReadOnlyList<long> ArchivoIds,
    int Version,
    string Tipo = "Compromiso",
    string? UsuarioRegistro = null);

public sealed record CompromisoUpsertRequest(
    string Cui,
    string Prob,
    string Dec,
    string Resp,
    DateOnly F,
    string Est,
    long? ArchivoEvidenciaId,
    int? Version,
    string? Tipo = "Compromiso");

public sealed record CompromisosBandejaResponse(
    int Pendientes,
    int EnCurso,
    int Vencidos,
    int Cumplidos,
    IReadOnlyList<CompromisoDto> Items,
    int CompromisoCount = 0,
    int ContingenciaCount = 0);

public sealed record PriorizadoItemDto(
    long PriorizacionId,
    string Cui,
    string Corto,
    string Uo,
    string Tipo,
    string Meta,
    DateOnly FechaMeta,
    string Sustento,
    DateOnly FechaInicioVigencia,
    int Version,
    string? UsuarioRegistro = null);

public sealed record PriorizacionHistorialDto(
    long Id,
    string Cui,
    DateOnly FechaEvento,
    string Accion,
    string? ValorAnterior,
    string? ValorNuevo,
    string Motivo,
    string Usuario);

public sealed record PriorizadosEstadoResponse(
    int TotalPriorizados,
    int CompromisoCount,
    int ContingenciaCount,
    int NoPriorizadosCount,
    IReadOnlyList<PriorizadoItemDto> Priorizados,
    IReadOnlyList<PriorizacionHistorialDto> Historial,
    IReadOnlyList<ProyectoResumenDto> NoPriorizados);

public sealed record PriorizadoUpsertRequest(
    string Modo,
    string Cui,
    string? Tipo,
    string? Meta,
    DateOnly? Fm,
    string? Sust,
    string? Mot,
    long? ArchivoSustentoId,
    int? Version);
