namespace PNSR.SGPI.Application.DTOs;

public sealed record CatalogoItemDto(
    long Id,
    string Codigo,
    string Descripcion,
    int OrdenVisual);

public sealed record UnidadOrganicaDto(
    long Id,
    string Codigo,
    string Nombre,
    string Sigla,
    string TipoUnidadCodigo,
    long? UnidadPadreId,
    bool EsUnidadConsulta);

public sealed record EscalaValorDto(
    long Id,
    string Codigo,
    string Etiqueta,
    decimal ValorNumerico,
    decimal ValorOeceBase,
    int OrdenVisual);

public sealed record UmbralRiesgoDto(
    long Id,
    string Codigo,
    decimal CorteBajaMax,
    decimal CorteAltaMin,
    DateOnly FechaInicioVigencia);

public sealed record EscalasRiesgoDto(
    IReadOnlyList<EscalaValorDto> Probabilidad,
    IReadOnlyList<EscalaValorDto> Impacto,
    UmbralRiesgoDto UmbralVigente);

public sealed record TipoAlertaDto(
    long Id,
    string Codigo,
    string Titulo,
    string Descripcion,
    string Severidad,
    bool Habilitada,
    bool ImplementadaFront);

public sealed record UbigeoDto(
    long Id,
    string CodigoUbigeo,
    string Departamento,
    string Provincia,
    string Distrito,
    string ZonaGeografica);

public sealed record CatalogosLoteDto(
    IReadOnlyDictionary<string, IReadOnlyList<CatalogoItemDto>> Maestras,
    IReadOnlyList<UnidadOrganicaDto> UnidadesOrganicas,
    EscalasRiesgoDto EscalasRiesgo,
    IReadOnlyList<TipoAlertaDto> TiposAlerta);

public sealed record ParametroDto(
    long Id,
    string Clave,
    string Valor,
    string TipoValor,
    string Ambito,
    string Descripcion,
    int Version);

public sealed record AnticipacionAlertaDto(
    long Id,
    long? UnidadOrganicaId,
    string? UnidadCodigo,
    long? ProyectoGestionId,
    string? Cui,
    short DiasHito,
    short DiasAccion);

public sealed record ParametrosConfigDto(
    IReadOnlyList<ParametroDto> ParametrosGlobales,
    EscalasRiesgoDto EscalasRiesgo,
    IReadOnlyList<AnticipacionAlertaDto> Anticipaciones,
    IReadOnlyList<CatalogoItemDto> CategoriasRiesgo);

public sealed record UpdateParametrosRequest(
    IReadOnlyDictionary<string, string>? Parametros,
    IReadOnlyDictionary<string, decimal>? EscalasProbabilidad,
    IReadOnlyDictionary<string, decimal>? EscalasImpacto,
    decimal? CorteBajaMax,
    decimal? CorteAltaMin,
    IReadOnlyList<AnticipacionUpsertItem>? Anticipaciones,
    IReadOnlyList<string>? NuevasCategoriasRiesgo,
    string? Motivo);

public sealed record AnticipacionUpsertItem(
    string? UnidadCodigo,
    string? Cui,
    short DiasHito,
    short DiasAccion);

public sealed record CorteCerradoDto(
    long Id,
    string TipoCorte,
    string PeriodoClave,
    DateTimeOffset FechaApertura,
    DateTimeOffset FechaCierre,
    bool CerradoAutomatico);

public sealed record CerrarCorteRequest(
    string TipoCorte,
    string PeriodoClave,
    DateTimeOffset? FechaApertura = null,
    DateTimeOffset? FechaCierre = null,
    bool CerradoAutomatico = false);

public sealed record CalendarioCortesDto(
    byte SemA,
    string SemAH,
    byte SemV,
    string SemVH,
    byte MenN,
    string MenH,
    IReadOnlyList<string> Feriados,
    IReadOnlyList<CorteCerradoDto>? CortesCerrados = null);

public sealed record UpdateCalendarioCortesRequest(
    byte SemA,
    string SemAH,
    byte SemV,
    string SemVH,
    byte MenN,
    string MenH,
    IReadOnlyList<string>? Feriados);
