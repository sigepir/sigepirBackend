namespace PNSR.SGPI.Application.DTOs;

public sealed record AlertaDto(
    long Id,
    string Codigo,
    string Titulo,
    string Severidad,
    string Cui,
    string ProyectoCorto,
    string Uo,
    string Texto,
    string Situacion,
    DateOnly? FechaReferencia,
    long? RiesgoId,
    long? PlanAccionId,
    long? HitoId,
    long? ContrasteFuenteId);

public sealed record AlertasResumenResponse(
    int Total,
    int Criticas,
    int Altas,
    int Medias,
    IReadOnlyList<AlertaDto> Items);

public sealed record AyudaMemoriaDto(
    string CodigoVerificacion,
    string Tipo,
    DateOnly FechaCorte,
    string Cui,
    string NombreOficial,
    string Uo,
    string Etapa,
    string Estado,
    string ResumenEjecutivo,
    IReadOnlyList<string> AccionesRecomendadas,
    IReadOnlyList<RiesgoResumenDto> RiesgosPrincipales,
    IReadOnlyList<HitoDto> HitosPendientes,
    IReadOnlyList<CompromisoDto> CompromisosVigentes);

public sealed record GeneratedFileResult(
    byte[] Content,
    string ContentType,
    string FileName,
    string CodigoVerificacion,
    string HashSha256);

public sealed record VerificacionDocumentoDto(
    string CodigoVerificacion,
    string TipoExportacion,
    string Formato,
    string HashSha256,
    DateOnly FechaCorte,
    DateTimeOffset GeneradoEn,
    string Usuario,
    string? Etiqueta);

public sealed record ExportacionBitacoraDto(
    long Id,
    string CodigoVerificacion,
    string Tipo,
    string Formato,
    string Etiqueta,
    int? FilasExportadas,
    DateOnly FechaCorte,
    string Usuario,
    DateTimeOffset FechaCreacion);

public sealed record ArchivoMetadataDto(
    long Id,
    string DriveFileId,
    string NombreOriginal,
    string MimeType,
    long TamanoBytes,
    string HashSha256,
    string EstadoEscaneo,
    string EstadoVerificacion);

public sealed record LoteCargaDto(
    long Id,
    string FuenteCodigo,
    string TipoEjecucion,
    DateOnly FechaCorte,
    DateTimeOffset FechaInicio,
    DateTimeOffset? FechaFin,
    string Estado,
    int RegistrosLeidos,
    int RegistrosAplicados,
    int RegistrosError,
    string? Detalle);

public sealed record EventoAuditoriaDto(
    long Id,
    Guid CorrelacionId,
    long? UsuarioId,
    string? UsuarioCorreo,
    string? IpOrigen,
    string EsquemaEntidad,
    string NombreEntidad,
    string EntidadId,
    string Accion,
    string? ValoresAntesJson,
    string? ValoresDespuesJson,
    DateTimeOffset FechaCreacion);

public sealed record UsuarioAdminDto(
    long Id,
    string Correo,
    string NombreCompleto,
    string Cargo,
    string UnidadCodigo,
    string? Subunidad,
    bool EsValidador,
    bool Activo,
    IReadOnlyList<string> Roles,
    bool EsCoordinador = false);

public sealed record UsuarioAdminUpsertRequest(
    long? Id,
    string Correo,
    string NombreCompleto,
    string Cargo,
    string UnidadCodigo,
    string? Subunidad,
    bool EsValidador,
    string? ClaveInicial,
    IReadOnlyList<string> Roles,
    IReadOnlyList<AlcanceUnidadUpsertItem>? AlcanceUnidades,
    bool Activo = true,
    bool EsCoordinador = false);

public sealed record UsuarioEstadoRequest(bool Activo);

public sealed record AlcanceUnidadUpsertItem(
    string UnidadCodigo,
    string Alcance,
    bool PuedeValidar);

public sealed record PermisoAdminDto(
    long Id,
    string Codigo,
    string Modulo,
    string Descripcion);

public sealed record RolAdminDto(
    long Id,
    string Codigo,
    string CodigoFront,
    string Nombre,
    string AlcanceDefecto,
    string PoliticaContrasenaCodigo,
    IReadOnlyList<string> Permisos);

public sealed record RolAdminUpsertRequest(
    long? Id,
    string Codigo,
    string CodigoFront,
    string Nombre,
    string? Descripcion,
    string AlcanceDefecto,
    string? PoliticaContrasenaCodigo,
    IReadOnlyList<string> Permisos);
