using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class AdminAuditoriaService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IIdentityProvider identityProvider,
    PasswordPolicyValidator passwordPolicyValidator,
    TimeProvider timeProvider) : IAdminAuditoriaService
{
    public async Task<PagedResult<EventoAuditoriaDto>> GetEventosAuditoriaAsync(
        string? entidad, long? usuarioId, DateTimeOffset? desde, DateTimeOffset? hasta, Guid? correlacionId, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = db.EventosAuditoria.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(entidad)) q = q.Where(e => e.NombreEntidad == entidad);
        if (usuarioId.HasValue) q = q.Where(e => e.UsuarioId == usuarioId.Value);
        if (desde.HasValue) q = q.Where(e => e.FechaCreacion >= desde.Value);
        if (hasta.HasValue) q = q.Where(e => e.FechaCreacion <= hasta.Value);
        if (correlacionId.HasValue) q = q.Where(e => e.CorrelacionId == correlacionId.Value);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(e => e.FechaCreacion).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(e => new EventoAuditoriaDto(
                e.EventoId, e.CorrelacionId, e.UsuarioId, e.UsuarioCorreo, e.IpOrigen,
                e.EsquemaEntidad, e.NombreEntidad, e.EntidadId, e.Accion,
                e.ValoresAntesJson, e.ValoresDespuesJson, e.FechaCreacion))
            .ToListAsync(ct);

        return new PagedResult<EventoAuditoriaDto>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<UsuarioAdminDto>> GetUsuariosAsync(CancellationToken ct = default)
        => await db.Usuarios.AsNoTracking()
            .IgnoreQueryFilters()
            .Where(u => !u.Eliminado)
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol)
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new UsuarioAdminDto(
                u.UsuarioId, u.Correo, u.NombreCompleto, u.Cargo,
                u.UnidadOrganica != null ? u.UnidadOrganica.Codigo : string.Empty,
                u.Subunidad, u.EsValidador, u.Activo,
                u.UsuarioRoles.Where(ur => ur.Activo && ur.Rol != null).Select(ur => ur.Rol!.Codigo).ToList(),
                u.EsCoordinador))
            .ToListAsync(ct);

    public async Task<UsuarioAdminDto> UpsertUsuarioAsync(UsuarioAdminUpsertRequest request, CancellationToken ct = default)
    {
        var uo = await db.UnidadesOrganicas.FirstOrDefaultAsync(u => u.Codigo == request.UnidadCodigo, ct)
            ?? throw new NotFoundException("UnidadOrganica", request.UnidadCodigo);

        var roles = await db.Roles.Include(r => r.PoliticaContrasena)
            .Where(r => request.Roles.Contains(r.Codigo)).ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(request.ClaveInicial))
        {
            var pol = roles.Select(r => r.PoliticaContrasena).FirstOrDefault(p => p is not null)
                ?? await db.PoliticasContrasena.OrderBy(p => p.PoliticaContrasenaId).FirstOrDefaultAsync(ct);
            if (pol is not null)
            {
                var errs = passwordPolicyValidator.Validate(request.ClaveInicial, pol);
                if (errs.Count > 0)
                    throw new DomainRuleException("POLITICA_CONTRASENA", string.Join(" ", errs));
            }
        }

        Usuario? user = null;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            if (request.Id.HasValue)
            {
                user = await db.Usuarios.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.UsuarioId == request.Id.Value, ct)
                    ?? throw new NotFoundException("Usuario", request.Id.Value);
                user.Eliminado = false;
                user.UsuarioEliminacion = null;
                user.FechaEliminacion = null;
                user.NombreCompleto = request.NombreCompleto.Trim();
                user.Cargo = request.Cargo.Trim();
                user.UnidadOrganicaId = uo.UnidadOrganicaId;
                user.Subunidad = string.IsNullOrWhiteSpace(request.Subunidad) ? null : request.Subunidad.Trim();
                user.EsValidador = request.EsValidador;
                user.EsCoordinador = request.EsCoordinador;
                user.Activo = request.Activo;
                if (!string.IsNullOrWhiteSpace(request.ClaveInicial))
                    user.HashContrasena = identityProvider.HashPassword(request.ClaveInicial);
            }
            else
            {
                var normalizedEmail = request.Correo.Trim().ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(normalizedEmail))
                    throw new DomainRuleException("CORREO_REQUERIDO", "El correo institucional es obligatorio.");

                var emailExists = await db.Usuarios.IgnoreQueryFilters()
                    .AnyAsync(u => u.Correo.ToLower() == normalizedEmail, ct);
                if (emailExists)
                    throw new DomainRuleException("CORREO_DUPLICADO", $"Ya existe un usuario registrado con el correo '{normalizedEmail}'.");

                user = new Usuario
                {
                    Correo = normalizedEmail,
                    NombreCompleto = request.NombreCompleto.Trim(),
                    Cargo = request.Cargo.Trim(),
                    UnidadOrganicaId = uo.UnidadOrganicaId,
                    Subunidad = string.IsNullOrWhiteSpace(request.Subunidad) ? null : request.Subunidad.Trim(),
                    EsValidador = request.EsValidador,
                    EsCoordinador = request.EsCoordinador,
                    Activo = request.Activo,
                    HashContrasena = !string.IsNullOrWhiteSpace(request.ClaveInicial)
                        ? identityProvider.HashPassword(request.ClaveInicial)
                        : null
                };
                db.Usuarios.Add(user);
                await db.SaveChangesAsync(ct);
            }

            var desiredRoleIds = roles.Select(r => r.RolId).ToHashSet();
            var existingUserRoles = await db.UsuarioRoles
                .IgnoreQueryFilters()
                .Where(ur => ur.UsuarioId == user.UsuarioId)
                .ToListAsync(ct);

            foreach (var existing in existingUserRoles)
            {
                existing.Activo = desiredRoleIds.Contains(existing.RolId);
                if (existing.Activo)
                {
                    existing.Eliminado = false;
                    existing.UsuarioEliminacion = null;
                    existing.FechaEliminacion = null;
                }
            }

            var existingRoleIds = existingUserRoles.Select(ur => ur.RolId).ToHashSet();
            foreach (var rol in roles.Where(r => !existingRoleIds.Contains(r.RolId)))
            {
                db.UsuarioRoles.Add(new UsuarioRol
                {
                    UsuarioId = user.UsuarioId,
                    RolId = rol.RolId,
                    FechaInicioVigencia = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)
                });
            }

            if (request.AlcanceUnidades is { Count: > 0 })
            {
                foreach (var au in request.AlcanceUnidades)
                {
                    var auUo = await db.UnidadesOrganicas.FirstOrDefaultAsync(x => x.Codigo == au.UnidadCodigo, ct)
                        ?? throw new NotFoundException("UnidadOrganica", au.UnidadCodigo);
                    var existingAu = await db.UsuarioUnidades
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(x => x.UsuarioId == user.UsuarioId && x.UnidadOrganicaId == auUo.UnidadOrganicaId, ct);
                    if (existingAu is null)
                    {
                        db.UsuarioUnidades.Add(new UsuarioUnidad
                        {
                            UsuarioId = user.UsuarioId,
                            UnidadOrganicaId = auUo.UnidadOrganicaId,
                            Alcance = au.Alcance,
                            PuedeValidar = au.PuedeValidar
                        });
                    }
                    else
                    {
                        existingAu.Eliminado = false;
                        existingAu.UsuarioEliminacion = null;
                        existingAu.FechaEliminacion = null;
                        existingAu.Activo = true;
                        existingAu.Alcance = au.Alcance;
                        existingAu.PuedeValidar = au.PuedeValidar;
                    }
                }
            }
            else
            {
                var defaultAlcance = roles.Any(r =>
                        string.Equals(r.AlcanceDefecto, "TODO", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(r.AlcanceDefecto, "GLOBAL", StringComparison.OrdinalIgnoreCase))
                    ? "TODO"
                    : roles.Any(r => string.Equals(r.AlcanceDefecto, "UNIDAD", StringComparison.OrdinalIgnoreCase))
                        ? "UNIDAD"
                        : "PROPIO";
                var puedeValidarDefault = request.EsValidador || request.EsCoordinador;

                var existingDefaultAu = await db.UsuarioUnidades
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.UsuarioId == user.UsuarioId && x.UnidadOrganicaId == uo.UnidadOrganicaId, ct);

                if (existingDefaultAu is null)
                {
                    db.UsuarioUnidades.Add(new UsuarioUnidad
                    {
                        UsuarioId = user.UsuarioId,
                        UnidadOrganicaId = uo.UnidadOrganicaId,
                        Alcance = defaultAlcance,
                        PuedeValidar = puedeValidarDefault
                    });
                }
                else
                {
                    existingDefaultAu.Eliminado = false;
                    existingDefaultAu.UsuarioEliminacion = null;
                    existingDefaultAu.FechaEliminacion = null;
                    existingDefaultAu.Activo = true;
                    existingDefaultAu.Alcance = defaultAlcance;
                    existingDefaultAu.PuedeValidar = puedeValidarDefault;
                }
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return new UsuarioAdminDto(user!.UsuarioId, user.Correo, user.NombreCompleto, user.Cargo, uo.Codigo, user.Subunidad, user.EsValidador, user.Activo, roles.Select(r => r.Codigo).ToList(), user.EsCoordinador);
    }

    public async Task<UsuarioAdminDto> SetUsuarioActivoAsync(long id, bool activo, CancellationToken ct = default)
    {
        var user = await db.Usuarios.IgnoreQueryFilters()
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol)
            .FirstOrDefaultAsync(u => u.UsuarioId == id, ct)
            ?? throw new NotFoundException("Usuario", id);

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            user.Activo = activo;

            if (!activo)
            {
                var now = timeProvider.GetUtcNow();
                var activeSessions = await db.Sesiones
                    .Where(s => s.UsuarioId == id && s.FechaRevocacion == null)
                    .ToListAsync(ct);

                foreach (var s in activeSessions)
                {
                    s.FechaRevocacion = now;
                    s.MotivoRevocacion = "USER_DEACTIVATED";
                }
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return new UsuarioAdminDto(
            user.UsuarioId, user.Correo, user.NombreCompleto, user.Cargo,
            user.UnidadOrganica?.Codigo ?? string.Empty, user.Subunidad, user.EsValidador, user.Activo,
            user.UsuarioRoles.Where(ur => ur.Activo && ur.Rol != null).Select(ur => ur.Rol!.Codigo).ToList(),
            user.EsCoordinador);
    }

    public async Task<IReadOnlyList<RolAdminDto>> GetRolesAsync(CancellationToken ct = default)
        => await db.Roles.AsNoTracking()
            .Include(r => r.PoliticaContrasena)
            .Include(r => r.RolPermisos).ThenInclude(rp => rp.Permiso)
            .OrderBy(r => r.RolId)
            .Select(r => new RolAdminDto(
                r.RolId, r.Codigo, r.CodigoFront, r.Nombre, r.AlcanceDefecto,
                r.PoliticaContrasena != null ? r.PoliticaContrasena.Codigo : string.Empty,
                r.RolPermisos.Where(rp => rp.Activo && rp.Permiso != null).Select(rp => rp.Permiso!.Codigo).OrderBy(c => c).ToList()))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PermisoAdminDto>> GetPermisosAsync(CancellationToken ct = default)
        => await db.Permisos.AsNoTracking()
            .Where(p => p.Activo)
            .OrderBy(p => p.Modulo)
            .ThenBy(p => p.Codigo)
            .Select(p => new PermisoAdminDto(p.PermisoId, p.Codigo, p.Modulo, p.Descripcion))
            .ToListAsync(ct);

    public async Task<RolAdminDto> UpsertRolAsync(RolAdminUpsertRequest request, CancellationToken ct = default)
    {
        var codigo = request.Codigo.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(codigo))
            throw new DomainRuleException("ROL_CODIGO_REQUERIDO", "El código del rol es obligatorio.");

        var nombre = request.Nombre.Trim();
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainRuleException("ROL_NOMBRE_REQUERIDO", "El nombre del rol es obligatorio.");

        var codigoFront = string.IsNullOrWhiteSpace(request.CodigoFront) ? "reg" : request.CodigoFront.Trim().ToLowerInvariant();
        var rawAlcance = (request.AlcanceDefecto ?? string.Empty).Trim().ToUpperInvariant();
        var alcance = rawAlcance switch
        {
            "GLOBAL" or "TODO" => "TODO",
            "PROPIO" => "PROPIO",
            _ => "UNIDAD"
        };

        var politica = !string.IsNullOrWhiteSpace(request.PoliticaContrasenaCodigo)
            ? await db.PoliticasContrasena.FirstOrDefaultAsync(p => p.Codigo == request.PoliticaContrasenaCodigo.Trim(), ct)
            : null;
        politica ??= await db.PoliticasContrasena.OrderBy(p => p.PoliticaContrasenaId).FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("PoliticaContrasena", "DEFAULT");

        Rol? rol = null;
        IReadOnlyList<Permiso> permisosCatalog = [];
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            if (request.Id.HasValue)
            {
                rol = await db.Roles.FirstOrDefaultAsync(r => r.RolId == request.Id.Value, ct)
                    ?? throw new NotFoundException("Rol", request.Id.Value);
                rol.Nombre = nombre;
                rol.CodigoFront = codigoFront;
                rol.Descripcion = request.Descripcion?.Trim();
                rol.AlcanceDefecto = alcance;
                rol.PoliticaContrasenaId = politica.PoliticaContrasenaId;
            }
            else
            {
                var exists = await db.Roles.IgnoreQueryFilters().AnyAsync(r => r.Codigo == codigo, ct);
                if (exists)
                    throw new DomainRuleException("ROL_DUPLICADO", $"Ya existe un rol con el código '{codigo}'.");

                rol = new Rol
                {
                    Codigo = codigo,
                    CodigoFront = codigoFront,
                    Nombre = nombre,
                    Descripcion = request.Descripcion?.Trim(),
                    AlcanceDefecto = alcance,
                    PoliticaContrasenaId = politica.PoliticaContrasenaId
                };
                db.Roles.Add(rol);
                await db.SaveChangesAsync(ct);
            }

            var requestedCodes = (request.Permisos ?? [])
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            permisosCatalog = await db.Permisos
                .Where(p => p.Activo && requestedCodes.Contains(p.Codigo))
                .ToListAsync(ct);

            var desiredPermIds = permisosCatalog.Select(p => p.PermisoId).ToHashSet();
            var existingRolPermisos = await db.RolPermisos
                .IgnoreQueryFilters()
                .Where(rp => rp.RolId == rol.RolId)
                .ToListAsync(ct);

            foreach (var existing in existingRolPermisos)
            {
                existing.Activo = desiredPermIds.Contains(existing.PermisoId);
                if (existing.Activo)
                {
                    existing.Eliminado = false;
                    existing.UsuarioEliminacion = null;
                    existing.FechaEliminacion = null;
                }
            }

            var existingPermIds = existingRolPermisos.Select(rp => rp.PermisoId).ToHashSet();
            foreach (var perm in permisosCatalog.Where(p => !existingPermIds.Contains(p.PermisoId)))
            {
                db.RolPermisos.Add(new RolPermiso
                {
                    RolId = rol.RolId,
                    PermisoId = perm.PermisoId
                });
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return new RolAdminDto(
            rol!.RolId,
            rol.Codigo,
            rol.CodigoFront,
            rol.Nombre,
            rol.AlcanceDefecto,
            politica.Codigo,
            permisosCatalog.Select(p => p.Codigo).OrderBy(c => c).ToList());
    }

    public async Task LogAccesoDenegadoAsync(string ruta, string metodo, string? permisoFaltante, CancellationToken ct = default)
    {
        db.AccesosDenegados.Add(new AccesoDenegado
        {
            CorrelacionId = currentUser.CorrelationId,
            UsuarioId = currentUser.UsuarioId,
            RutaEndpoint = ruta.Length > 250 ? ruta[..250] : ruta,
            MetodoHttp = metodo.Length > 10 ? metodo[..10] : metodo,
            PermisoFaltante = permisoFaltante,
            IpOrigen = currentUser.IpOrigen
        });
        await db.SaveChangesAsync(ct);
    }
}
