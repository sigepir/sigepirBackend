namespace PNSR.SGPI.Application.DTOs;

public sealed record EquipoUsuarioDto(
    long Id,
    string Nombre,
    string Cargo,
    string Area,
    string Sub,
    string Rol,
    bool Valida,
    bool Coord,
    bool Activo);

public sealed record AsignacionProyectoRequest(
    long? UsuarioIdResponsable,
    long? UsuarioIdValidador,
    string? Motivo);

public sealed record AsignacionLoteItemRequest(
    string Cui,
    long? UsuarioIdResponsable,
    long? UsuarioIdValidador);

public sealed record AsignacionLoteRequest(
    IReadOnlyList<AsignacionLoteItemRequest> Items);

public sealed record CambiarPerfilEquipoRequest(
    bool EsValidador,
    string Motivo);

public sealed record ValidarSeguimientoRequest(
    string Estado,
    string? Observacion);

public sealed record DestrabeFichaDto(
    long Id,
    string Cui,
    string Es,
    string? Sub,
    string? Mot,
    string? Hito,
    string? FPar,
    string? FEst,
    string? EstSit,
    string? Acc,
    string? AccR,
    string? Resp,
    decimal? Pres2027,
    decimal? Apm2027,
    string? ProcesoSeleccionJson,
    string? MotivoInclusionRetiro,
    DateOnly FUpd);

public sealed record DestrabeUpsertRequest(
    string Es,
    string? Sub,
    string? Mot,
    string? Hito,
    string? FPar,
    string? FEst,
    string? EstSit,
    string? Acc,
    string? AccR,
    string? Resp,
    decimal? Pres2027,
    decimal? Apm2027,
    string? ProcesoSeleccionJson,
    string? MotivoInclusionRetiro);

public sealed record DestrabeCargaItemRequest(
    string Cui,
    string Es,
    string? Sub,
    string? Mot,
    string? FPar,
    string? FEst,
    string? Acc,
    string? Resp,
    string? Det);

public sealed record DestrabeCargaLoteRequest(
    string ArchivoNombre,
    string HojaNombre,
    IReadOnlyList<DestrabeCargaItemRequest> Items);

public sealed record DestrabeCargaLogDto(
    long Id,
    DateTimeOffset Fecha,
    string Archivo,
    string Hoja,
    string Usuario,
    int TotalFilas,
    int Aplicadas,
    int Omitidas);

public sealed record DestrabeEstadoResponse(
    IReadOnlyList<DestrabeFichaDto> Fichas,
    IReadOnlyList<DestrabeCargaLogDto> Cargas);
