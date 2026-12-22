using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Domain.Common;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

public sealed class EquipoDestrabeService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    TimeProvider timeProvider,
    IEmailSender emailSender,
    IMvcsEmailTemplateBuilder emailTemplateBuilder,
    IOptions<EmailOptions> emailOptions,
    ILogger<EquipoDestrabeService> logger) : IEquipoDestrabeService
{
    public async Task<IReadOnlyList<EquipoUsuarioDto>> GetEquipoUsuariosAsync(CancellationToken ct = default)
    {
        var query = db.Usuarios
            .AsNoTracking()
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol)
            .Where(u => u.Activo);

        if (!currentUser.HasGlobalScope && currentUser.AllowedUnitIds.Count > 0)
        {
            var allowed = currentUser.AllowedUnitIds;
            query = query.Where(u => allowed.Contains(u.UnidadOrganicaId));
        }

        var list = await query
            .OrderBy(u => u.NombreCompleto)
            .ToListAsync(ct);

        return list.Select(u => new EquipoUsuarioDto(
            u.UsuarioId,
            u.NombreCompleto,
            u.Cargo,
            u.UnidadOrganica?.Sigla ?? string.Empty,
            u.Subunidad ?? string.Empty,
            u.UsuarioRoles.FirstOrDefault(r => r.Activo)?.Rol?.CodigoFront ?? "reg",
            u.EsValidador,
            u.EsCoordinador,
            u.Activo)).ToList();
    }

    public async Task AssignProyectoAsync(string cui, AsignacionProyectoRequest request, CancellationToken ct = default)
    {
        if (request.UsuarioIdResponsable.HasValue
            && request.UsuarioIdValidador.HasValue
            && request.UsuarioIdResponsable.Value == request.UsuarioIdValidador.Value)
        {
            throw new DomainRuleException("ASIGNACION_INVALIDA", "El registrador y el validador deben ser personas distintas.");
        }

        if (request.UsuarioIdValidador.HasValue)
        {
            var valUser = await db.Usuarios.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UsuarioId == request.UsuarioIdValidador.Value && u.Activo, ct);
            if (valUser is null || (!valUser.EsValidador && !valUser.EsCoordinador))
                throw new DomainRuleException("VALIDADOR_SIN_PERFIL", "Solo un usuario con perfil de validador o coordinador puede ser asignado como validador.");
        }

        var pg = await db.ProyectoGestiones
            .Include(p => p.UnidadOrganica)
            .Include(p => p.CacheSsp)
            .FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);

        EnsureUnitAccess(pg.UnidadOrganicaId, PermissionCodes.EquipoAsignar);

        var prevResp = pg.UsuarioIdResponsable;
        var prevVal = pg.UsuarioIdValidador;
        var antes = JsonSerializer.Serialize(new { pg.Cui, pg.UsuarioIdResponsable, pg.UsuarioIdValidador });
        pg.UsuarioIdResponsable = request.UsuarioIdResponsable;
        pg.UsuarioIdValidador = request.UsuarioIdValidador;
        var despues = JsonSerializer.Serialize(new { pg.Cui, pg.UsuarioIdResponsable, pg.UsuarioIdValidador, request.Motivo });
        AddAuditEvent("App", "ProyectoGestiones", pg.Cui, "ASIGNACION_PROYECTO", antes, despues);
        await db.SaveChangesAsync(ct);

        var pendientesCorreo = new List<(long UsuarioId, MvcsAsignacionProyectoItem Item)>();
        var nombrePry = pg.CacheSsp?.NombreOficial ?? pg.NombreCorto ?? pg.Cui;
        var uoSigla = pg.UnidadOrganica?.Sigla ?? pg.UnidadOrganica?.Codigo ?? "PNSR";
        if (request.UsuarioIdResponsable.HasValue && request.UsuarioIdResponsable != prevResp)
        {
            pendientesCorreo.Add((request.UsuarioIdResponsable.Value, new MvcsAsignacionProyectoItem(pg.Cui, nombrePry, uoSigla, "Registrador")));
        }
        if (request.UsuarioIdValidador.HasValue && request.UsuarioIdValidador != prevVal)
        {
            pendientesCorreo.Add((request.UsuarioIdValidador.Value, new MvcsAsignacionProyectoItem(pg.Cui, nombrePry, uoSigla, "Validador")));
        }
        if (pendientesCorreo.Count > 0)
        {
            await NotifyAsignacionesAsync(pendientesCorreo, request.Motivo, ct);
        }
    }

    public async Task<int> AssignProyectosLoteAsync(AsignacionLoteRequest request, CancellationToken ct = default)
    {
        if (request.Items is null || request.Items.Count == 0) return 0;

        var cuis = request.Items.Select(x => x.Cui.Trim()).Distinct().ToList();
        var proyectos = await db.ProyectoGestiones
            .Include(p => p.UnidadOrganica)
            .Include(p => p.CacheSsp)
            .Where(p => cuis.Contains(p.Cui))
            .ToDictionaryAsync(p => p.Cui, ct);

        var applied = 0;
        var aplicadosCuis = new List<string>();
        var pendientesCorreo = new List<(long UsuarioId, MvcsAsignacionProyectoItem Item)>();
        foreach (var item in request.Items)
        {
            if (!proyectos.TryGetValue(item.Cui.Trim(), out var pg)) continue;
            if (!currentUser.CanAccessUnit(pg.UnidadOrganicaId)) continue;
            if (item.UsuarioIdResponsable.HasValue
                && item.UsuarioIdValidador.HasValue
                && item.UsuarioIdResponsable.Value == item.UsuarioIdValidador.Value)
            {
                continue;
            }

            var prevResp = pg.UsuarioIdResponsable;
            var prevVal = pg.UsuarioIdValidador;
            pg.UsuarioIdResponsable = item.UsuarioIdResponsable;
            pg.UsuarioIdValidador = item.UsuarioIdValidador;
            applied++;
            aplicadosCuis.Add(pg.Cui);

            var nombrePry = pg.CacheSsp?.NombreOficial ?? pg.NombreCorto ?? pg.Cui;
            var uoSigla = pg.UnidadOrganica?.Sigla ?? pg.UnidadOrganica?.Codigo ?? "PNSR";
            if (item.UsuarioIdResponsable.HasValue && item.UsuarioIdResponsable != prevResp)
            {
                pendientesCorreo.Add((item.UsuarioIdResponsable.Value, new MvcsAsignacionProyectoItem(pg.Cui, nombrePry, uoSigla, "Registrador")));
            }
            if (item.UsuarioIdValidador.HasValue && item.UsuarioIdValidador != prevVal)
            {
                pendientesCorreo.Add((item.UsuarioIdValidador.Value, new MvcsAsignacionProyectoItem(pg.Cui, nombrePry, uoSigla, "Validador")));
            }
        }

        if (applied > 0)
        {
            AddAuditEvent(
                "App",
                "ProyectoGestiones",
                $"LOTE:{applied}",
                "ASIGNACION_LOTE",
                null,
                JsonSerializer.Serialize(new { aplicados = applied, cuis = aplicadosCuis }));
            await db.SaveChangesAsync(ct);

            if (pendientesCorreo.Count > 0)
            {
                await NotifyAsignacionesAsync(pendientesCorreo, "Asignación grupal de cartera en SIGEPIR", ct);
            }
        }

        return applied;
    }

    public async Task<EquipoUsuarioDto> CambiarPerfilUsuarioAsync(long usuarioId, CambiarPerfilEquipoRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Motivo))
            throw new DomainRuleException("MOTIVO_REQUERIDO", "Debes ingresar el motivo del cambio de perfil.");

        var user = await db.Usuarios
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol)
            .FirstOrDefaultAsync(u => u.UsuarioId == usuarioId, ct)
            ?? throw new NotFoundException("Usuario", usuarioId);

        EnsureUnitAccess(user.UnidadOrganicaId, PermissionCodes.EquipoCambiarPerfil);

        var antes = JsonSerializer.Serialize(new { user.UsuarioId, user.Correo, user.EsValidador, user.EsCoordinador });
        user.EsValidador = request.EsValidador;

        if (!request.EsValidador)
        {
            var proyectosConVal = await db.ProyectoGestiones
                .Where(p => p.UsuarioIdValidador == usuarioId)
                .ToListAsync(ct);
            foreach (var p in proyectosConVal)
                p.UsuarioIdValidador = null;
        }

        var despues = JsonSerializer.Serialize(new { user.UsuarioId, user.Correo, user.EsValidador, user.EsCoordinador, motivo = request.Motivo.Trim() });
        AddAuditEvent("Sec", "Usuarios", user.UsuarioId.ToString(), "CAMBIO_PERFIL_EQUIPO", antes, despues);
        await db.SaveChangesAsync(ct);

        return new EquipoUsuarioDto(
            user.UsuarioId,
            user.NombreCompleto,
            user.Cargo,
            user.UnidadOrganica?.Sigla ?? string.Empty,
            user.Subunidad ?? string.Empty,
            user.UsuarioRoles.FirstOrDefault(r => r.Activo)?.Rol?.CodigoFront ?? "reg",
            user.EsValidador,
            user.EsCoordinador,
            user.Activo);
    }

    public async Task<SeguimientoBandejaItemDto> ValidarSeguimientoAsync(
        string cui, ValidarSeguimientoRequest request, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId ?? throw new UnauthorizedAccessException("No autenticado.");
        var estado = (request.Estado ?? string.Empty).Trim().ToLowerInvariant();
        if (estado is not ("validado" or "observado"))
            throw new DomainRuleException("ESTADO_INVALIDO", "El estado debe ser 'validado' u 'observado'.");

        if (estado == "observado" && string.IsNullOrWhiteSpace(request.Observacion))
            throw new DomainRuleException("OBS_REQUERIDA", "Debes indicar el motivo de la observación.");

        var pg = await db.ProyectoGestiones
            .Include(p => p.UnidadOrganica)
            .Include(p => p.CacheSsp!).ThenInclude(c => c.EtapaProyecto)
            .FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);

        EnsureUnitAccess(pg.UnidadOrganicaId, PermissionCodes.SeguimientoValidar);

        var actor = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.UsuarioId == userId, ct);
        var isAdmin = currentUser.Roles.Any(r => r.Equals("ADMIN", StringComparison.OrdinalIgnoreCase));
        var isAssignedVal = pg.UsuarioIdValidador.HasValue && pg.UsuarioIdValidador.Value == userId;
        var canFallbackCoord = !pg.UsuarioIdValidador.HasValue && (actor?.EsCoordinador == true || isAdmin);
        if (!isAssignedVal && !canFallbackCoord && !isAdmin)
            throw new ForbiddenAccessException("Solo el validador asignado del proyecto (o la coordinación si no tiene validador) puede validar este registro.", PermissionCodes.SeguimientoValidar);

        var latest = await db.SeguimientosSemanales
            .Include(s => s.Usuario)
            .Include(s => s.Archivo)
            .Where(s => s.ProyectoGestionId == pg.ProyectoGestionId)
            .OrderByDescending(s => s.FechaCorte)
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException("SeguimientoSemanal", cui);

        if (latest.UsuarioId == userId)
            throw new DomainRuleException("AUTOVALIDACION_PROHIBIDA", "No puedes validar un avance registrado por ti mismo.");

        var valUser = await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.UsuarioId == userId, ct);
        var now = timeProvider.GetUtcNow();
        var antes = JsonSerializer.Serialize(new { latest.EstadoValidacion, latest.ObservacionValidacion });

        latest.EstadoValidacion = estado;
        latest.UsuarioIdValidador = userId;
        latest.FechaValidacion = now;
        latest.ObservacionValidacion = string.IsNullOrWhiteSpace(request.Observacion) ? null : request.Observacion.Trim();

        AddAuditEvent(
            "App",
            "SeguimientosSemanales",
            pg.Cui,
            estado == "validado" ? "VALIDACION_SEMANAL_APROBADA" : "VALIDACION_SEMANAL_OBSERVADA",
            antes,
            JsonSerializer.Serialize(new { pg.Cui, latest.FechaCorte, latest.EstadoValidacion, latest.ObservacionValidacion }));

        await db.SaveChangesAsync(ct);

        return new SeguimientoBandejaItemDto(
            pg.Cui,
            pg.NombreCorto ?? pg.Cui,
            pg.UnidadOrganica?.Codigo ?? string.Empty,
            pg.CacheSsp?.EtapaProyecto?.Descripcion ?? string.Empty,
            pg.CacheSsp?.AvanceFisicoReal,
            latest.AvanceFisico,
            latest.FechaCorte,
            true,
            latest.DetalleSituacional,
            latest.RevisoRiesgos,
            false,
            Usuario: latest.Usuario?.NombreCompleto,
            Evidencia: latest.Archivo?.NombreOriginal,
            ValEstado: latest.EstadoValidacion,
            ValUsuario: valUser?.NombreCompleto,
            ValFecha: DateOnly.FromDateTime(now.UtcDateTime),
            ValObs: latest.ObservacionValidacion);
    }

    public async Task<DestrabeEstadoResponse> GetDestrabeEstadoAsync(CancellationToken ct = default)
    {
        var fichasQuery = db.DestrabeFichas
            .AsNoTracking()
            .Include(f => f.ProyectoGestion)
            .AsQueryable();

        if (!currentUser.HasGlobalScope && currentUser.AllowedUnitIds.Count > 0)
        {
            var allowed = currentUser.AllowedUnitIds;
            fichasQuery = fichasQuery.Where(f => f.ProyectoGestion != null && allowed.Contains(f.ProyectoGestion.UnidadOrganicaId));
        }

        var fichas = await fichasQuery
            .OrderByDescending(f => f.FechaActualizacion)
            .ThenBy(f => f.Cui)
            .Select(f => new DestrabeFichaDto(
                f.DestrabeFichaId,
                f.Cui,
                f.EstadoObra,
                f.SubEstado,
                f.Motivo,
                f.HitoActual,
                f.FechaParalizacion,
                f.FechaEstimadaDestrabe,
                f.EstadoSituacional,
                f.AccionesDestrabe,
                f.AccionesReactivacion,
                f.Responsable,
                f.PresupuestoNecesario2027,
                f.Apm2027,
                f.ProcesoSeleccionJson,
                f.MotivoInclusionRetiro,
                f.FechaActualizacion))
            .ToListAsync(ct);

        var cargas = await db.DestrabeCargas
            .AsNoTracking()
            .OrderByDescending(c => c.FechaCarga)
            .Take(25)
            .Select(c => new DestrabeCargaLogDto(
                c.DestrabeCargaId,
                c.FechaCarga,
                c.ArchivoNombre,
                c.HojaNombre,
                c.UsuarioNombre,
                c.TotalFilas,
                c.FilasAplicadas,
                c.FilasOmitidas))
            .ToListAsync(ct);

        return new DestrabeEstadoResponse(fichas, cargas);
    }

    public async Task<DestrabeFichaDto> UpsertDestrabeAsync(string cui, DestrabeUpsertRequest request, CancellationToken ct = default)
    {
        var pg = await db.ProyectoGestiones.FirstOrDefaultAsync(p => p.Cui == cui, ct)
            ?? throw new NotFoundException("Proyecto", cui);

        EnsureUnitAccess(pg.UnidadOrganicaId, PermissionCodes.DestrabeGestionar);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var ficha = await db.DestrabeFichas.FirstOrDefaultAsync(f => f.ProyectoGestionId == pg.ProyectoGestionId, ct);
        var esNueva = ficha is null;
        var antes = ficha is null ? null : JsonSerializer.Serialize(new { ficha.EstadoObra, ficha.SubEstado, ficha.Motivo, ficha.HitoActual });

        if (ficha is null)
        {
            ficha = new DestrabeFicha
            {
                ProyectoGestionId = pg.ProyectoGestionId,
                Cui = pg.Cui,
            };
            db.DestrabeFichas.Add(ficha);
        }

        ficha.EstadoObra = string.IsNullOrWhiteSpace(request.Es) ? "Paralizada" : request.Es.Trim();
        ficha.SubEstado = request.Sub;
        ficha.Motivo = request.Mot;
        ficha.HitoActual = request.Hito;
        ficha.FechaParalizacion = request.FPar;
        ficha.FechaEstimadaDestrabe = request.FEst;
        ficha.EstadoSituacional = request.EstSit;
        ficha.AccionesDestrabe = request.Acc;
        ficha.AccionesReactivacion = request.AccR;
        ficha.Responsable = request.Resp;
        ficha.PresupuestoNecesario2027 = request.Pres2027;
        ficha.Apm2027 = request.Apm2027;
        ficha.ProcesoSeleccionJson = request.ProcesoSeleccionJson;
        ficha.MotivoInclusionRetiro = request.MotivoInclusionRetiro;
        ficha.FechaActualizacion = today;

        AddAuditEvent(
            "App",
            "DestrabeFichas",
            pg.Cui,
            esNueva ? "DESTRABE_CREAR" : "DESTRABE_ACTUALIZAR",
            antes,
            JsonSerializer.Serialize(new { ficha.Cui, ficha.EstadoObra, ficha.SubEstado, ficha.Motivo, ficha.HitoActual, ficha.MotivoInclusionRetiro }));

        await db.SaveChangesAsync(ct);

        return new DestrabeFichaDto(
            ficha.DestrabeFichaId, ficha.Cui, ficha.EstadoObra, ficha.SubEstado, ficha.Motivo,
            ficha.HitoActual, ficha.FechaParalizacion, ficha.FechaEstimadaDestrabe, ficha.EstadoSituacional,
            ficha.AccionesDestrabe, ficha.AccionesReactivacion, ficha.Responsable,
            ficha.PresupuestoNecesario2027, ficha.Apm2027, ficha.ProcesoSeleccionJson,
            ficha.MotivoInclusionRetiro, ficha.FechaActualizacion);
    }

    public async Task DeleteDestrabeAsync(string cui, string motivo, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(motivo))
            throw new DomainRuleException("MOTIVO_REQUERIDO", "Debes registrar el motivo del retiro de destrabe.");

        var ficha = await db.DestrabeFichas
            .Include(f => f.ProyectoGestion)
            .FirstOrDefaultAsync(f => f.Cui == cui, ct)
            ?? throw new NotFoundException("DestrabeFicha", cui);

        if (ficha.ProyectoGestion is not null)
            EnsureUnitAccess(ficha.ProyectoGestion.UnidadOrganicaId, PermissionCodes.DestrabeGestionar);

        var antes = JsonSerializer.Serialize(new { ficha.Cui, ficha.EstadoObra, ficha.SubEstado });
        ficha.MotivoInclusionRetiro = motivo.Trim();
        db.DestrabeFichas.Remove(ficha);

        AddAuditEvent(
            "App",
            "DestrabeFichas",
            ficha.Cui,
            "DESTRABE_RETIRO",
            antes,
            JsonSerializer.Serialize(new { ficha.Cui, motivoRetiro = motivo.Trim() }));

        await db.SaveChangesAsync(ct);
    }

    public async Task<DestrabeCargaLogDto> AplicarDestrabeLoteAsync(DestrabeCargaLoteRequest request, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var now = timeProvider.GetUtcNow();
        var user = currentUser.UsuarioId.HasValue
            ? await db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.UsuarioId == currentUser.UsuarioId.Value, ct)
            : null;

        var cuis = request.Items.Select(x => x.Cui.Trim()).Distinct().ToList();
        var proyectos = await db.ProyectoGestiones
            .Where(p => cuis.Contains(p.Cui))
            .ToDictionaryAsync(p => p.Cui, ct);

        var pgIds = proyectos.Values.Select(p => p.ProyectoGestionId).ToList();
        var existentes = await db.DestrabeFichas
            .Where(f => pgIds.Contains(f.ProyectoGestionId))
            .ToDictionaryAsync(f => f.ProyectoGestionId, ct);

        var aplicadas = 0;
        foreach (var item in request.Items)
        {
            var cui = item.Cui.Trim();
            if (!proyectos.TryGetValue(cui, out var pg)) continue;
            if (!existentes.TryGetValue(pg.ProyectoGestionId, out var ficha))
            {
                ficha = new DestrabeFicha
                {
                    ProyectoGestionId = pg.ProyectoGestionId,
                    Cui = pg.Cui,
                };
                db.DestrabeFichas.Add(ficha);
                existentes[pg.ProyectoGestionId] = ficha;
            }

            ficha.EstadoObra = string.IsNullOrWhiteSpace(item.Es) ? "Paralizada" : item.Es.Trim();
            ficha.SubEstado = item.Sub;
            ficha.Motivo = item.Mot;
            ficha.FechaParalizacion = item.FPar;
            ficha.FechaEstimadaDestrabe = item.FEst;
            ficha.AccionesDestrabe = item.Acc;
            ficha.Responsable = item.Resp;
            ficha.EstadoSituacional = item.Det;
            ficha.FechaActualizacion = today;
            aplicadas++;
        }

        var log = new DestrabeCarga
        {
            ArchivoNombre = request.ArchivoNombre,
            HojaNombre = request.HojaNombre,
            UsuarioNombre = user?.NombreCompleto ?? currentUser.Correo ?? "Sistema",
            TotalFilas = request.Items.Count,
            FilasAplicadas = aplicadas,
            FilasOmitidas = request.Items.Count - aplicadas,
            FechaCarga = now,
        };
        db.DestrabeCargas.Add(log);

        AddAuditEvent(
            "App",
            "DestrabeCargas",
            request.ArchivoNombre,
            "DESTRABE_CARGA_EXCEL",
            null,
            JsonSerializer.Serialize(new { request.ArchivoNombre, request.HojaNombre, total = request.Items.Count, aplicadas, omitidas = request.Items.Count - aplicadas }));

        await db.SaveChangesAsync(ct);

        return new DestrabeCargaLogDto(
            log.DestrabeCargaId,
            log.FechaCarga,
            log.ArchivoNombre,
            log.HojaNombre,
            log.UsuarioNombre,
            log.TotalFilas,
            log.FilasAplicadas,
            log.FilasOmitidas);
    }

    private void EnsureUnitAccess(long unidadOrganicaId, string permissionCode)
    {
        if (!currentUser.CanAccessUnit(unidadOrganicaId))
            throw new ForbiddenAccessException("No tiene alcance sobre la unidad orgánica del registro.", permissionCode);
    }

    private async Task NotifyAsignacionesAsync(
        IReadOnlyList<(long UsuarioId, MvcsAsignacionProyectoItem Item)> asignaciones,
        string? motivo,
        CancellationToken ct)
    {
        try
        {
            var opts = emailOptions.Value;
            var targetIds = asignaciones.Select(a => a.UsuarioId).Distinct().ToList();
            var users = await db.Usuarios.AsNoTracking()
                .Where(u => targetIds.Contains(u.UsuarioId) && u.Activo)
                .ToDictionaryAsync(u => u.UsuarioId, ct);

            var actorName = currentUser.UsuarioId.HasValue
                ? (await db.Usuarios.AsNoTracking()
                    .Where(u => u.UsuarioId == currentUser.UsuarioId.Value)
                    .Select(u => u.NombreCompleto)
                    .FirstOrDefaultAsync(ct)) ?? currentUser.Correo ?? "Coordinación PNSR"
                : currentUser.Correo ?? "Coordinación PNSR";
            var now = timeProvider.GetUtcNow();
            var today = DateOnly.FromDateTime(now.UtcDateTime);

            foreach (var grp in asignaciones.GroupBy(a => a.UsuarioId))
            {
                if (!users.TryGetValue(grp.Key, out var user)) continue;
                var items = grp.Select(x => x.Item).ToList();

                // 1. Notificación interna (campana in-app)
                var tituloInApp = items.Count == 1
                    ? $"Proyecto asignado: CUI {items[0].Cui} ({items[0].RolAsignado})"
                    : $"Se le asignaron {items.Count} proyectos en SIGEPIR";
                var cuerpoInApp = items.Count == 1
                    ? $"{actorName} le asignó el proyecto {items[0].Cui} ({items[0].NombreProyecto}) como {items[0].RolAsignado}."
                    : $"{actorName} le asignó {items.Count} proyectos (ej.: {string.Join(", ", items.Take(3).Select(x => x.Cui))}).";

                db.Notificaciones.Add(new Notificacion
                {
                    UsuarioId = user.UsuarioId,
                    Canal = "IN_APP",
                    Titulo = tituloInApp.Length > 200 ? tituloInApp[..200] : tituloInApp,
                    Cuerpo = cuerpoInApp.Length > 500 ? cuerpoInApp[..500] : cuerpoInApp,
                    FechaEnvio = now
                });

                // 2. Correo electrónico institucional MVCS/PNSR
                if (!opts.Enabled || string.IsNullOrWhiteSpace(user.Correo)) continue;

                var model = new MvcsAsignacionProyectosEmailModel(
                    NombreDestinatario: user.NombreCompleto,
                    CargoDestinatario: user.Cargo,
                    AsignadoPor: actorName,
                    FechaAsignacion: today,
                    Motivo: motivo,
                    Proyectos: items,
                    FrontendBaseUrl: opts.FrontendBaseUrl,
                    LogoUrl: opts.LogoUrl);

                var (subject, html, plain) = emailTemplateBuilder.BuildAsignacionProyectos(model);
                var result = await emailSender.SendAsync(
                    new EmailMessage(user.Correo, user.NombreCompleto, subject, html, plain),
                    ct);

                if (result.Success)
                {
                    logger.LogInformation(
                        "Correo de asignación ({Count} proyecto(s)) enviado a {Correo} vía {Mode}.",
                        items.Count, user.Correo, result.Mode);
                }
                else
                {
                    logger.LogWarning(
                        "No se pudo enviar correo de asignación a {Correo}: {Error}",
                        user.Correo, result.ErrorMessage);
                }
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error no bloqueante al notificar asignaciones por correo/in-app.");
        }
    }

    private void AddAuditEvent(
        string esquema,
        string entidad,
        string entidadId,
        string accion,
        string? antesJson,
        string? despuesJson)
    {
        db.EventosAuditoria.Add(new EventoAuditoria
        {
            CorrelacionId = currentUser.CorrelationId == Guid.Empty ? Guid.NewGuid() : currentUser.CorrelationId,
            UsuarioId = currentUser.UsuarioId,
            UsuarioCorreo = currentUser.Correo,
            IpOrigen = currentUser.IpOrigen,
            AgenteNavegador = currentUser.AgenteNavegador,
            EsquemaEntidad = esquema,
            NombreEntidad = entidad,
            EntidadId = entidadId.Length > 80 ? entidadId[..80] : entidadId,
            Accion = accion,
            ValoresAntesJson = antesJson,
            ValoresDespuesJson = despuesJson,
            FechaCreacion = timeProvider.GetUtcNow()
        });
    }
}
