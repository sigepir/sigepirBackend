using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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
    TimeProvider timeProvider,
    IMemoryCache memoryCache,
    IEmailSender emailSender,
    IMvcsEmailTemplateBuilder emailTemplateBuilder,
    IOptions<EmailOptions> emailOptions,
    IOptions<SspOptions> sspOptions,
    ILogger<IdentityAndAuthService> logger) : IIdentityProvider, IAuthService
{
    private const string CaptchaAlphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const int CaptchaTtlSeconds = 180;
    private const int ResetCodeTtlMinutes = 15;
    private const int ResetCodeMaxAttempts = 5;

    private sealed class PasswordResetState
    {
        public required long UsuarioId { get; init; }
        public required string CodeHash { get; init; }
        public int FailedAttempts { get; set; }
    }

    public CaptchaResponse GenerarCaptcha()
    {
        var chars = new char[5];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = CaptchaAlphabet[RandomNumberGenerator.GetInt32(CaptchaAlphabet.Length)];
        }
        var code = new string(chars);
        var captchaId = Guid.NewGuid().ToString("N");

        memoryCache.Set(GetCaptchaCacheKey(captchaId), code, TimeSpan.FromSeconds(CaptchaTtlSeconds));

        var svg = BuildCaptchaSvg(code);
        var dataUrl = $"data:image/svg+xml;base64,{Convert.ToBase64String(Encoding.UTF8.GetBytes(svg))}";
        return new CaptchaResponse(captchaId, dataUrl, CaptchaTtlSeconds);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        ValidateCaptchaOrThrow(request.CaptchaId, request.CaptchaCodigo);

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

    public async Task<RecuperacionClaveResponse> SolicitarRecuperacionClaveAsync(
        SolicitarRecuperacionClaveRequest request,
        CancellationToken ct = default)
    {
        ValidateCaptchaOrThrow(request.CaptchaId, request.CaptchaCodigo);

        var correo = (request.Correo ?? string.Empty).Trim().ToLowerInvariant();
        const string genericMsg = "Si el correo institucional se encuentra registrado y activo, hemos enviado un código de verificación de 6 dígitos (vigente por 15 minutos).";

        var user = await db.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Correo.ToLower() == correo && u.Activo, ct);

        if (user is null)
        {
            await LogSessionAuditAsync(null, correo, "PASSWORD_RESET_UNKNOWN", "Solicitud de recuperación para correo no registrado o inactivo.", ct);
            return new RecuperacionClaveResponse(true, genericMsg);
        }

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var state = new PasswordResetState
        {
            UsuarioId = user.UsuarioId,
            CodeHash = VerificationCodeGenerator.ComputeSha256Hex(code),
            FailedAttempts = 0
        };
        memoryCache.Set(GetResetCacheKey(correo), state, TimeSpan.FromMinutes(ResetCodeTtlMinutes));

        var opts = emailOptions.Value;
        var model = new MvcsRecuperacionClaveEmailModel(
            NombreDestinatario: user.NombreCompleto,
            CargoDestinatario: user.Cargo,
            CodigoVerificacion: code,
            MinutosVigencia: ResetCodeTtlMinutes,
            FrontendBaseUrl: opts.FrontendBaseUrl,
            LogoUrl: opts.LogoUrl);

        var (subject, html, plain) = emailTemplateBuilder.BuildRecuperacionClave(model);
        var sendResult = await emailSender.SendAsync(
            new EmailMessage(user.Correo, user.NombreCompleto, subject, html, plain),
            ct);

        if (!sendResult.Success)
        {
            logger.LogError("No se pudo enviar correo de recuperación de clave a {Correo}: {Error}", user.Correo, sendResult.ErrorMessage);
            throw new DomainRuleException("CORREO_NO_ENVIADO", "No se pudo enviar el correo de recuperación en este momento. Intente nuevamente o contacte a soporte TI.");
        }

        await LogSessionAuditAsync(user.UsuarioId, correo, "PASSWORD_RESET_REQUESTED", $"Código de recuperación enviado vía {sendResult.Mode}.", ct);
        return new RecuperacionClaveResponse(true, genericMsg);
    }

    public async Task<RecuperacionClaveResponse> RestablecerClaveAsync(
        RestablecerClaveRequest request,
        CancellationToken ct = default)
    {
        var correo = (request.Correo ?? string.Empty).Trim().ToLowerInvariant();
        var codigo = (request.Codigo ?? string.Empty).Trim();
        var nuevaClave = request.NuevaClave ?? string.Empty;

        ValidateStrongPasswordOrThrow(nuevaClave);

        var cacheKey = GetResetCacheKey(correo);
        if (!memoryCache.TryGetValue<PasswordResetState>(cacheKey, out var state) || state is null)
        {
            throw new DomainRuleException("CODIGO_EXPIRADO", "El código de verificación es inválido o ha expirado. Solicita uno nuevo.");
        }

        var expectedHash = state.CodeHash;
        var actualHash = VerificationCodeGenerator.ComputeSha256Hex(codigo);
        if (!string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
        {
            state.FailedAttempts++;
            if (state.FailedAttempts >= ResetCodeMaxAttempts)
            {
                memoryCache.Remove(cacheKey);
                throw new DomainRuleException("CODIGO_BLOQUEADO", "Excediste el número máximo de intentos. Solicita un nuevo código de recuperación.");
            }
            throw new DomainRuleException("CODIGO_INVALIDO", "El código de verificación ingresado no es correcto.");
        }

        var user = await db.Usuarios.FirstOrDefaultAsync(u => u.UsuarioId == state.UsuarioId && u.Activo, ct)
            ?? throw new DomainRuleException("USUARIO_NO_DISPONIBLE", "La cuenta no se encuentra activa.");

        var now = timeProvider.GetUtcNow();
        user.HashContrasena = HashPassword(nuevaClave);

        var activeSessions = await db.Sesiones
            .Where(s => s.UsuarioId == user.UsuarioId && s.FechaRevocacion == null)
            .ToListAsync(ct);
        foreach (var s in activeSessions)
        {
            s.FechaRevocacion = now;
            s.MotivoRevocacion = "PASSWORD_RESET";
        }

        db.SesionAuditorias.Add(new SesionAuditoria
        {
            UsuarioId = user.UsuarioId,
            CorreoIntento = correo,
            EventoSesion = "PASSWORD_RESET_OK",
            IpOrigen = currentUser.IpOrigen,
            AgenteNavegador = currentUser.AgenteNavegador,
            Detalle = "Contraseña restablecida mediante código enviado al correo institucional.",
            FechaCreacion = now
        });

        await db.SaveChangesAsync(ct);
        memoryCache.Remove(cacheKey);

        return new RecuperacionClaveResponse(true, "Contraseña actualizada correctamente. Ya puedes iniciar sesión con tu nueva clave.");
    }

    private void ValidateCaptchaOrThrow(string? captchaId, string? captchaCodigo)
    {
        if (string.IsNullOrWhiteSpace(captchaId) || string.IsNullOrWhiteSpace(captchaCodigo))
        {
            throw new DomainRuleException("CAPTCHA_REQUERIDO", "Debes ingresar el código de verificación (CAPTCHA).");
        }

        var cacheKey = GetCaptchaCacheKey(captchaId.Trim());
        var expected = memoryCache.Get<string>(cacheKey);
        // Uso único: se elimina al validar para evitar ataques de repetición
        memoryCache.Remove(cacheKey);

        if (string.IsNullOrWhiteSpace(expected)
            || !string.Equals(expected, captchaCodigo.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainRuleException("CAPTCHA_INVALIDO", "El código de verificación (CAPTCHA) es incorrecto o ha expirado. Intenta con uno nuevo.");
        }
    }

    private static void ValidateStrongPasswordOrThrow(string password)
    {
        var valid = password.Length >= 10
            && Regex.IsMatch(password, "[A-Z]")
            && Regex.IsMatch(password, "[a-z]")
            && Regex.IsMatch(password, "[0-9]")
            && Regex.IsMatch(password, "[^A-Za-z0-9]");

        if (!valid)
        {
            throw new DomainRuleException(
                "CLAVE_DEBIL",
                "La nueva contraseña debe tener al menos 10 caracteres, incluyendo mayúscula, minúscula, número y símbolo.");
        }
    }

    private static string GetCaptchaCacheKey(string captchaId) => $"sigepir:captcha:{captchaId}";
    private static string GetResetCacheKey(string correo) => $"sigepir:pwdreset:{correo}";

    private static string BuildCaptchaSvg(string code)
    {
        var palette = new[] { "#084F91", "#0B6AC2", "#2B3341", "#B80C1A" };
        var sb = new StringBuilder();
        sb.Append("""<svg xmlns="http://www.w3.org/2000/svg" width="180" height="54" viewBox="0 0 180 54">""");
        sb.Append("""<rect width="180" height="54" fill="#FFFFFF"/>""");

        // Líneas de ruido sutiles
        for (var i = 0; i < 5; i++)
        {
            var x1 = RandomNumberGenerator.GetInt32(0, 45);
            var y1 = RandomNumberGenerator.GetInt32(6, 48);
            var x2 = RandomNumberGenerator.GetInt32(135, 180);
            var y2 = RandomNumberGenerator.GetInt32(6, 48);
            var color = palette[RandomNumberGenerator.GetInt32(palette.Length)];
            sb.Append($"""<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{color}" stroke-opacity="0.22" stroke-width="1.4"/>""");
        }

        // Puntos de ruido
        for (var i = 0; i < 18; i++)
        {
            var cx = RandomNumberGenerator.GetInt32(8, 172);
            var cy = RandomNumberGenerator.GetInt32(6, 48);
            sb.Append($"""<circle cx="{cx}" cy="{cy}" r="1.2" fill="#64748B" fill-opacity="0.35"/>""");
        }

        // Caracteres con rotación y desplazamiento leve
        for (var i = 0; i < code.Length; i++)
        {
            var x = 22 + (i * 31) + RandomNumberGenerator.GetInt32(-2, 3);
            var y = 36 + RandomNumberGenerator.GetInt32(-4, 5);
            var rot = RandomNumberGenerator.GetInt32(-14, 15);
            var color = palette[RandomNumberGenerator.GetInt32(palette.Length)];
            sb.Append($"""<text x="{x}" y="{y}" fill="{color}" font-family="'Consolas','Courier New',monospace" font-size="27" font-weight="800" transform="rotate({rot} {x} {y})">{code[i]}</text>""");
        }

        sb.Append("</svg>");
        return sb.ToString();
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

        var roleHasGlobal = user.UsuarioRoles.Any(ur =>
            ur.Activo && ur.Rol is not null && ur.Rol.Activo && IsGlobalAlcance(ur.Rol.AlcanceDefecto));
        var hasGlobal = roleHasGlobal || me.AlcanceUnidades.Any(a => IsGlobalAlcance(a.Alcance));
        claims.Add(new Claim("scope_global", hasGlobal ? "S" : "N"));
        var emittedUnitIds = new HashSet<long>();
        var emittedValIds = new HashSet<long>();
        foreach (var au in me.AlcanceUnidades)
        {
            if (emittedUnitIds.Add(au.UnidadOrganicaId))
                claims.Add(new Claim("uo_id", au.UnidadOrganicaId.ToString()));
            if (au.PuedeValidar && emittedValIds.Add(au.UnidadOrganicaId))
                claims.Add(new Claim("uo_val", au.UnidadOrganicaId.ToString()));
        }
        if (user.UnidadOrganicaId > 0)
        {
            if (emittedUnitIds.Add(user.UnidadOrganicaId))
                claims.Add(new Claim("uo_id", user.UnidadOrganicaId.ToString()));
            if ((user.EsValidador || user.EsCoordinador) && emittedValIds.Add(user.UnidadOrganicaId))
                claims.Add(new Claim("uo_val", user.UnidadOrganicaId.ToString()));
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

        if (alcanceUnidades.Count == 0 && user.UnidadOrganica is not null)
        {
            var defaultAlcance = ResolveDefaultAlcanceFromRoles(activeRoles);
            alcanceUnidades.Add(new AlcanceUnidadDto(
                user.UnidadOrganicaId,
                user.UnidadOrganica.Codigo,
                defaultAlcance,
                user.EsValidador || user.EsCoordinador));
        }

        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var rolFront = activeRoles.FirstOrDefault()?.CodigoFront ?? "reg";

        var sspUltimaActualizacion = await db.LotesCarga
            .AsNoTracking()
            .Where(l => l.Fuente != null && l.Fuente.Codigo == "SSP"
                && l.EstadoLote != null && l.EstadoLote.Codigo == "EXITOSO")
            .OrderByDescending(l => l.FechaFin ?? l.FechaInicio)
            .Select(l => (DateTimeOffset?)(l.FechaFin ?? l.FechaInicio))
            .FirstOrDefaultAsync(ct);

        if (sspUltimaActualizacion is null)
        {
            sspUltimaActualizacion = await db.CacheSspMonitoreoRaw
                .AsNoTracking()
                .Where(c => c.TipoSeccion == 1)
                .OrderByDescending(c => c.FechaActualizacionUtc)
                .Select(c => (DateTimeOffset?)c.FechaActualizacionUtc)
                .FirstOrDefaultAsync(ct);
        }

        var sspProximaActualizacion = SspSyncScheduleHelper.GetNextScheduledRunUtc(
            timeProvider.GetUtcNow(),
            sspOptions.Value);

        var nowUtc = timeProvider.GetUtcNow();
        var fAmb = await parameterCache.GetIntAsync("fuentes.umbral_ambar_dias", 7, ct);
        var fRoj = await parameterCache.GetIntAsync("fuentes.umbral_rojo_dias", 15, ct);
        var oeceAmb = await parameterCache.GetIntAsync("fuentes.oece_umbral_ambar_dias", 35, ct);
        var oeceRoj = await parameterCache.GetIntAsync("fuentes.oece_umbral_rojo_dias", 50, ct);

        var lotesByFuente = await db.LotesCarga
            .AsNoTracking()
            .Where(l => l.Fuente != null && l.EstadoLote != null && (l.EstadoLote.Codigo == "EXITOSO" || l.EstadoLote.Codigo == "PARCIAL"))
            .GroupBy(l => l.Fuente!.Codigo)
            .Select(g => new { Codigo = g.Key, Fecha = g.Max(x => x.FechaFin ?? x.FechaInicio) })
            .ToListAsync(ct);

        DateTimeOffset? GetLoteFecha(params string[] codigos) =>
            lotesByFuente
                .Where(x => codigos.Contains(x.Codigo, StringComparer.OrdinalIgnoreCase))
                .Select(x => (DateTimeOffset?)x.Fecha)
                .OrderByDescending(x => x)
                .FirstOrDefault();

        var vmcsFecha = await db.DestrabeCargas
            .AsNoTracking()
            .OrderByDescending(c => c.FechaCarga)
            .Select(c => (DateTimeOffset?)c.FechaCarga)
            .FirstOrDefaultAsync(ct);

        FuenteEstadoDto BuildFuente(string cod, string nombre, string aporta, DateTimeOffset? fecha, int amb, int roj)
        {
            if (fecha is null)
                return new FuenteEstadoDto(cod, nombre, aporta, null, null, amb, roj, "SIN_DATOS");
            var dias = Math.Max(0, (int)Math.Floor((nowUtc - fecha.Value).TotalDays));
            var st = dias >= roj ? "ROJO" : dias >= amb ? "AMBAR" : "AL_DIA";
            return new FuenteEstadoDto(cod, nombre, aporta, fecha, dias, amb, roj, st);
        }

        var fuentesEstado = new List<FuenteEstadoDto>
        {
            BuildFuente("SSP", "SSP (API de la OGEI)", "Datos generales, estado de obra, avance físico y contratos (tipos 1, 3 y 4)", sspUltimaActualizacion, fAmb, fRoj),
            BuildFuente("SIAF", "SIAF (consulta por CUI)", "Presupuesto: PIA, PIM, certificado, comprometido, devengado y girado", GetLoteFecha("SIAF_OGEI", "SSI_MEF"), fAmb, fRoj),
            BuildFuente("SSI", "SSI (MEF)", "Costo actualizado, estado de la inversión y Formato 12-B", GetLoteFecha("INVIERTE_PE", "SSI_MEF"), fAmb, fRoj),
            BuildFuente("VMCS", "Matriz del VMCS (carga UTP)", "Obras paralizadas: causal, destrabe y compromisos", vmcsFecha, fAmb, fRoj),
            BuildFuente("OECE", "OECE · Contrataciones Abiertas", "Complemento: procesos nuevos por CUI (paquete mensual OCDS)", GetLoteFecha("SEACE_OECE"), oeceAmb, oeceRoj),
        };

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

        return new MeResponse(
            perfil,
            roleCodes,
            permSet,
            alcanceUnidades,
            allowedMenus,
            fechaCorte,
            sspUltimaActualizacion,
            sspProximaActualizacion,
            fuentesEstado);
    }

    private static bool IsGlobalAlcance(string? alcance) =>
        string.Equals(alcance, "TODO", StringComparison.OrdinalIgnoreCase)
        || string.Equals(alcance, "GLOBAL", StringComparison.OrdinalIgnoreCase);

    private static string ResolveDefaultAlcanceFromRoles(IEnumerable<Rol> activeRoles)
    {
        var list = activeRoles as IList<Rol> ?? activeRoles.ToList();
        if (list.Any(r => IsGlobalAlcance(r.AlcanceDefecto)))
            return "TODO";
        if (list.Any(r => string.Equals(r.AlcanceDefecto, "UNIDAD", StringComparison.OrdinalIgnoreCase)))
            return "UNIDAD";
        return "PROPIO";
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
