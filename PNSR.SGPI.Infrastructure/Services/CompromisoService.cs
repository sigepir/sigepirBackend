using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class CompromisoService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    TimeProvider timeProvider) : ICompromisoService
{
    public async Task<CompromisosBandejaResponse> GetCompromisosAsync(CancellationToken ct = default)
    {
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var compQuery = db.Compromisos.AsNoTracking()
            .Include(c => c.ProyectoGestion!).ThenInclude(pg => pg.UnidadOrganica)
            .Include(c => c.Evidencias)
            .AsQueryable();

        if (!currentUser.HasGlobalScope && currentUser.AllowedUnitIds.Count > 0)
        {
            compQuery = compQuery.Where(c => c.ProyectoGestion != null && currentUser.AllowedUnitIds.Contains(c.ProyectoGestion.UnidadOrganicaId));
        }

        var items = await compQuery
            .OrderBy(c => c.FechaCompromiso)
            .Select(c => new CompromisoDto(
                c.CompromisoId, c.Codigo,
                c.ProyectoGestion != null ? c.ProyectoGestion.Cui : string.Empty,
                c.ProyectoGestion != null ? (c.ProyectoGestion.NombreCorto ?? c.ProyectoGestion.Cui) : string.Empty,
                c.ProyectoGestion != null && c.ProyectoGestion.UnidadOrganica != null ? c.ProyectoGestion.UnidadOrganica.Codigo : string.Empty,
                c.Problema, c.Decision, c.ResponsableTexto, c.FechaCompromiso, c.EstadoCompromiso, c.FechaRegistro,
                c.Evidencias.Select(e => e.ArchivoId).ToList(), c.VersionRegistro))
            .ToListAsync(ct);

        return new CompromisosBandejaResponse(
            items.Count(c => c.Est == "Pendiente"),
            items.Count(c => c.Est == "En curso"),
            items.Count(c => c.Est != "Cumplido" && c.F < fechaCorte),
            items.Count(c => c.Est == "Cumplido"),
            items);
    }

    public async Task<CompromisoDto> CreateAsync(CompromisoUpsertRequest request, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var pg = await db.ProyectoGestiones.Include(p => p.UnidadOrganica).FirstOrDefaultAsync(p => p.Cui == request.Cui, ct)
            ?? throw new NotFoundException("Proyecto", request.Cui);

        var nextSeq = await db.Compromisos.IgnoreQueryFilters().CountAsync(ct) + 1;
        var estado = request.ArchivoEvidenciaId.HasValue ? "Cumplido" : request.Est;

        var comp = new Compromiso
        {
            Codigo = $"C-{nextSeq:D4}",
            ProyectoGestionId = pg.ProyectoGestionId,
            Problema = request.Prob.Trim(),
            Decision = request.Dec.Trim(),
            ResponsableTexto = request.Resp.Trim(),
            FechaCompromiso = request.F,
            EstadoCompromiso = estado,
            FechaRegistro = fechaCorte,
            UsuarioId = userId
        };

        db.Compromisos.Add(comp);
        await db.SaveChangesAsync(ct);

        db.CompromisoHistoriales.Add(new CompromisoHistorial
        {
            CompromisoId = comp.CompromisoId,
            EstadoAnterior = null,
            EstadoNuevo = estado,
            Comentario = "CreaciÃ³n de compromiso",
            UsuarioId = userId
        });

        if (request.ArchivoEvidenciaId.HasValue)
        {
            db.CompromisoEvidencias.Add(new CompromisoEvidencia
            {
                CompromisoId = comp.CompromisoId,
                ArchivoId = request.ArchivoEvidenciaId.Value,
                UsuarioId = userId
            });
        }

        await db.SaveChangesAsync(ct);
        return new CompromisoDto(
            comp.CompromisoId, comp.Codigo, pg.Cui, pg.NombreCorto ?? pg.Cui, pg.UnidadOrganica?.Codigo ?? string.Empty,
            comp.Problema, comp.Decision, comp.ResponsableTexto, comp.FechaCompromiso, comp.EstadoCompromiso,
            comp.FechaRegistro, request.ArchivoEvidenciaId.HasValue ? [request.ArchivoEvidenciaId.Value] : [], comp.VersionRegistro);
    }

    public async Task<CompromisoDto> UpdateAsync(long id, CompromisoUpsertRequest request, int? ifMatchVersion, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var comp = await db.Compromisos
            .Include(c => c.ProyectoGestion!).ThenInclude(pg => pg.UnidadOrganica)
            .Include(c => c.Evidencias)
            .FirstOrDefaultAsync(c => c.CompromisoId == id, ct)
            ?? throw new NotFoundException("Compromiso", id);

        if (comp.ProyectoGestion is not null && !currentUser.CanAccessUnit(comp.ProyectoGestion.UnidadOrganicaId))
            throw new ForbiddenAccessException("No tiene alcance sobre la unidad orgÃ¡nica de este compromiso.", PermissionCodes.CompromisosEditar);

        var expected = ifMatchVersion ?? request.Version;
        if (expected.HasValue && comp.VersionRegistro != expected.Value)
            throw new ConcurrencyConflictException("Compromiso", id.ToString(), expected.Value, comp.VersionRegistro);

        var estadoAnterior = comp.EstadoCompromiso;
        var estadoNuevo = request.ArchivoEvidenciaId.HasValue ? "Cumplido" : request.Est;

        comp.Problema = request.Prob.Trim();
        comp.Decision = request.Dec.Trim();
        comp.ResponsableTexto = request.Resp.Trim();
        comp.FechaCompromiso = request.F;
        comp.EstadoCompromiso = estadoNuevo;

        if (estadoAnterior != estadoNuevo)
        {
            db.CompromisoHistoriales.Add(new CompromisoHistorial
            {
                CompromisoId = comp.CompromisoId,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estadoNuevo,
                Comentario = request.ArchivoEvidenciaId.HasValue ? "Cumplido con evidencia adjunta" : "ActualizaciÃ³n de estado",
                UsuarioId = userId
            });
        }

        if (request.ArchivoEvidenciaId.HasValue && !comp.Evidencias.Any(e => e.ArchivoId == request.ArchivoEvidenciaId.Value))
        {
            db.CompromisoEvidencias.Add(new CompromisoEvidencia
            {
                CompromisoId = comp.CompromisoId,
                ArchivoId = request.ArchivoEvidenciaId.Value,
                UsuarioId = userId
            });
        }

        await db.SaveChangesAsync(ct);

        var evIds = await db.CompromisoEvidencias.AsNoTracking()
            .Where(e => e.CompromisoId == comp.CompromisoId).Select(e => e.ArchivoId).ToListAsync(ct);

        return new CompromisoDto(
            comp.CompromisoId, comp.Codigo, comp.ProyectoGestion?.Cui ?? string.Empty,
            comp.ProyectoGestion?.NombreCorto ?? string.Empty,
            comp.ProyectoGestion?.UnidadOrganica?.Codigo ?? string.Empty,
            comp.Problema, comp.Decision, comp.ResponsableTexto, comp.FechaCompromiso, comp.EstadoCompromiso,
            comp.FechaRegistro, evIds, comp.VersionRegistro);
    }

}
