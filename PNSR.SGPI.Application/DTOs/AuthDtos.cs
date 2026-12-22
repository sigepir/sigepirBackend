namespace PNSR.SGPI.Application.DTOs;

public sealed record LoginRequest(
    string Correo,
    string Clave,
    string? CaptchaId = null,
    string? CaptchaCodigo = null);

public sealed record CaptchaResponse(
    string CaptchaId,
    string ImageDataUrl,
    int ExpiresInSeconds);

public sealed record SolicitarRecuperacionClaveRequest(
    string Correo,
    string CaptchaId,
    string CaptchaCodigo);

public sealed record RecuperacionClaveResponse(
    bool Enviado,
    string Mensaje);

public sealed record RestablecerClaveRequest(
    string Correo,
    string Codigo,
    string NuevaClave);

public sealed record LoginResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    MeResponse Perfil);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record PreferenciaNavRequest(string PreferenciaNav);

public sealed record UsuarioPerfilDto(
    long Id,
    string Correo,
    string Nombre,
    string Cargo,
    string Area,
    string? Sub,
    string Rol,
    bool Valida,
    string PreferenciaNav,
    bool Coord = false);

public sealed record AlcanceUnidadDto(
    long UnidadOrganicaId,
    string UnidadCodigo,
    string Alcance,
    bool PuedeValidar);

public sealed record MenuItemDto(
    string Codigo,
    string Seccion,
    string Etiqueta,
    string Ruta,
    string Icono,
    string? ClaseIcono,
    string? TipoBadge,
    int Orden);

public sealed record FuenteEstadoDto(
    string Codigo,
    string Nombre,
    string QueAporta,
    DateTimeOffset? UltimaFecha,
    int? DiasAntiguedad,
    int UmbralAmbar,
    int UmbralRojo,
    string Estado);

public sealed record MeResponse(
    UsuarioPerfilDto Usuario,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permisos,
    IReadOnlyList<AlcanceUnidadDto> AlcanceUnidades,
    IReadOnlyList<MenuItemDto> Menu,
    DateOnly FechaCorte,
    DateTimeOffset? SspUltimaActualizacion = null,
    DateTimeOffset? SspProximaActualizacion = null,
    IReadOnlyList<FuenteEstadoDto>? FuentesEstado = null);
