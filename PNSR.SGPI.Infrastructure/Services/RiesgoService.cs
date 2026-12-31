using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class RiesgoService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    RiskScoringService riskScoringService,
    TimeProvider timeProvider) : IRiesgoService
{
    public async Task<IReadOnlyList<RiesgoResumenDto>> GetRiesgosAsync(
        string? uo, string? q, string? niv, string? est, string? p, string? i, string? cat, CancellationToken ct = default)
    {
        var query = db.Riesgos.AsNoTracking()
            .Include(r => r.ProyectoGestion!).ThenInclude(pg => pg.UnidadOrganica)
            .Include(r => r.Hito)
            .Include(r => r.UsuarioRegistrador)
            .Include(r => r.UsuarioValidador)
            .Include(r => r.EscalaProbabilidad)
            .Include(r => r.EscalaImpacto)
            .Include(r => r.NivelRiesgo)
            .Include(r => r.EstadoRiesgo)
            .Include(r => r.Categorias).ThenInclude(rc => rc.CategoriaRiesgo)
            .Include(r => r.PlanAcciones)
            .AsQueryable();

        if (!currentUser.HasGlobalScope)
        {
            if (currentUser.AllowedUnitIds.Count == 0)
                return [];

            query = query.Where(r => r.ProyectoGestion != null && currentUser.AllowedUnitIds.Contains(r.ProyectoGestion.UnidadOrganicaId));
        }

        var list = await query
            .OrderByDescending(r => r.PuntajeCalculado)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(uo))
            list = list.Where(r => r.ProyectoGestion?.UnidadOrganica?.Codigo.Equals(uo, StringComparison.OrdinalIgnoreCase) == true).ToList();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var ql = q.Trim().ToLowerInvariant();
            list = list.Where(r => r.Codigo.ToLowerInvariant().Contains(ql)
                || r.Evento.ToLowerInvariant().Contains(ql)
                || (r.ProyectoGestion?.Cui.Contains(ql, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }
        if (!string.IsNullOrWhiteSpace(est))
        {
            if (est.Equals("act", StringComparison.OrdinalIgnoreCase))
                list = list.Where(r => r.EstadoRiesgo != null && riskScoringService.IsActiveRisk(r.EstadoRiesgo.Codigo)).ToList();
            else
                list = list.Where(r => r.EstadoRiesgo != null && (r.EstadoRiesgo.Codigo.Equals(est, StringComparison.OrdinalIgnoreCase) || r.EstadoRiesgo.Descripcion.Equals(est, StringComparison.OrdinalIgnoreCase))).ToList();
        }
        if (!string.IsNullOrWhiteSpace(p))
            list = list.Where(r => r.EscalaProbabilidad?.Etiqueta.Equals(p, StringComparison.OrdinalIgnoreCase) == true).ToList();
        if (!string.IsNullOrWhiteSpace(i))
            list = list.Where(r => r.EscalaImpacto?.Etiqueta.Equals(i, StringComparison.OrdinalIgnoreCase) == true).ToList();
        if (!string.IsNullOrWhiteSpace(cat))
            list = list.Where(r => r.Categorias.Any(c => c.CategoriaRiesgo != null && c.CategoriaRiesgo.Descripcion.Contains(cat, StringComparison.OrdinalIgnoreCase))).ToList();

        var dtos = list.Select(MapRiesgoResumen).ToList();

        if (!string.IsNullOrWhiteSpace(niv))
            dtos = dtos.Where(r => r.Nivel.Equals(niv, StringComparison.OrdinalIgnoreCase)).ToList();

        return dtos;
    }

    public async Task<RiesgoDetalleDto> GetByIdAsync(long id, CancellationToken ct = default)
    {
        var r = await LoadRiesgoDetailAsync(id, ct) ?? throw new NotFoundException("Riesgo", id);
        if (r.ProyectoGestion is not null && !currentUser.CanAccessUnit(r.ProyectoGestion.UnidadOrganicaId))
            throw new ForbiddenAccessException("No tiene alcance sobre la unidad orgánica de este riesgo.", PermissionCodes.RiesgosVer);
        return MapRiesgoDetalle(r);
    }

    public async Task<RiesgoDetalleDto> CreateAsync(RiesgoUpsertRequest request, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var user = await db.Usuarios.AsNoTracking().FirstAsync(u => u.UsuarioId == userId, ct);
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == request.Cui, ct)
            ?? throw new NotFoundException("Proyecto", request.Cui);

        if (!currentUser.CanAccessUnit(pg.UnidadOrganicaId))
            throw new ForbiddenAccessException("No tiene alcance sobre la unidad orgánica de este proyecto.", PermissionCodes.RiesgosCrearEditar);

        if (request.HitoId.HasValue)
        {
            var hitoValido = await db.Hitos.AnyAsync(h => h.HitoId == request.HitoId.Value && h.ProyectoGestionId == pg.ProyectoGestionId, ct);
            if (!hitoValido)
                throw new DomainRuleException("HITO_INVALIDO", $"El hito {request.HitoId.Value} no pertenece al proyecto '{pg.Cui}'.");
        }

        var esNotificacionUpp = currentUser.HasPermission(PermissionCodes.RiesgosNotificarUpp)
            && !currentUser.HasPermission(PermissionCodes.RiesgosCrearEditar);

        var prob = await db.EscalasProbabilidad.FirstOrDefaultAsync(x => x.Etiqueta == request.P || x.Codigo == request.P, ct)
            ?? throw new DomainRuleException("PROBABILIDAD_INVALIDA", $"Probabilidad '{request.P}' no encontrada.");
        var imp = await db.EscalasImpacto.FirstOrDefaultAsync(x => x.Etiqueta == request.I || x.Codigo == request.I, ct)
            ?? throw new DomainRuleException("IMPACTO_INVALIDO", $"Impacto '{request.I}' no encontrado.");
        var umbral = await db.UmbralesRiesgo.Where(u => u.Activo && u.FechaFinVigencia == null).OrderByDescending(u => u.FechaInicioVigencia).FirstAsync(ct);
        var corteCrit = await parameterCache.GetDecimalAsync("riesgos.corte_critico_max_alto", RiskScoringService.DefaultCorteCriticoMaxAlto, ct);

        var score = riskScoringService.Evaluate(prob.ValorNumerico, imp.ValorNumerico, request.Mitigable, umbral, corteCrit);
        var accionesCount = request.Acc?.Count ?? 0;
        var estadoSolicitado = NormalizeEstadoRiesgoCodigo(request.Estado ?? "IDENTIFICADO");

        var (estadoEfectivoCod, estadoValInicial) = riskScoringService.ResolveStateAndValidate(
            estadoSolicitado, score, accionesCount, isNew: true, user.EsValidador, esNotificacionUpp);

        var nivelEntity = await db.NivelesRiesgo.FirstAsync(n => n.Codigo == score.NivelEfectivoCodigo, ct);
        var estadoEntity = await db.EstadosRiesgo.FirstAsync(e => e.Codigo == estadoEfectivoCod, ct);
        var compEntity = await db.ComponentesObra.FirstOrDefaultAsync(c => c.Codigo == (request.Comp ?? "GENERAL") || c.Descripcion == MasterTextNormalizer.ToUpperAsciiSpanish(request.Comp ?? "GENERAL"), ct)
            ?? await db.ComponentesObra.FirstAsync(c => c.Codigo == "GENERAL", ct);
        var origEntity = await db.OrigenesRiesgo.FirstOrDefaultAsync(o => o.Codigo == (esNotificacionUpp ? "NOTIFICADO_UPP" : (request.Origen ?? "SEGUIMIENTO_SEMANAL")) || o.Descripcion == MasterTextNormalizer.ToUpperAsciiSpanish(request.Origen ?? "SEGUIMIENTO SEMANAL"), ct)
            ?? await db.OrigenesRiesgo.FirstAsync(o => o.Codigo == "SEGUIMIENTO_SEMANAL", ct);

        long? estrategiaId = null;
        if (!string.IsNullOrWhiteSpace(request.Estrategia))
        {
            var est = await db.EstrategiasRiesgo.FirstOrDefaultAsync(x => x.Codigo == request.Estrategia.ToUpperInvariant() || x.Descripcion == MasterTextNormalizer.ToUpperAsciiSpanish(request.Estrategia), ct);
            estrategiaId = est?.EstrategiaRiesgoId;
        }

        Riesgo? riesgo = null;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var existingCodigos = await db.Riesgos.IgnoreQueryFilters()
                .Select(r => r.Codigo)
                .ToListAsync(ct);
            var maxSeq = existingCodigos
                .Select(c => int.TryParse(c.StartsWith("R-", StringComparison.OrdinalIgnoreCase) ? c[2..] : c, out var n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();

            riesgo = new Riesgo
            {
                Codigo = $"R-{maxSeq + 1:D4}",
                ProyectoGestionId = pg.ProyectoGestionId,
                HitoId = request.HitoId,
                ComponenteObraId = compEntity.ComponenteObraId,
                OrigenRiesgoId = origEntity.OrigenRiesgoId,
                Mitigable = request.Mitigable,
                Causa = request.Causa.Trim(),
                Evento = request.Evento.Trim(),
                Consecuencia = request.Consec.Trim(),
                EscalaProbabilidadId = prob.EscalaProbabilidadId,
                EscalaImpactoId = imp.EscalaImpactoId,
                PuntajeCalculado = score.Puntaje,
                UmbralRiesgoId = score.UmbralRiesgoId,
                NivelRiesgoId = nivelEntity.NivelRiesgoId,
                EstadoRiesgoId = estadoEntity.EstadoRiesgoId,
                EstrategiaRiesgoId = estrategiaId,
                ResponsableTexto = request.Resp,
                FechaLimite = request.Flim,
                EstadoValidacion = estadoValInicial,
                FechaRegistro = fechaCorte,
                UsuarioIdRegistrador = userId,
                UsuarioIdValidador = estadoValInicial == "Validado" ? userId : null,
                FechaValidacion = estadoValInicial == "Validado" ? fechaCorte : null
            };

            db.Riesgos.Add(riesgo);
            await db.SaveChangesAsync(ct);

            await SyncCategoriasAsync(riesgo.RiesgoId, request.Cats, ct);
            await SyncAccionesAsync(riesgo.RiesgoId, request.Acc, userId, ct);

            db.RiesgoHistoriales.Add(new RiesgoHistorial
            {
                RiesgoId = riesgo.RiesgoId,
                FechaEvento = fechaCorte,
                EscalaProbabilidadId = prob.EscalaProbabilidadId,
                EscalaImpactoId = imp.EscalaImpactoId,
                Puntaje = score.Puntaje,
                UmbralRiesgoId = score.UmbralRiesgoId,
                Nota = esNotificacionUpp ? "Notificado por UPP como Propuesto" : "Registro inicial de riesgo",
                UsuarioId = userId
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return await GetByIdAsync(riesgo!.RiesgoId, ct);
    }

    public async Task<RiesgoDetalleDto> UpdateAsync(long id, RiesgoUpsertRequest request, int? ifMatchVersion, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        var riesgo = await db.Riesgos
            .Include(r => r.ProyectoGestion)
            .Include(r => r.PlanAcciones)
            .FirstOrDefaultAsync(r => r.RiesgoId == id, ct)
            ?? throw new NotFoundException("Riesgo", id);

        if (riesgo.ProyectoGestion is not null && !currentUser.CanAccessUnit(riesgo.ProyectoGestion.UnidadOrganicaId))
            throw new ForbiddenAccessException("No tiene alcance sobre la unidad orgánica de este riesgo.", PermissionCodes.RiesgosCrearEditar);

        var expected = ifMatchVersion ?? request.Version;
        if (expected.HasValue && riesgo.VersionRegistro != expected.Value)
            throw new ConcurrencyConflictException("Riesgo", id.ToString(), expected.Value, riesgo.VersionRegistro);

        if (request.HitoId.HasValue)
        {
            var hitoValido = await db.Hitos.AnyAsync(h => h.HitoId == request.HitoId.Value && h.ProyectoGestionId == riesgo.ProyectoGestionId, ct);
            if (!hitoValido)
                throw new DomainRuleException("HITO_INVALIDO", $"El hito {request.HitoId.Value} no pertenece al proyecto del riesgo.");
        }

        var prob = await db.EscalasProbabilidad.FirstOrDefaultAsync(x => x.Etiqueta == request.P || x.Codigo == request.P, ct)
            ?? throw new DomainRuleException("PROBABILIDAD_INVALIDA", $"Probabilidad '{request.P}' no encontrada.");
        var imp = await db.EscalasImpacto.FirstOrDefaultAsync(x => x.Etiqueta == request.I || x.Codigo == request.I, ct)
            ?? throw new DomainRuleException("IMPACTO_INVALIDO", $"Impacto '{request.I}' no encontrado.");
        var umbral = await db.UmbralesRiesgo.Where(u => u.Activo && u.FechaFinVigencia == null).OrderByDescending(u => u.FechaInicioVigencia).FirstAsync(ct);
        var corteCrit = await parameterCache.GetDecimalAsync("riesgos.corte_critico_max_alto", RiskScoringService.DefaultCorteCriticoMaxAlto, ct);

        var score = riskScoringService.Evaluate(prob.ValorNumerico, imp.ValorNumerico, request.Mitigable, umbral, corteCrit);
        var accionesCount = request.Acc?.Count ?? riesgo.PlanAcciones.Count(a => !a.Eliminado);
        var estadoSolicitado = NormalizeEstadoRiesgoCodigo(request.Estado ?? "EN_TRATAMIENTO");

        var (estadoEfectivoCod, _) = riskScoringService.ResolveStateAndValidate(
            estadoSolicitado, score, accionesCount, isNew: false, registradorEsValidador: false, esNotificacionUpp: false);

        var nivelEntity = await db.NivelesRiesgo.FirstAsync(n => n.Codigo == score.NivelEfectivoCodigo, ct);
        var estadoEntity = await db.EstadosRiesgo.FirstAsync(e => e.Codigo == estadoEfectivoCod, ct);

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            riesgo.HitoId = request.HitoId;
            riesgo.Mitigable = request.Mitigable;
            riesgo.Causa = request.Causa.Trim();
            riesgo.Evento = request.Evento.Trim();
            riesgo.Consecuencia = request.Consec.Trim();
            riesgo.EscalaProbabilidadId = prob.EscalaProbabilidadId;
            riesgo.EscalaImpactoId = imp.EscalaImpactoId;
            riesgo.PuntajeCalculado = score.Puntaje;
            riesgo.UmbralRiesgoId = score.UmbralRiesgoId;
            riesgo.NivelRiesgoId = nivelEntity.NivelRiesgoId;
            riesgo.EstadoRiesgoId = estadoEntity.EstadoRiesgoId;
            riesgo.ResponsableTexto = request.Resp;
            riesgo.FechaLimite = request.Flim;
            riesgo.UsuarioIdActualizador = userId;
            riesgo.FechaActualizacion = fechaCorte;

            await SyncCategoriasAsync(riesgo.RiesgoId, request.Cats, ct);
            if (request.Acc is not null) await SyncAccionesAsync(riesgo.RiesgoId, request.Acc, userId, ct);

            db.RiesgoHistoriales.Add(new RiesgoHistorial
            {
                RiesgoId = riesgo.RiesgoId,
                FechaEvento = fechaCorte,
                EscalaProbabilidadId = prob.EscalaProbabilidadId,
                EscalaImpactoId = imp.EscalaImpactoId,
                Puntaje = score.Puntaje,
                UmbralRiesgoId = score.UmbralRiesgoId,
                Nota = "Actualización de riesgo y plan de respuesta",
                UsuarioId = userId
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return await GetByIdAsync(riesgo.RiesgoId, ct);
    }

    public async Task<RiesgoDetalleDto> AceptarAsync(long id, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var riesgo = await db.Riesgos
            .Include(r => r.ProyectoGestion)
            .Include(r => r.EstadoRiesgo)
            .FirstOrDefaultAsync(r => r.RiesgoId == id, ct)
            ?? throw new NotFoundException("Riesgo", id);

        if (riesgo.ProyectoGestion is not null && !currentUser.CanAccessUnit(riesgo.ProyectoGestion.UnidadOrganicaId))
            throw new ForbiddenAccessException("No tiene alcance sobre la unidad orgánica de este riesgo.", PermissionCodes.RiesgosCrearEditar);

        if (riesgo.EstadoRiesgo?.Codigo != "PROPUESTO")
            throw new DomainRuleException("ESTADO_INVALIDO", "Solo se pueden aceptar riesgos en estado PROPUESTO.");

        var identificado = await db.EstadosRiesgo.FirstAsync(e => e.Codigo == "IDENTIFICADO", ct);
        riesgo.EstadoRiesgoId = identificado.EstadoRiesgoId;
        riesgo.EstadoValidacion = "Por validar";
        riesgo.UsuarioIdActualizador = userId;
        riesgo.FechaActualizacion = fechaCorte;

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<RiesgoDetalleDto> RechazarAsync(long id, RechazarRiesgoRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Motivo))
            throw new DomainRuleException("MOTIVO_REQUERIDO", "El motivo de rechazo es obligatorio.");

        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var riesgo = await db.Riesgos
            .Include(r => r.ProyectoGestion)
            .Include(r => r.EstadoRiesgo)
            .FirstOrDefaultAsync(r => r.RiesgoId == id, ct)
            ?? throw new NotFoundException("Riesgo", id);

        if (riesgo.ProyectoGestion is not null && !currentUser.CanAccessUnit(riesgo.ProyectoGestion.UnidadOrganicaId))
            throw new ForbiddenAccessException("No tiene alcance sobre la unidad orgánica de este riesgo.", PermissionCodes.RiesgosCrearEditar);

        var rechazado = await db.EstadosRiesgo.FirstAsync(e => e.Codigo == "RECHAZADO", ct);
        riesgo.EstadoRiesgoId = rechazado.EstadoRiesgoId;
        riesgo.MotivoRechazo = request.Motivo.Trim();
        riesgo.UsuarioIdRechazo = userId;
        riesgo.FechaRechazo = fechaCorte;

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<RiesgoDetalleDto> ValidarAsync(long id, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var riesgo = await db.Riesgos.Include(r => r.ProyectoGestion).FirstOrDefaultAsync(r => r.RiesgoId == id, ct)
            ?? throw new NotFoundException("Riesgo", id);

        if (riesgo.ProyectoGestion is not null && !currentUser.CanValidateUnit(riesgo.ProyectoGestion.UnidadOrganicaId))
            throw new ForbiddenAccessException("Solo el Coordinador Validador de la unidad orgánica puede validar este riesgo.", PermissionCodes.RiesgosValidar);

        riesgo.EstadoValidacion = "Validado";
        riesgo.UsuarioIdValidador = userId;
        riesgo.FechaValidacion = fechaCorte;
        riesgo.ObservacionValidacion = null;

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<RiesgoDetalleDto> ObservarAsync(long id, ObservarRiesgoRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Observacion))
            throw new DomainRuleException("OBSERVACION_REQUERIDA", "Debe indicar una observación.");

        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var riesgo = await db.Riesgos.Include(r => r.ProyectoGestion).FirstOrDefaultAsync(r => r.RiesgoId == id, ct)
            ?? throw new NotFoundException("Riesgo", id);

        if (riesgo.ProyectoGestion is not null && !currentUser.CanValidateUnit(riesgo.ProyectoGestion.UnidadOrganicaId))
            throw new ForbiddenAccessException("Solo el Coordinador Validador de la unidad orgánica puede observar este riesgo.", PermissionCodes.RiesgosValidar);

        riesgo.EstadoValidacion = "Observado";
        riesgo.UsuarioIdValidador = userId;
        riesgo.FechaValidacion = fechaCorte;
        riesgo.ObservacionValidacion = request.Observacion.Trim();

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }


    private async Task SyncCategoriasAsync(long riesgoId, IReadOnlyList<string> cats, CancellationToken ct)
    {
        var existing = await db.RiesgoCategorias
            .IgnoreQueryFilters()
            .Where(rc => rc.RiesgoId == riesgoId)
            .ToListAsync(ct);
        var normalized = cats.Select(MasterTextNormalizer.ToUpperAsciiSpanish).ToHashSet();
        var catEntities = await db.CategoriasRiesgo
            .Where(c => normalized.Contains(c.Descripcion) || cats.Contains(c.Codigo))
            .ToListAsync(ct);

        var targetIds = catEntities.Select(c => c.CategoriaRiesgoId).ToHashSet();

        foreach (var ex in existing)
        {
            if (targetIds.Contains(ex.CategoriaRiesgoId))
            {
                if (ex.Eliminado)
                {
                    ex.Eliminado = false;
                    ex.UsuarioEliminacion = null;
                    ex.FechaEliminacion = null;
                }
            }
            else if (!ex.Eliminado)
            {
                db.RiesgoCategorias.Remove(ex);
            }
        }

        foreach (var tid in targetIds)
        {
            if (!existing.Any(e => e.CategoriaRiesgoId == tid))
            {
                db.RiesgoCategorias.Add(new RiesgoCategoria { RiesgoId = riesgoId, CategoriaRiesgoId = tid });
            }
        }
    }

    private async Task SyncAccionesAsync(long riesgoId, IReadOnlyList<PlanAccionUpsertDto>? acciones, long userId, CancellationToken ct)
    {
        if (acciones is null) return;
        var existing = await db.PlanAcciones.Where(a => a.RiesgoId == riesgoId).ToListAsync(ct);
        var keepIds = new HashSet<long>();
        short order = 1;

        foreach (var dto in acciones)
        {
            if (dto.ArchivoEvidenciaId.HasValue)
            {
                var existsArch = await db.Archivos.AnyAsync(a => a.ArchivoId == dto.ArchivoEvidenciaId.Value, ct);
                if (!existsArch)
                    throw new NotFoundException("Archivo", dto.ArchivoEvidenciaId.Value);
            }

            PlanAccion entity;
            if (dto.Id.HasValue && existing.FirstOrDefault(x => x.PlanAccionId == dto.Id.Value) is { } found)
            {
                entity = found;
                keepIds.Add(entity.PlanAccionId);
                entity.OrdenVisual = order++;
                entity.Descripcion = dto.T.Trim();
                entity.ResponsableTexto = dto.R.Trim();
                entity.FechaCompromiso = dto.F;
                entity.AvancePct = dto.Av;
                entity.EstadoAccion = dto.Est;
            }
            else
            {
                entity = new PlanAccion
                {
                    RiesgoId = riesgoId,
                    OrdenVisual = order++,
                    Descripcion = dto.T.Trim(),
                    ResponsableTexto = dto.R.Trim(),
                    FechaCompromiso = dto.F,
                    AvancePct = dto.Av,
                    EstadoAccion = dto.Est
                };
                db.PlanAcciones.Add(entity);
                await db.SaveChangesAsync(ct);
                keepIds.Add(entity.PlanAccionId);
            }

            if (dto.ArchivoEvidenciaId.HasValue)
            {
                var existingEv = await db.PlanAccionEvidencias
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(e => e.PlanAccionId == entity.PlanAccionId && e.ArchivoId == dto.ArchivoEvidenciaId.Value, ct);
                if (existingEv is null)
                {
                    db.PlanAccionEvidencias.Add(new PlanAccionEvidencia
                    {
                        PlanAccionId = entity.PlanAccionId,
                        ArchivoId = dto.ArchivoEvidenciaId.Value,
                        UsuarioId = userId
                    });
                }
                else
                {
                    existingEv.Eliminado = false;
                    existingEv.UsuarioEliminacion = null;
                    existingEv.FechaEliminacion = null;
                }
            }
        }

        foreach (var old in existing.Where(a => !keepIds.Contains(a.PlanAccionId)))
        {
            db.PlanAcciones.Remove(old);
        }
    }

    private async Task<Riesgo?> LoadRiesgoDetailAsync(long id, CancellationToken ct)
        => await db.Riesgos.AsNoTracking()
            .Include(r => r.ProyectoGestion!).ThenInclude(pg => pg.UnidadOrganica)
            .Include(r => r.Hito)
            .Include(r => r.UsuarioRegistrador)
            .Include(r => r.UsuarioValidador)
            .Include(r => r.ComponenteObra)
            .Include(r => r.OrigenRiesgo)
            .Include(r => r.EscalaProbabilidad)
            .Include(r => r.EscalaImpacto)
            .Include(r => r.NivelRiesgo)
            .Include(r => r.EstadoRiesgo)
            .Include(r => r.EstrategiaRiesgo)
            .Include(r => r.Categorias).ThenInclude(rc => rc.CategoriaRiesgo)
            .Include(r => r.PlanAcciones).ThenInclude(pa => pa.Evidencias)
            .Include(r => r.Historiales).ThenInclude(h => h.EscalaProbabilidad)
            .Include(r => r.Historiales).ThenInclude(h => h.EscalaImpacto)
            .Include(r => r.Historiales).ThenInclude(h => h.Usuario)
            .FirstOrDefaultAsync(r => r.RiesgoId == id, ct);

    private static RiesgoResumenDto MapRiesgoResumen(Riesgo r) => new(
        r.RiesgoId, r.Codigo,
        r.ProyectoGestion?.Cui ?? string.Empty,
        r.ProyectoGestion?.NombreCorto ?? string.Empty,
        r.ProyectoGestion?.UnidadOrganica?.Codigo ?? string.Empty,
        r.EscalaProbabilidad?.Etiqueta ?? string.Empty,
        r.EscalaImpacto?.Etiqueta ?? string.Empty,
        r.PuntajeCalculado,
        r.NivelRiesgo?.Codigo == "CRITICO" ? "CRÍTICO" : (r.NivelRiesgo?.Codigo ?? "BAJA"),
        r.Mitigable,
        r.EstadoRiesgo?.Descripcion ?? string.Empty,
        r.EstadoValidacion,
        r.Evento,
        r.Categorias.Where(c => c.CategoriaRiesgo != null).Select(c => c.CategoriaRiesgo!.Descripcion).ToList(),
        r.PlanAcciones.Count(a => !a.Eliminado),
        r.VersionRegistro,
        Hito: r.Hito?.Descripcion,
        Resp: r.ResponsableTexto,
        Flim: r.FechaLimite,
        AccionesAtendidasCount: r.PlanAcciones.Count(a => !a.Eliminado && (a.EstadoAccion == "Atendida" || a.EstadoAccion == "Cumplida" || a.AvancePct >= 100)),
        UsuarioRegistro: r.UsuarioRegistrador?.NombreCompleto,
        ValUsuario: r.UsuarioValidador?.NombreCompleto,
        ValFecha: r.FechaValidacion);

    private static RiesgoDetalleDto MapRiesgoDetalle(Riesgo r) => new(
        MapRiesgoResumen(r),
        r.HitoId,
        r.ComponenteObra?.Descripcion ?? string.Empty,
        r.OrigenRiesgo?.Descripcion ?? string.Empty,
        r.Causa, r.Consecuencia,
        r.EstrategiaRiesgo?.Descripcion,
        r.ResponsableTexto, r.FechaLimite,
        r.ObservacionValidacion, r.MotivoRechazo, r.FechaRegistro,
        r.PlanAcciones.Where(a => !a.Eliminado).OrderBy(a => a.OrdenVisual)
            .Select(a => new PlanAccionDto(a.PlanAccionId, a.OrdenVisual, a.Descripcion, a.ResponsableTexto, a.FechaCompromiso, a.AvancePct, a.EstadoAccion, a.Evidencias.Select(e => e.ArchivoId).ToList()))
            .ToList(),
        r.Historiales.OrderByDescending(h => h.FechaEvento)
            .Select(h => new RiesgoHistorialDto(h.RiesgoHistorialId, h.FechaEvento, h.EscalaProbabilidad?.Etiqueta ?? string.Empty, h.EscalaImpacto?.Etiqueta ?? string.Empty, h.Puntaje, h.Nota, h.Usuario?.NombreCompleto ?? string.Empty))
            .ToList());

    private static string NormalizeEstadoRiesgoCodigo(string raw) => raw.Trim().ToUpperInvariant() switch
    {
        "EN TRATAMIENTO" or "EN_GESTION" or "EN_TRATAMIENTO" => "EN_TRATAMIENTO",
        "PROPUESTO" => "PROPUESTO",
        "IDENTIFICADO" => "IDENTIFICADO",
        "MATERIALIZADO" => "MATERIALIZADO",
        "CERRADO" => "CERRADO",
        "RECHAZADO" => "RECHAZADO",
        _ => "IDENTIFICADO"
    };
}
