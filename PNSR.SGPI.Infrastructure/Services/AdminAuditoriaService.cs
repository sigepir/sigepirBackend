using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Domain.Entities.Ext;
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
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol)
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new UsuarioAdminDto(
                u.UsuarioId, u.Correo, u.NombreCompleto, u.Cargo,
                u.UnidadOrganica != null ? u.UnidadOrganica.Codigo : string.Empty,
                u.Subunidad, u.EsValidador, u.Activo,
                u.UsuarioRoles.Where(ur => ur.Activo && ur.Rol != null).Select(ur => ur.Rol!.Codigo).ToList()))
            .ToListAsync(ct);

    public async Task<UsuarioAdminDto> UpsertUsuarioAsync(UsuarioAdminUpsertRequest request, CancellationToken ct = default)
    {
        var uo = await db.UnidadesOrganicas.FirstOrDefaultAsync(u => u.Codigo == request.UnidadCodigo, ct)
            ?? throw new NotFoundException("UnidadOrganica", request.UnidadCodigo);

        var roles = await db.Roles.Include(r => r.PoliticaContrasena)
            .Where(r => request.Roles.Contains(r.Codigo)).ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(request.ClaveInicial))
        {
            var pol = roles.Select(r => r.PoliticaContrasena).FirstOrDefault(p => p is not null);
            if (pol is not null)
            {
                var errs = passwordPolicyValidator.Validate(request.ClaveInicial, pol);
                if (errs.Count > 0)
                    throw new DomainRuleException("POLITICA_CONTRASENA", string.Join(" ", errs));
            }
        }

        Usuario user;
        if (request.Id.HasValue)
        {
            user = await db.Usuarios.FirstOrDefaultAsync(u => u.UsuarioId == request.Id.Value, ct)
                ?? throw new NotFoundException("Usuario", request.Id.Value);
            user.NombreCompleto = request.NombreCompleto.Trim();
            user.Cargo = request.Cargo.Trim();
            user.UnidadOrganicaId = uo.UnidadOrganicaId;
            user.Subunidad = request.Subunidad;
            user.EsValidador = request.EsValidador;
            if (!string.IsNullOrWhiteSpace(request.ClaveInicial))
                user.HashContrasena = identityProvider.HashPassword(request.ClaveInicial);
        }
        else
        {
            user = new Usuario
            {
                Correo = request.Correo.Trim().ToLowerInvariant(),
                NombreCompleto = request.NombreCompleto.Trim(),
                Cargo = request.Cargo.Trim(),
                UnidadOrganicaId = uo.UnidadOrganicaId,
                Subunidad = request.Subunidad,
                EsValidador = request.EsValidador,
                HashContrasena = !string.IsNullOrWhiteSpace(request.ClaveInicial)
                    ? identityProvider.HashPassword(request.ClaveInicial)
                    : null
            };
            db.Usuarios.Add(user);
            await db.SaveChangesAsync(ct);
        }

        foreach (var rol in roles)
        {
            var exists = await db.UsuarioRoles.AnyAsync(ur => ur.UsuarioId == user.UsuarioId && ur.RolId == rol.RolId, ct);
            if (!exists)
            {
                db.UsuarioRoles.Add(new UsuarioRol
                {
                    UsuarioId = user.UsuarioId,
                    RolId = rol.RolId,
                    VigenteDesde = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)
                });
            }
        }

        if (request.AlcanceUnidades is { Count: > 0 })
        {
            foreach (var au in request.AlcanceUnidades)
            {
                var auUo = await db.UnidadesOrganicas.FirstOrDefaultAsync(x => x.Codigo == au.UnidadCodigo, ct);
                if (auUo is null) continue;
                var existingAu = await db.UsuarioUnidades.FirstOrDefaultAsync(x => x.UsuarioId == user.UsuarioId && x.UnidadOrganicaId == auUo.UnidadOrganicaId, ct);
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
                    existingAu.Alcance = au.Alcance;
                    existingAu.PuedeValidar = au.PuedeValidar;
                }
            }
        }

        await db.SaveChangesAsync(ct);
        return new UsuarioAdminDto(user.UsuarioId, user.Correo, user.NombreCompleto, user.Cargo, uo.Codigo, user.Subunidad, user.EsValidador, user.Activo, roles.Select(r => r.Codigo).ToList());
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

    public async Task LogAccesoDenegadoAsync(string ruta, string metodo, string? permisoFaltante, CancellationToken ct = default)
    {
        db.AccesosDenegados.Add(new AccesoDenegado
        {
            CorrelacionId = currentUser.CorrelationId,
            UsuarioId = currentUser.UsuarioId,
            RutaEndpoint = ruta.Length > 250 ? ruta[..250] : ruta,
            MetodoHttp = metodo.Length > 10 ? metodo[..10] : metodo,
            PermisoFaltante = permisoFaltante,
            IpOrigen = currentUser.IpOrigen,
            FechaCreacion = timeProvider.GetUtcNow()
        });
        await db.SaveChangesAsync(ct);
    }
}
