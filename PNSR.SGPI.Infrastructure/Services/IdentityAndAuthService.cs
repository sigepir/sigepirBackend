using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// Adaptador local JWT + PBKDF2-SHA256 detrás del puerto IIdentityProvider (P1)
/// y servicio de autenticación/perfil/menús dinámicos (/auth/* y /menus/mios).
/// </summary>
public sealed class IdentityAndAuthService(
    ApplicationDbContext db,
    JwtSettings jwtSettings,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    TimeProvider timeProvider) : IIdentityProvider, IAuthService
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var correo = request.Correo.Trim().ToLowerInvariant();
        var now = timeProvider.GetUtcNow();

        var user = await db.Usuarios
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol!).ThenInclude(r => r.PoliticaContrasena)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol!).ThenInclude(r => r.RolPermisos).ThenInclude(rp => rp.Permiso)
            .Include(u => u.UsuarioUnidades).ThenInclude(uu => uu.UnidadOrganica)
            .FirstOrDefaultAsync(u => u.Correo.ToLower() == correo && u.Activo, ct);

        if (user is null)
        {
            await LogSessionAuditAsync(null, correo, "LOGIN_FAIL", "Usuario no encontrado o inactivo.", ct);
            throw new UnauthorizedAccessException("Credenciales inválidas.");
        }

        // Verificar bloqueo por intentos fallidos según [Sec].[PoliticasContrasena] del rol
        var politica = user.UsuarioRoles
            .Where(ur => ur.Activo && ur.Rol is not null)
            .Select(ur => ur.Rol!.PoliticaContrasena)
            .FirstOrDefault(p => p is not null);

        if (politica is not null)
        {
            var ventanaInicio = now.AddMinutes(-politica.BloqueoMinutos);
            var fallosRecientes = await db.SesionAuditorias
                .CountAsync(s => s.UsuarioId == user.UsuarioId
                    && s.EventoSesion == "LOGIN_FAIL"
                    && s.FechaCreacion >= ventanaInicio, ct);

            if (fallosRecientes >= politica.MaxIntentosFallidos)
            {
                await LogSessionAuditAsync(user.UsuarioId, correo, "LOGIN_FAIL", "Cuenta bloqueada temporalmente por política de contraseña.", ct);
                throw new UnauthorizedAccessException($"Cuenta bloqueada temporalmente ({politica.BloqueoMinutos} min) por exceder los intentos permitidos.");
            }
        }

        var validPassword = !string.IsNullOrEmpty(user.HashContrasena)
            && VerifyPassword(request.Clave, user.HashContrasena);

        if (!validPassword)
        {
            await LogSessionAuditAsync(user.UsuarioId, correo, "LOGIN_FAIL", "Contraseña incorrecta.", ct);
            throw new UnauthorizedAccessException("Credenciales inválidas.");
        }

        user.FechaUltimoAcceso = now;
        var response = await IssueTokensAsync(user, "LOGIN_OK", ct);
        return response;
    }

    public async Task<LoginResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct = default)
        => await RefreshAsync(request.RefreshToken, ct);

    public async Task<LoginResponse> RefreshAsync(string refreshToken, CancellationToken ct = default)
    {
        var hash = VerificationCodeGenerator.ComputeSha256Hex(refreshToken);
        var now = timeProvider.GetUtcNow();

        var sesion = await db.Sesiones
            .FirstOrDefaultAsync(s => s.TokenHash == hash && s.FechaRevocacion == null && s.FechaExpiracion > now, ct);

        if (sesion is null)
            throw new UnauthorizedAccessException("Refresh token inválido o expirado.");

        sesion.FechaRevocacion = now;
        sesion.MotivoRevocacion = "ROTATED";

        var user = await db.Usuarios
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol!).ThenInclude(r => r.RolPermisos).ThenInclude(rp => rp.Permiso)
            .Include(u => u.UsuarioUnidades).ThenInclude(uu => uu.UnidadOrganica)
            .FirstOrDefaultAsync(u => u.UsuarioId == sesion.UsuarioId && u.Activo, ct)
            ?? throw new UnauthorizedAccessException("Usuario no disponible.");

        return await IssueTokensAsync(user, "TOKEN_REFRESH", ct);
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        if (currentUser.UsuarioId is null) return;
        await RevokeAsync(currentUser.UsuarioId.Value, "LOGOUT", ct);
    }

    public async Task RevokeAsync(long usuarioId, string? motivo = null, CancellationToken ct = default)
    {
        var now = timeProvider.GetUtcNow();
        var activeSessions = await db.Sesiones
            .Where(s => s.UsuarioId == usuarioId && s.FechaRevocacion == null)
            .ToListAsync(ct);

        foreach (var s in activeSessions)
        {
            s.FechaRevocacion = now;
            s.MotivoRevocacion = motivo ?? "REVOKED";
        }

        db.SesionAuditorias.Add(new SesionAuditoria
        {
            UsuarioId = usuarioId,
            CorreoIntento = currentUser.Correo ?? string.Empty,
            EventoSesion = motivo == "LOGOUT" ? "LOGOUT" : "SESSION_REVOKED",
            IpOrigen = currentUser.IpOrigen,
            AgenteNavegador = currentUser.AgenteNavegador,
            Detalle = motivo ?? "Sesión revocada",
            FechaCreacion = now
        });

        await db.SaveChangesAsync(ct);
    }

    public async Task<MeResponse> GetMeAsync(CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException("No autenticado.");
          var user = await db.Usuarios
            .AsNoTracking()
            .AsSplitQuery()
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol!).ThenInclude(r => r.RolPermisos).ThenInclude(rp => rp.Permiso)
            .Include(u => u.UsuarioUnidades).ThenInclude(uu => uu.UnidadOrganica)
            .FirstOrDefaultAsync(u => u.UsuarioId == userId && u.Activo, ct)
            ?? throw new NotFoundException("Usuario", userId);

        return await BuildMeResponseAsync(user, ct);
    }

    public async Task<IReadOnlyList<MenuItemDto>> GetMyMenusAsync(CancellationToken ct = default)
    {
        var me = await GetMeAsync(ct);
        return me.Menu;
    }

    public async Task UpdatePreferenciaNavAsync(PreferenciaNavRequest request, CancellationToken ct = default)
    {
        var pref = (request.PreferenciaNav ?? string.Empty).Trim().ToLowerInvariant();
        if (pref is not ("fijo" or "iconos" or "oculto"))
            throw new DomainRuleException("PREFERENCIA_INVALIDA", "La preferencia de navegación debe ser fijo, iconos u oculto.");

        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException("No autenticado.");
        var user = await db.Usuarios.FirstOrDefaultAsync(u => u.UsuarioId == userId, ct)
            ?? throw new NotFoundException("Usuario", userId);

        user.PreferenciaNav = pref;
        await db.SaveChangesAsync(ct);
    }

    public string HashPassword(string plainPassword)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(plainPassword, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string plainPassword, string storedHash)
    {
        var parts = storedHash.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" || !int.TryParse(parts[1], out var iterations))
            return false;

        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(plainPassword, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private async Task<LoginResponse> IssueTokensAsync(Usuario user, string auditEvent, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();
        var me = await BuildMeResponseAsync(user, ct);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.UsuarioId.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Correo),
            new(ClaimTypes.NameIdentifier, user.UsuarioId.ToString()),
            new(ClaimTypes.Name, user.NombreCompleto)
        };

        foreach (var role in me.Roles) claims.Add(new Claim(ClaimTypes.Role, role));
        foreach (var perm in me.Permisos) claims.Add(new Claim("perm", perm));

        var hasGlobal = me.AlcanceUnidades.Any(a => a.Alcance.Equals("TODO", StringComparison.OrdinalIgnoreCase));
        claims.Add(new Claim("scope_global", hasGlobal ? "S" : "N"));
        foreach (var au in me.AlcanceUnidades)
        {
            claims.Add(new Claim("uo_id", au.UnidadOrganicaId.ToString()));
            if (au.PuedeValidar) claims.Add(new Claim("uo_val", au.UnidadOrganicaId.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = now.AddMinutes(jwtSettings.ExpirationInMinutes);

        var token = new JwtSecurityToken(
            issuer: jwtSettings.Issuer,
            audience: jwtSettings.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: creds);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

        db.Sesiones.Add(new Sesion
        {
            UsuarioId = user.UsuarioId,
            TokenHash = VerificationCodeGenerator.ComputeSha256Hex(refreshToken),
            IpOrigen = currentUser.IpOrigen,
            AgenteNavegador = currentUser.AgenteNavegador,
            FechaEmision = now,
            FechaExpiracion = now.AddDays(7),
            FechaCreacion = now
        });

        db.SesionAuditorias.Add(new SesionAuditoria
        {
            UsuarioId = user.UsuarioId,
            CorreoIntento = user.Correo,
            EventoSesion = auditEvent,
            IpOrigen = currentUser.IpOrigen,
            AgenteNavegador = currentUser.AgenteNavegador,
            Detalle = "Autenticación exitosa",
            FechaCreacion = now
        });

        await db.SaveChangesAsync(ct);

        return new LoginResponse(accessToken, refreshToken, expiresAt, me);
    }

    private async Task<MeResponse> BuildMeResponseAsync(Usuario user, CancellationToken ct)
    {
        var activeRoles = user.UsuarioRoles
            .Where(ur => ur.Activo && ur.Rol is not null && ur.Rol.Activo)
            .Select(ur => ur.Rol!)
            .ToList();

        var roleCodes = activeRoles.Select(r => r.Codigo).Distinct().ToList();
        var permSet = activeRoles
            .SelectMany(r => r.RolPermisos)
            .Where(rp => rp.Activo && rp.Permiso is not null && rp.Permiso.Activo)
            .Select(rp => rp.Permiso!.Codigo)
            .Distinct()
            .OrderBy(p => p)
            .ToList();

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var activeUnidades = user.UsuarioUnidades
            .Where(uu => uu.Activo && uu.UnidadOrganica is not null && (uu.FechaFinVigencia is null || uu.FechaFinVigencia >= today))
            .ToList();

        if (activeUnidades.Count > 0 && activeUnidades.All(uu => uu.EsSoloLectura))
        {
            permSet = permSet
                .Where(p => p.EndsWith(".ver", StringComparison.OrdinalIgnoreCase)
                    || p.Equals(PermissionCodes.ReportesVerificar, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var permHash = permSet.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var menus = await db.Menus
            .AsNoTracking()
            .Include(m => m.Permiso)
            .Where(m => m.Activo && m.VisibleDefecto)
            .OrderBy(m => m.OrdenVisual)
            .ToListAsync(ct);

        var allowedMenus = menus
            .Where(m => m.Permiso is null || permHash.Contains(m.Permiso.Codigo))
            .Select(m => new MenuItemDto(
                m.Codigo, m.Seccion, m.Etiqueta, m.Ruta, m.Icono, m.ClaseIcono, m.TipoBadge, m.OrdenVisual))
            .ToList();

        var alcanceUnidades = activeUnidades
            .Select(uu => new AlcanceUnidadDto(
                uu.UnidadOrganicaId,
                uu.UnidadOrganica!.Codigo,
                uu.Alcance,
                !uu.EsSoloLectura && uu.PuedeValidar))
            .ToList();

        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var rolFront = activeRoles.FirstOrDefault()?.CodigoFront ?? "reg";

        var perfil = new UsuarioPerfilDto(
            user.UsuarioId,
            user.Correo,
            user.NombreCompleto,
            user.Cargo,
            user.UnidadOrganica?.Sigla ?? string.Empty,
            user.Subunidad,
            rolFront,
            user.EsValidador,
            user.PreferenciaNav,
            user.EsCoordinador);

        return new MeResponse(perfil, roleCodes, permSet, alcanceUnidades, allowedMenus, fechaCorte);
    }

    private async Task LogSessionAuditAsync(long? userId, string correo, string evento, string detalle, CancellationToken ct)
    {
        db.SesionAuditorias.Add(new SesionAuditoria
        {
            UsuarioId = userId,
            CorreoIntento = correo,
            EventoSesion = evento,
            IpOrigen = currentUser.IpOrigen,
            AgenteNavegador = currentUser.AgenteNavegador,
            Detalle = detalle,
            FechaCreacion = timeProvider.GetUtcNow()
        });
        await db.SaveChangesAsync(ct);
    }
}
