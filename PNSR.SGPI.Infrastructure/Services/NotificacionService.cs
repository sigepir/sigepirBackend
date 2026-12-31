using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.Persistence;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Infrastructure.Services;

/// <summary>
/// Servicio de notificaciones in-app y por correo electrónico institucional (línea gráfica MVCS/PNSR)
/// respaldado por [App].[Notificaciones], [App].[NotificacionLecturas] y [App].[Alertas].
/// </summary>
public sealed class NotificacionService(
    ApplicationDbContext db,
    ICurrentUserService currentUser,
    IParameterCache parameterCache,
    IEmailSender emailSender,
    IMvcsEmailTemplateBuilder templateBuilder,
    IOptions<EmailOptions> emailOptionsAccessor,
    TimeProvider timeProvider,
    ILogger<NotificacionService> logger) : INotificacionService
{
    public async Task<NotificacionesBandejaResponse> GetMisNotificacionesAsync(
        bool soloNoLeidas = false,
        string? canal = null,
        int limit = 50,
        CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId
            ?? throw new DomainRuleException("USUARIO_NO_AUTENTICADO", "No se pudo identificar al usuario autenticado.");

        var maxRows = Math.Clamp(limit, 1, 200);

        var query = db.Notificaciones.AsNoTracking()
            .Include(n => n.Alerta!).ThenInclude(a => a.TipoAlerta)
            .Include(n => n.Alerta!).ThenInclude(a => a.ProyectoGestion)
            .Where(n => n.UsuarioId == userId);

        if (!string.IsNullOrWhiteSpace(canal))
        {
            var canalUpper = canal.Trim().ToUpperInvariant();
            query = query.Where(n => n.Canal == canalUpper);
        }

        var notificaciones = await query
            .OrderByDescending(n => n.FechaEnvio)
            .Take(maxRows * 2)
            .ToListAsync(ct);

        var notifIds = notificaciones.Select(n => n.NotificacionId).ToList();
        var lecturasMap = notifIds.Count == 0
            ? new Dictionary<long, DateTimeOffset>()
            : await db.NotificacionLecturas.AsNoTracking()
                .Where(l => l.UsuarioId == userId && notifIds.Contains(l.NotificacionId))
                .ToDictionaryAsync(l => l.NotificacionId, l => l.FechaLectura, ct);

        var items = notificaciones.Select(n =>
        {
            var leida = lecturasMap.TryGetValue(n.NotificacionId, out var fechaLectura);
            return new NotificacionDto(
                n.NotificacionId,
                n.AlertaId,
                n.Canal,
                n.Titulo,
                n.Cuerpo,
                n.FechaEnvio,
                leida,
                leida ? fechaLectura : null,
                n.Alerta?.TipoAlerta?.Codigo,
                n.Alerta?.Severidad,
                n.Alerta?.ProyectoGestion?.Cui,
                n.Alerta?.ProyectoGestion?.NombreCorto);
        }).ToList();

        var noLeidas = items.Count(i => !i.Leida);
        var filtered = soloNoLeidas
            ? items.Where(i => !i.Leida).Take(maxRows).ToList()
            : items.Take(maxRows).ToList();

        return new NotificacionesBandejaResponse(filtered.Count, noLeidas, filtered);
    }

    public async Task MarcarLeidaAsync(long notificacionId, CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId
            ?? throw new DomainRuleException("USUARIO_NO_AUTENTICADO", "No se pudo identificar al usuario autenticado.");

        var exists = await db.Notificaciones.AsNoTracking()
            .AnyAsync(n => n.NotificacionId == notificacionId && n.UsuarioId == userId, ct);
        if (!exists)
            throw new NotFoundException("Notificacion", notificacionId);

        var alreadyRead = await db.NotificacionLecturas.AsNoTracking()
            .AnyAsync(l => l.NotificacionId == notificacionId && l.UsuarioId == userId, ct);
        if (alreadyRead)
            return;

        db.NotificacionLecturas.Add(new NotificacionLectura
        {
            NotificacionId = notificacionId,
            UsuarioId = userId,
            FechaLectura = timeProvider.GetUtcNow()
        });

        await db.SaveChangesAsync(ct);
    }

    public async Task<int> MarcarTodasLeidasAsync(CancellationToken ct = default)
    {
        var userId = currentUser.UsuarioId
            ?? throw new DomainRuleException("USUARIO_NO_AUTENTICADO", "No se pudo identificar al usuario autenticado.");

        var readIds = await db.NotificacionLecturas.AsNoTracking()
            .Where(l => l.UsuarioId == userId)
            .Select(l => l.NotificacionId)
            .ToHashSetAsync(ct);

        var unreadIds = await db.Notificaciones.AsNoTracking()
            .Where(n => n.UsuarioId == userId)
            .Select(n => n.NotificacionId)
            .ToListAsync(ct);

        var pending = unreadIds.Where(id => !readIds.Contains(id)).ToList();
        if (pending.Count == 0)
            return 0;

        var now = timeProvider.GetUtcNow();
        foreach (var id in pending)
        {
            db.NotificacionLecturas.Add(new NotificacionLectura
            {
                NotificacionId = id,
                UsuarioId = userId,
                FechaLectura = now
            });
        }

        await db.SaveChangesAsync(ct);
        return pending.Count;
    }

    public async Task<DespachoAlertasResultadoDto> DespacharNotificacionesAlertasAsync(
        DespachoAlertasRequest? request = null,
        CancellationToken ct = default)
    {
        var req = request ?? new DespachoAlertasRequest();
        var opts = emailOptionsAccessor.Value;
        var now = timeProvider.GetUtcNow();
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        var alertasQuery = db.Alertas.IgnoreQueryFilters().AsNoTracking()
            .Include(a => a.TipoAlerta)
            .Include(a => a.ProyectoGestion!).ThenInclude(p => p.UnidadOrganica)
            .Where(a => a.Vigente && a.ProyectoGestion != null);

        if (req.SoloCriticas)
        {
            alertasQuery = alertasQuery.Where(a => a.Severidad == "Crítica");
        }

        var alertas = await alertasQuery.ToListAsync(ct);
        if (alertas.Count == 0)
        {
            return new DespachoAlertasResultadoDto(0, 0, 0, 0, 0, emailSender.ProviderMode, now,
                "No existen alertas vigentes para despachar.");
        }

        var usuarios = await db.Usuarios.IgnoreQueryFilters().AsNoTracking()
            .Include(u => u.UnidadOrganica)
            .Include(u => u.UsuarioUnidades)
            .Include(u => u.UsuarioRoles).ThenInclude(ur => ur.Rol)
            .Where(u => !u.Eliminado && u.Activo && !string.IsNullOrWhiteSpace(u.Correo))
            .ToListAsync(ct);

        if (usuarios.Count == 0)
        {
            return new DespachoAlertasResultadoDto(alertas.Count, 0, 0, 0, 0, emailSender.ProviderMode, now,
                "No existen usuarios activos con correo configurado.");
        }

        var alertaIds = alertas.Select(a => a.AlertaId).ToList();
        var yaNotificadas = await db.Notificaciones.IgnoreQueryFilters().AsNoTracking()
            .Where(n => n.AlertaId != null && alertaIds.Contains(n.AlertaId.Value))
            .Select(n => new { AlertaId = n.AlertaId!.Value, n.UsuarioId, n.Canal })
            .ToListAsync(ct);

        var sentSet = yaNotificadas
            .Select(x => (x.AlertaId, x.UsuarioId, x.Canal))
            .ToHashSet();

        var usuariosById = usuarios.ToDictionary(u => u.UsuarioId);
        var alertasPorUsuarioEmail = new Dictionary<long, List<Alerta>>();
        var inAppCreadas = 0;

        foreach (var alerta in alertas)
        {
            var destinatariosIds = ResolverDestinatariosAlerta(alerta, usuarios, usuariosById);
            foreach (var uid in destinatariosIds)
            {
                if (req.EnviarInApp && !sentSet.Contains((alerta.AlertaId, uid, "IN_APP")))
                {
                    db.Notificaciones.Add(new Notificacion
                    {
                        AlertaId = alerta.AlertaId,
                        UsuarioId = uid,
                        Canal = "IN_APP",
                        Titulo = Truncate($"[{alerta.Severidad}] {alerta.TipoAlerta?.Codigo} — CUI {alerta.ProyectoGestion?.Cui}", 200),
                        Cuerpo = Truncate($"{alerta.ProyectoGestion?.NombreCorto}: {alerta.Texto} ({alerta.Situacion})", 500),
                        FechaEnvio = now
                    });
                    sentSet.Add((alerta.AlertaId, uid, "IN_APP"));
                    inAppCreadas++;
                }

                if (req.EnviarCorreo
                    && CumpleSeveridadMinima(alerta.Severidad, req.SoloCriticas ? "Crítica" : opts.MinSeverityForImmediateEmail)
                    && !sentSet.Contains((alerta.AlertaId, uid, "EMAIL")))
                {
                    if (!alertasPorUsuarioEmail.TryGetValue(uid, out var list))
                    {
                        list = [];
                        alertasPorUsuarioEmail[uid] = list;
                    }
                    list.Add(alerta);
                }
            }
        }

        var correosEnviados = 0;
        var correosFallidos = 0;
        var maxPorCorreo = Math.Clamp(req.MaxAlertasPorCorreo > 0 ? req.MaxAlertasPorCorreo : opts.MaxAlertsPerDigestEmail, 1, 100);

        foreach (var (uid, userAlertas) in alertasPorUsuarioEmail)
        {
            if (!usuariosById.TryGetValue(uid, out var usuario)) continue;

            var ordered = OrdenarAlertas(userAlertas).ToList();
            var items = ordered.Take(maxPorCorreo).Select(ToCorreoItem).ToList();

            (string subject, string htmlBody, string plainBody) rendered;
            if (items.Count == 1 && items[0].Severidad == "Crítica")
            {
                rendered = templateBuilder.BuildAlertaInmediata(new MvcsAlertaInmediataEmailModel(
                    usuario.NombreCompleto,
                    usuario.Cargo,
                    fechaCorte,
                    items[0],
                    opts.FrontendBaseUrl,
                    opts.LogoUrl,
                    EsCorreoPrueba: false));
            }
            else
            {
                rendered = templateBuilder.BuildResumenAlertas(new MvcsResumenAlertasEmailModel(
                    usuario.NombreCompleto,
                    usuario.Cargo,
                    usuario.UnidadOrganica?.Nombre ?? "Cartera PNSR",
                    fechaCorte,
                    ordered.Count,
                    ordered.Count(a => a.Severidad == "Crítica"),
                    ordered.Count(a => a.Severidad == "Alta"),
                    ordered.Count(a => a.Severidad == "Media"),
                    items,
                    opts.FrontendBaseUrl,
                    opts.LogoUrl,
                    EsCorreoPrueba: false));
            }

            var sendRes = await emailSender.SendAsync(new EmailMessage(
                usuario.Correo,
                usuario.NombreCompleto,
                rendered.subject,
                rendered.htmlBody,
                rendered.plainBody), ct);

            if (sendRes.Success)
            {
                correosEnviados++;
                foreach (var a in ordered)
                {
                    if (sentSet.Contains((a.AlertaId, uid, "EMAIL"))) continue;
                    db.Notificaciones.Add(new Notificacion
                    {
                        AlertaId = a.AlertaId,
                        UsuarioId = uid,
                        Canal = "EMAIL",
                        Titulo = Truncate(rendered.subject, 200),
                        Cuerpo = Truncate($"[{a.Severidad}] CUI {a.ProyectoGestion?.Cui}: {a.Situacion}", 500),
                        FechaEnvio = now
                    });
                    sentSet.Add((a.AlertaId, uid, "EMAIL"));
                }
            }
            else
            {
                correosFallidos++;
                logger.LogWarning("No se pudo enviar correo de alertas a {Correo}: {Error}", usuario.Correo, sendRes.ErrorMessage);
            }
        }

        if (inAppCreadas > 0 || correosEnviados > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        var detalle = $"Despacho completado ({emailSender.ProviderMode}): {inAppCreadas} notificaciones in-app creadas, {correosEnviados} correo(s) enviados, {correosFallidos} fallido(s).";
        logger.LogInformation(detalle);

        return new DespachoAlertasResultadoDto(
            alertas.Count,
            inAppCreadas,
            correosEnviados,
            correosFallidos,
            alertasPorUsuarioEmail.Count,
            emailSender.ProviderMode,
            now,
            detalle);
    }

    public async Task<CorreoEnvioResultadoDto> EnviarResumenCorreoAsync(
        EnviarResumenCorreoRequest request,
        CancellationToken ct = default)
    {
        var opts = emailOptionsAccessor.Value;
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        Usuario? usuarioActual = null;
        if (currentUser.UsuarioId.HasValue)
        {
            usuarioActual = await db.Usuarios.AsNoTracking()
                .Include(u => u.UnidadOrganica)
                .FirstOrDefaultAsync(u => u.UsuarioId == currentUser.UsuarioId.Value, ct);
        }

        var destino = !string.IsNullOrWhiteSpace(request.DestinatarioCorreo)
            ? request.DestinatarioCorreo.Trim()
            : usuarioActual?.Correo ?? currentUser.Correo;

        if (string.IsNullOrWhiteSpace(destino))
            throw new DomainRuleException("CORREO_DESTINO_REQUERIDO", "Debe indicar un correo destinatario válido.");

        var alertas = await QueryAlertasVisiblesAsync(request.SeveridadMinima, request.UnidadOrganicaCodigo, ct);
        var maxAlertas = Math.Clamp(request.MaxAlertas ?? opts.MaxAlertsPerDigestEmail, 1, 100);
        var ordered = OrdenarAlertas(alertas).ToList();

        var uoEtiqueta = !string.IsNullOrWhiteSpace(request.UnidadOrganicaCodigo)
            ? $"Unidad Orgánica {request.UnidadOrganicaCodigo.Trim().ToUpperInvariant()}"
            : (currentUser.HasGlobalScope ? "Cartera Nacional PNSR" : usuarioActual?.UnidadOrganica?.Nombre ?? "Unidad Orgánica");

        var (subject, html, plain) = templateBuilder.BuildResumenAlertas(new MvcsResumenAlertasEmailModel(
            usuarioActual?.NombreCompleto ?? "Equipo PNSR",
            usuarioActual?.Cargo ?? string.Empty,
            uoEtiqueta,
            fechaCorte,
            ordered.Count,
            ordered.Count(a => a.Severidad == "Crítica"),
            ordered.Count(a => a.Severidad == "Alta"),
            ordered.Count(a => a.Severidad == "Media"),
            ordered.Take(maxAlertas).Select(ToCorreoItem).ToList(),
            opts.FrontendBaseUrl,
            opts.LogoUrl,
            EsCorreoPrueba: false));

        var sendRes = await emailSender.SendAsync(new EmailMessage(
            destino,
            usuarioActual?.NombreCompleto ?? destino,
            subject,
            html,
            plain), ct);

        return new CorreoEnvioResultadoDto(
            sendRes.Success,
            sendRes.Mode,
            destino,
            subject,
            sendRes.PreviewFilePath,
            sendRes.Success
                ? $"Resumen de {ordered.Count} alerta(s) procesado en modo {sendRes.Mode}."
                : sendRes.ErrorMessage ?? "Error al enviar el correo.");
    }

    public async Task<CorreoEnvioResultadoDto> EnviarCorreoPruebaAsync(
        EnviarCorreoPruebaRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.DestinatarioCorreo))
            throw new DomainRuleException("CORREO_DESTINO_REQUERIDO", "Debe especificar el correo destinatario para la prueba.");

        var opts = emailOptionsAccessor.Value;
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);
        var nombre = string.IsNullOrWhiteSpace(request.NombreDestinatario)
            ? "Especialista PNSR"
            : request.NombreDestinatario.Trim();

        var esInmediata = string.Equals(request.TipoPlantilla, "inmediata", StringComparison.OrdinalIgnoreCase);
        var sampleAlertas = BuildSampleAlerts(fechaCorte);

        var (subject, html, plain) = esInmediata
            ? templateBuilder.BuildAlertaInmediata(new MvcsAlertaInmediataEmailModel(
                nombre,
                "Coordinador de Seguimiento de Inversiones",
                fechaCorte,
                sampleAlertas[0],
                opts.FrontendBaseUrl,
                opts.LogoUrl,
                EsCorreoPrueba: true))
            : templateBuilder.BuildResumenAlertas(new MvcsResumenAlertasEmailModel(
                nombre,
                "Coordinador de Seguimiento de Inversiones",
                "Unidad Técnica de Proyectos (UTP) — Cartera Activa PNSR",
                fechaCorte,
                sampleAlertas.Count,
                sampleAlertas.Count(x => x.Severidad == "Crítica"),
                sampleAlertas.Count(x => x.Severidad == "Alta"),
                sampleAlertas.Count(x => x.Severidad == "Media"),
                sampleAlertas,
                opts.FrontendBaseUrl,
                opts.LogoUrl,
                EsCorreoPrueba: true));

        var sendRes = await emailSender.SendAsync(new EmailMessage(
            request.DestinatarioCorreo.Trim(),
            nombre,
            subject,
            html,
            plain), ct);

        return new CorreoEnvioResultadoDto(
            sendRes.Success,
            sendRes.Mode,
            request.DestinatarioCorreo.Trim(),
            subject,
            sendRes.PreviewFilePath,
            sendRes.Success
                ? $"Correo de prueba ({(esInmediata ? "alerta inmediata" : "resumen")}) procesado en modo {sendRes.Mode}."
                : sendRes.ErrorMessage ?? "Error al enviar correo de prueba.");
    }

    public async Task<string> PrevisualizarPlantillaHtmlAsync(
        string tipo = "resumen",
        string? severidadMinima = null,
        CancellationToken ct = default)
    {
        var opts = emailOptionsAccessor.Value;
        var fechaCorte = await parameterCache.GetFechaCorteAsync(timeProvider, ct);

        var alertasReales = await QueryAlertasVisiblesAsync(severidadMinima, null, ct);
        var items = alertasReales.Count > 0
            ? OrdenarAlertas(alertasReales).Take(10).Select(ToCorreoItem).ToList()
            : BuildSampleAlerts(fechaCorte);

        var esMuestra = alertasReales.Count == 0;
        var esInmediata = string.Equals(tipo, "inmediata", StringComparison.OrdinalIgnoreCase);

        if (esInmediata)
        {
            var (_, html, _) = templateBuilder.BuildAlertaInmediata(new MvcsAlertaInmediataEmailModel(
                "Especialista de Seguimiento",
                "Unidad Técnica de Proyectos — PNSR",
                fechaCorte,
                items[0],
                opts.FrontendBaseUrl,
                opts.LogoUrl,
                EsCorreoPrueba: esMuestra));
            return html;
        }

        var (_, resumenHtml, _) = templateBuilder.BuildResumenAlertas(new MvcsResumenAlertasEmailModel(
            "Especialista de Seguimiento",
            "Unidad Técnica de Proyectos — PNSR",
            "Cartera Activa PNSR — MVCS",
            fechaCorte,
            alertasReales.Count > 0 ? alertasReales.Count : items.Count,
            alertasReales.Count > 0 ? alertasReales.Count(a => a.Severidad == "Crítica") : items.Count(x => x.Severidad == "Crítica"),
            alertasReales.Count > 0 ? alertasReales.Count(a => a.Severidad == "Alta") : items.Count(x => x.Severidad == "Alta"),
            alertasReales.Count > 0 ? alertasReales.Count(a => a.Severidad == "Media") : items.Count(x => x.Severidad == "Media"),
            items,
            opts.FrontendBaseUrl,
            opts.LogoUrl,
            EsCorreoPrueba: esMuestra));

        return resumenHtml;
    }

    private async Task<List<Alerta>> QueryAlertasVisiblesAsync(string? severidadMinima, string? uoCodigo, CancellationToken ct)
    {
        var query = db.Alertas.AsNoTracking()
            .Include(a => a.TipoAlerta)
            .Include(a => a.ProyectoGestion!).ThenInclude(p => p.UnidadOrganica)
            .Where(a => a.Vigente && a.ProyectoGestion != null);

        if (!currentUser.HasGlobalScope)
        {
            if (currentUser.AllowedUnitIds.Count == 0)
                return [];

            query = query.Where(a => currentUser.AllowedUnitIds.Contains(a.ProyectoGestion!.UnidadOrganicaId));
        }

        if (!string.IsNullOrWhiteSpace(uoCodigo))
        {
            var code = uoCodigo.Trim().ToUpperInvariant();
            query = query.Where(a => a.ProyectoGestion!.UnidadOrganica != null
                && a.ProyectoGestion.UnidadOrganica.Codigo.ToUpper() == code);
        }

        var all = await query.ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(severidadMinima))
        {
            all = all.Where(a => CumpleSeveridadMinima(a.Severidad, severidadMinima)).ToList();
        }

        return all;
    }

    private static HashSet<long> ResolverDestinatariosAlerta(
        Alerta alerta,
        IReadOnlyList<Usuario> usuarios,
        IReadOnlyDictionary<long, Usuario> usuariosById)
    {
        var result = new HashSet<long>();
        var pg = alerta.ProyectoGestion;
        if (pg is null) return result;

        // 1. Responsable asignado directamente al proyecto
        if (pg.UsuarioIdResponsable.HasValue && usuariosById.ContainsKey(pg.UsuarioIdResponsable.Value))
        {
            result.Add(pg.UsuarioIdResponsable.Value);
        }

        // 2. Validadores / coordinadores de la Unidad Orgánica del proyecto
        foreach (var u in usuarios)
        {
            var esValidadorUo = u.UsuarioUnidades.Any(uu =>
                !uu.Eliminado && uu.Activo
                && uu.UnidadOrganicaId == pg.UnidadOrganicaId
                && (uu.PuedeValidar || u.EsValidador));

            if (esValidadorUo)
            {
                result.Add(u.UsuarioId);
            }

            // 3. Para alertas Críticas: incluir también dirección/alcance GLOBAL (TODO)
            if (alerta.Severidad == "Crítica")
            {
                var esGlobal = u.UsuarioUnidades.Any(uu => !uu.Eliminado && uu.Activo
                        && (string.Equals(uu.Alcance, "TODO", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(uu.Alcance, "GLOBAL", StringComparison.OrdinalIgnoreCase)))
                    || u.UsuarioRoles.Any(ur => !ur.Eliminado && ur.Activo
                        && (string.Equals(ur.Rol?.AlcanceDefecto, "TODO", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(ur.Rol?.AlcanceDefecto, "GLOBAL", StringComparison.OrdinalIgnoreCase)));
                if (esGlobal)
                {
                    result.Add(u.UsuarioId);
                }
            }
        }

        return result;
    }

    private static IEnumerable<Alerta> OrdenarAlertas(IEnumerable<Alerta> alertas) =>
        alertas
            .OrderBy(a => SeveridadRank(a.Severidad))
            .ThenBy(a => a.FechaReferencia ?? DateOnly.MaxValue)
            .ThenBy(a => a.TipoAlerta?.Codigo);

    private static int SeveridadRank(string? severidad) => severidad switch
    {
        "Crítica" => 0,
        "Alta" => 1,
        _ => 2
    };

    private static bool CumpleSeveridadMinima(string severidad, string? minima)
    {
        if (string.IsNullOrWhiteSpace(minima)) return true;
        var normMin = minima.Trim().ToUpperInvariant() switch
        {
            "CRITICA" or "CRÍTICA" => 0,
            "ALTA" => 1,
            _ => 2
        };
        return SeveridadRank(severidad) <= normMin;
    }

    private static MvcsAlertaCorreoItem ToCorreoItem(Alerta a) => new(
        a.TipoAlerta?.Codigo ?? "A00",
        a.TipoAlerta?.Titulo ?? "Alerta de seguimiento",
        a.Severidad,
        a.ProyectoGestion?.Cui ?? string.Empty,
        a.ProyectoGestion?.NombreCorto ?? a.ProyectoGestion?.Cui ?? "Proyecto sin nombre",
        a.ProyectoGestion?.UnidadOrganica?.Codigo ?? "PNSR",
        a.Texto,
        a.Situacion,
        a.FechaReferencia);

    private static List<MvcsAlertaCorreoItem> BuildSampleAlerts(DateOnly fechaCorte) =>
    [
        new(
            "A04",
            "Riesgo alto no mitigable sin plan de contingencia aprobado",
            "Crítica",
            "2410777",
            "Mejoramiento del Sistema de Agua Potable y Saneamiento Rural — Palma Derecha",
            "UTP",
            "El riesgo R-26-004 (puntaje 0.320) está clasificado como no mitigable y permanece activo sin validación de jefatura.",
            "Requiere escalamiento inmediato a Dirección Ejecutiva",
            fechaCorte.AddDays(3)),
        new(
            "A01",
            "Hito contractual vencido",
            "Alta",
            "2389451",
            "Instalación de Servicios de Agua Potable y UBS en 4 Comunidades — Cajamarca",
            "PIASAR",
            "El hito H4 (Término de obra programado) excedió la fecha contractual vigente sin adenda registrada.",
            "Vencido hace 12 días calendario",
            fechaCorte.AddDays(-12)),
        new(
            "A18",
            "Brecha entre avance físico SSP y captura semanal",
            "Media",
            "2456120",
            "Ampliación del Sistema de Agua Potable — Comunidad Nativa San Juan",
            "AMAZONIA_RURAL",
            "Se detectó una diferencia de 8.4 puntos porcentuales entre el avance reportado en SSP y la ficha semanal.",
            "Pendiente de conciliación de fuente",
            fechaCorte)
    ];

    private static string Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLength) return value ?? string.Empty;
        return value[..(maxLength - 1)] + "…";
    }
}
