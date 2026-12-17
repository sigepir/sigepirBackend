using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class PriorizadoService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    TimeProvider timeProvider) : IPriorizadoService
{
    public async Task<PriorizadosEstadoResponse> GetEstadoAsync(CancellationToken ct = default)
    {
        var pgQuery = db.ProyectoGestiones.AsNoTracking().AsQueryable();
        if (!currentUser.HasGlobalScope)
        {
            if (currentUser.AllowedUnitIds.Count == 0)
                return new PriorizadosEstadoResponse(0, 0, 0, 0, [], [], []);

            pgQuery = pgQuery.Where(x => currentUser.AllowedUnitIds.Contains(x.UnidadOrganicaId));
        }

        var scopedIds = await pgQuery.Select(x => x.ProyectoGestionId).ToListAsync(ct);

        var priorizados = await db.Priorizaciones.AsNoTracking()
            .Include(p => p.ProyectoGestion!).ThenInclude(pg => pg.UnidadOrganica)
            .Include(p => p.MetaPriorizada)
            .Include(p => p.Usuario)
            .Where(p => p.Activo && scopedIds.Contains(p.ProyectoGestionId))
            .OrderBy(p => p.FechaMeta)
            .Select(p => new PriorizadoItemDto(
                p.PriorizacionId,
                p.ProyectoGestion != null ? p.ProyectoGestion.Cui : string.Empty,
                p.ProyectoGestion != null ? (p.ProyectoGestion.NombreCorto ?? p.ProyectoGestion.Cui) : string.Empty,
                p.ProyectoGestion != null && p.ProyectoGestion.UnidadOrganica != null ? p.ProyectoGestion.UnidadOrganica.Codigo : string.Empty,
                p.TipoPriorizacion,
                p.MetaPriorizada != null ? p.MetaPriorizada.Descripcion : string.Empty,
                p.FechaMeta, p.Sustento, p.FechaInicioVigencia, p.VersionRegistro,
                p.Usuario != null ? p.Usuario.NombreCompleto : null))
            .ToListAsync(ct);

        var historial = await db.PriorizacionHistoriales.AsNoTracking()
            .Include(h => h.ProyectoGestion)
            .Include(h => h.AccionPriorizacion)
            .Include(h => h.Usuario)
            .Where(h => scopedIds.Contains(h.ProyectoGestionId))
            .OrderByDescending(h => h.FechaEvento).ThenByDescending(h => h.PriorizacionHistorialId)
            .Take(100)
            .Select(h => new PriorizacionHistorialDto(
                h.PriorizacionHistorialId,
                h.ProyectoGestion != null ? h.ProyectoGestion.Cui : string.Empty,
                h.FechaEvento,
                h.AccionPriorizacion != null ? h.AccionPriorizacion.Descripcion : string.Empty,
                h.ValorAnterior, h.ValorNuevo, h.Motivo,
                h.Usuario != null ? h.Usuario.NombreCompleto : string.Empty))
            .ToListAsync(ct);

        var priCuis = priorizados.Select(x => x.Cui).ToHashSet();
        var noPri = await db.ProyectosConsolidados.AsNoTracking()
            .Where(v => scopedIds.Contains(v.ProyectoGestionId) && !priCuis.Contains(v.Cui))
            .Select(v => new ProyectoResumenDto(
                v.Cui, v.NombreCorto, v.NombreOficial, v.UnidadOrganicaCodigo, v.TipoCartera,
                v.EtapaProyectoDescripcion, v.ModalidadEjecucionDescripcion, v.EstadoProyectoDescripcion,
                v.Departamento, v.Provincia, v.Distrito, v.Pim ?? 0m, v.Devengado ?? 0m,
                v.AvanceFisicoReal, v.AvanceFisicoProg, v.CulminaAnioVigente, string.Empty, null, 0, false, 1,
                (double?)v.Latitud, (double?)v.Longitud, v.ZonaGeografica, v.Beneficiarios ?? 0, v.Conexiones ?? 0,
                v.CostoInversion, v.DeficitEstimado, v.RitmoSemanal, 0m, v.FechaTerminoVigente,
                v.Pia ?? 0m, v.Certificado ?? 0m, v.Comprometido ?? 0m, null,
                v.UsuarioIdResponsable != null ? v.UsuarioIdResponsable.Value.ToString() : null))
            .ToListAsync(ct);

        return new PriorizadosEstadoResponse(
            priorizados.Count,
            priorizados.Count(x => x.Tipo == "Compromiso"),
            priorizados.Count(x => x.Tipo == "Contingencia"),
            noPri.Count,
            priorizados, historial, noPri);
    }

    public async Task<PriorizadosEstadoResponse> AplicarCambioAsync(PriorizadoUpsertRequest request, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == request.Cui, ct)
            ?? throw new NotFoundException("Proyecto", request.Cui);

        if (!currentUser.HasGlobalScope && !currentUser.AllowedUnitIds.Contains(pg.UnidadOrganicaId))
            throw new ForbiddenAccessException($"No tiene acceso al proyecto '{request.Cui}' por alcance de unidad orgánica.");

        if (request.ArchivoSustentoId.HasValue)
        {
            var existeArchivo = await db.Archivos.AnyAsync(a => a.ArchivoId == request.ArchivoSustentoId.Value, ct);
            if (!existeArchivo)
                throw new NotFoundException("Archivo", request.ArchivoSustentoId.Value);
        }

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var existing = await db.Priorizaciones
                .IgnoreQueryFilters()
                .Include(p => p.MetaPriorizada)
                .FirstOrDefaultAsync(p => p.ProyectoGestionId == pg.ProyectoGestionId, ct);

            if (request.Modo == "out")
            {
                if (existing is null || existing.Eliminado)
                    throw new NotFoundException("Priorizacion", request.Cui);

                var accionRetiro = await db.AccionesPriorizacion.FirstAsync(a => a.Codigo == "RETIRO", ct);

                db.PriorizacionHistoriales.Add(new PriorizacionHistorial
                {
                    ProyectoGestionId = pg.ProyectoGestionId,
                    FechaEvento = fechaCorte,
                    AccionPriorizacionId = accionRetiro.AccionPriorizacionId,
                    ValorAnterior = existing.MetaPriorizada?.Descripcion ?? "Priorizado",
                    ValorNuevo = null,
                    Motivo = request.Mot ?? "Retiro de cartera priorizada",
                    ArchivoId = request.ArchivoSustentoId,
                    UsuarioId = userId
                });

                existing.Activo = false;
                db.Priorizaciones.Remove(existing);
            }
            else
            {
                var metaNorm = MasterTextNormalizer.ToUpperAsciiSpanish(request.Meta ?? string.Empty);
                var meta = await db.MetasPriorizadas.FirstOrDefaultAsync(m => m.Codigo == request.Meta || m.Descripcion == metaNorm, ct)
                    ?? throw new DomainRuleException("META_INVALIDA", $"Meta priorizada '{request.Meta}' no encontrada.");

                if (existing is null || existing.Eliminado)
                {
                    var accionInc = await db.AccionesPriorizacion.FirstAsync(a => a.Codigo == "INCLUSION", ct);
                    if (existing is null)
                    {
                        db.Priorizaciones.Add(new Priorizacion
                        {
                            ProyectoGestionId = pg.ProyectoGestionId,
                            TipoPriorizacion = "Priorizado",
                            MetaPriorizadaId = meta.MetaPriorizadaId,
                            FechaMeta = request.Fm!.Value,
                            Sustento = request.Sust!.Trim(),
                            ArchivoId = request.ArchivoSustentoId,
                            FechaInicioVigencia = fechaCorte,
                            UsuarioId = userId,
                            Activo = true
                        });
                    }
                    else
                    {
                        existing.Eliminado = false;
                        existing.UsuarioEliminacion = null;
                        existing.FechaEliminacion = null;
                        existing.Activo = true;
                        existing.TipoPriorizacion = "Priorizado";
                        existing.MetaPriorizadaId = meta.MetaPriorizadaId;
                        existing.FechaMeta = request.Fm!.Value;
                        existing.Sustento = request.Sust!.Trim();
                        existing.ArchivoId = request.ArchivoSustentoId;
                        existing.FechaInicioVigencia = fechaCorte;
                        existing.UsuarioId = userId;
                    }

                    db.PriorizacionHistoriales.Add(new PriorizacionHistorial
                    {
                        ProyectoGestionId = pg.ProyectoGestionId,
                        FechaEvento = fechaCorte,
                        AccionPriorizacionId = accionInc.AccionPriorizacionId,
                        ValorAnterior = null,
                        ValorNuevo = meta.Descripcion,
                        Motivo = request.Sust!.Trim(),
                        ArchivoId = request.ArchivoSustentoId,
                        UsuarioId = userId
                    });
                }
                else
                {
                    var accion = await db.AccionesPriorizacion.FirstAsync(a => a.Codigo == "CAMBIO_META", ct);

                    db.PriorizacionHistoriales.Add(new PriorizacionHistorial
                    {
                        ProyectoGestionId = pg.ProyectoGestionId,
                        FechaEvento = fechaCorte,
                        AccionPriorizacionId = accion.AccionPriorizacionId,
                        ValorAnterior = existing.MetaPriorizada?.Descripcion ?? "Priorizado",
                        ValorNuevo = meta.Descripcion,
                        Motivo = request.Mot ?? request.Sust ?? "Actualización de priorización",
                        ArchivoId = request.ArchivoSustentoId,
                        UsuarioId = userId
                    });

                    existing.TipoPriorizacion = "Priorizado";
                    existing.MetaPriorizadaId = meta.MetaPriorizadaId;
                    existing.FechaMeta = request.Fm!.Value;
                    existing.Sustento = request.Sust!.Trim();
                    existing.ArchivoId = request.ArchivoSustentoId ?? existing.ArchivoId;
                }
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return await GetEstadoAsync(ct);
    }

}
