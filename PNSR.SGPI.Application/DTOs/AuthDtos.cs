namespace PNSR.SGPI.Application.DTOs;

public sealed record LoginRequest(string Correo, string Clave);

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

public sealed record MeResponse(
    UsuarioPerfilDto Usuario,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permisos,
    IReadOnlyList<AlcanceUnidadDto> AlcanceUnidades,
    IReadOnlyList<MenuItemDto> Menu,
    DateOnly FechaCorte);
