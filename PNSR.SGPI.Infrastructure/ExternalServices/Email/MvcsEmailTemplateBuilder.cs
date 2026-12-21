using System.Net;
using System.Text;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Infrastructure.ExternalServices.Email;

/// <summary>
/// Generador de plantillas HTML y texto plano con línea gráfica oficial del
/// Ministerio de Vivienda, Construcción y Saneamiento (MVCS) — Programa Nacional de Saneamiento Rural (PNSR).
/// Diseñado con tablas y estilos inline para máxima compatibilidad en Outlook Desktop, OWA, Gmail y móviles.
/// </summary>
public sealed class MvcsEmailTemplateBuilder : IMvcsEmailTemplateBuilder
{
    // Paleta oficial MVCS / PNSR alineada con visor_pnsr/src/styles.css
    private const string RojoNacional = "#DF1021";
    private const string RojoNacionalDark = "#B80C1A";
    private const string AzulInstitucional = "#0B6AC2";
    private const string AzulInstitucionalDark = "#084F91";
    private const string AzulSoft = "#E8F2FC";
    private const string GrisEstructura = "#2B3341";
    private const string GrisSecundario = "#5A6577";
    private const string GrisBorde = "#DCE4EE";
    private const string FondoExterno = "#F3F6FA";
    private const string FondoSutil = "#F7F9FC";
    private const string Blanco = "#FFFFFF";

    public (string Subject, string HtmlBody, string PlainTextBody) BuildResumenAlertas(MvcsResumenAlertasEmailModel model)
    {
        var prefijoPrueba = model.EsCorreoPrueba ? "[PRUEBA] " : string.Empty;
        var subject = $"{prefijoPrueba}[MVCS · PNSR] Resumen de Alertas SIGEPIR — {model.Criticas} crítica(s), {model.TotalAlertas} total (Corte {model.FechaCorte:dd/MM/yyyy})";

        var baseUrl = NormalizeBaseUrl(model.FrontendBaseUrl);
        var alertasUrl = $"{baseUrl}/seguimiento/alertas";
        var preheader = $"Resumen ejecutivo de alertas SIGEPIR al {model.FechaCorte:dd/MM/yyyy}: {model.Criticas} críticas, {model.Altas} altas y {model.Medias} medias.";

        var bodyContent = new StringBuilder();

        if (model.EsCorreoPrueba)
        {
            bodyContent.Append(BuildTestBannerHtml());
        }

        // Saludo y contexto
        bodyContent.Append($"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:20px;">
              <tr>
                <td style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:15px;line-height:1.55;color:{GrisEstructura};">
                  <p style="margin:0 0 8px 0;">Estimado/a <strong>{Enc(model.NombreDestinatario)}</strong>{(string.IsNullOrWhiteSpace(model.CargoDestinatario) ? string.Empty : $" <span style=\"color:{GrisSecundario};font-size:13px;\">({Enc(model.CargoDestinatario)})</span>")},</p>
                  <p style="margin:0;color:{GrisSecundario};font-size:14px;">
                    Le remitimos el resumen de alertas vigentes detectadas por el <strong>Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos (SIGEPIR)</strong> correspondiente a <strong>{Enc(model.UnidadOrganicaEtiqueta)}</strong> con fecha de corte <strong>{model.FechaCorte:dd/MM/yyyy}</strong>.
                  </p>
                </td>
              </tr>
            </table>
            """);

        // Tira de KPIs (4 columnas)
        bodyContent.Append($"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:22px;border-collapse:separate;border-spacing:8px 0;">
              <tr>
                {BuildKpiCard("TOTAL VIGENTES", model.TotalAlertas.ToString(), AzulInstitucionalDark, AzulSoft)}
                {BuildKpiCard("CRÍTICAS", model.Criticas.ToString(), "#7A0712", "#FDECEC")}
                {BuildKpiCard("ALTAS", model.Altas.ToString(), "#9A4A00", "#FEF3E6")}
                {BuildKpiCard("MEDIAS", model.Medias.ToString(), AzulInstitucional, AzulSoft)}
              </tr>
            </table>
            """);

        // Tabla de alertas priorizadas
        if (model.Alertas.Count == 0)
        {
            bodyContent.Append($"""
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{FondoSutil};border:1px solid {GrisBorde};border-radius:6px;margin-bottom:22px;">
                  <tr>
                    <td style="padding:20px;text-align:center;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:14px;color:{GrisSecundario};">
                      No se registran alertas pendientes para los criterios seleccionados al corte <strong>{model.FechaCorte:dd/MM/yyyy}</strong>.
                    </td>
                  </tr>
                </table>
                """);
        }
        else
        {
            var notaLimite = model.TotalAlertas > model.Alertas.Count
                ? $"Mostrando las {model.Alertas.Count} alertas más prioritarias de un total de {model.TotalAlertas}."
                : $"Detalle de {model.Alertas.Count} alerta(s) priorizada(s) por severidad.";

            bodyContent.Append($"""
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:8px;">
                  <tr>
                    <td style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:13px;font-weight:700;text-transform:uppercase;letter-spacing:0.6px;color:{AzulInstitucionalDark};padding-bottom:4px;">
                      Detalle de alertas prioritarias
                    </td>
                    <td align="right" style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12px;color:{GrisSecundario};padding-bottom:4px;">
                      {Enc(notaLimite)}
                    </td>
                  </tr>
                </table>

                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="border:1px solid {GrisBorde};border-collapse:collapse;margin-bottom:22px;border-radius:6px;overflow:hidden;">
                  <thead>
                    <tr style="background-color:{AzulInstitucionalDark};">
                      <th align="left" style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};width:92px;">Severidad</th>
                      <th align="left" style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};width:155px;">Proyecto / CUI</th>
                      <th align="left" style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};">Alerta y situación</th>
                      <th align="center" style="padding:10px 10px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};width:78px;">Acción</th>
                    </tr>
                  </thead>
                  <tbody>
                """);

            for (var i = 0; i < model.Alertas.Count; i++)
            {
                var item = model.Alertas[i];
                var rowBg = i % 2 == 0 ? Blanco : FondoSutil;
                var proyectoUrl = $"{baseUrl}/seguimiento/cartera?cui={Uri.EscapeDataString(item.Cui)}";
                var fechaRefHtml = item.FechaReferencia.HasValue
                    ? $"<div style=\"margin-top:4px;font-size:11px;color:{GrisSecundario};\">Ref.: <strong>{item.FechaReferencia.Value:dd/MM/yyyy}</strong></div>"
                    : string.Empty;

                bodyContent.Append($"""
                    <tr style="background-color:{rowBg};border-top:1px solid {GrisBorde};">
                      <td valign="top" style="padding:11px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
                        {BuildSeverityBadge(item.Severidad)}
                        <div style="margin-top:5px;font-size:11px;font-weight:700;color:{GrisSecundario};">{Enc(item.Codigo)}</div>
                      </td>
                      <td valign="top" style="padding:11px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
                        <div style="font-size:12px;font-weight:700;color:{AzulInstitucionalDark};">CUI {Enc(item.Cui)}</div>
                        <div style="font-size:12px;color:{GrisEstructura};line-height:1.35;margin-top:2px;">{Enc(Truncate(item.ProyectoCorto, 58))}</div>
                        <div style="font-size:11px;color:{GrisSecundario};margin-top:3px;">UO: {Enc(item.UnidadOrganica)}</div>
                      </td>
                      <td valign="top" style="padding:11px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
                        <div style="font-size:13px;font-weight:600;color:{GrisEstructura};line-height:1.35;">{Enc(item.Titulo)}</div>
                        <div style="font-size:12px;color:{GrisSecundario};line-height:1.4;margin-top:3px;">{Enc(item.Texto)}</div>
                        <div style="font-size:11px;color:{GrisEstructura};margin-top:4px;"><strong>Situación:</strong> {Enc(item.Situacion)}</div>
                        {fechaRefHtml}
                      </td>
                      <td valign="middle" align="center" style="padding:11px 10px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
                        <a href="{Enc(proyectoUrl)}" target="_blank" style="display:inline-block;padding:6px 10px;background-color:{AzulSoft};color:{AzulInstitucionalDark};border:1px solid #B6D6F6;border-radius:4px;font-size:11px;font-weight:700;text-decoration:none;white-space:nowrap;">
                          Ver CUI
                        </a>
                      </td>
                    </tr>
                    """);
            }

            bodyContent.Append("""
                  </tbody>
                </table>
                """);
        }

        // Botón CTA principal
        bodyContent.Append(BuildPrimaryCtaButton("Abrir bandeja de alertas en SIGEPIR", alertasUrl));

        var html = WrapInMvcsShell(
            preheader: preheader,
            badgeText: "RESUMEN DE ALERTAS",
            title: "Reporte Ejecutivo de Alertas Vigentes",
            subtitle: $"Fecha de corte: {model.FechaCorte:dd/MM/yyyy} · {model.UnidadOrganicaEtiqueta}",
            logoUrl: model.LogoUrl,
            innerHtml: bodyContent.ToString(),
            frontendBaseUrl: baseUrl);

        // Versión texto plano
        var plain = new StringBuilder();
        plain.AppendLine("MINISTERIO DE VIVIENDA, CONSTRUCCIÓN Y SANEAMIENTO");
        plain.AppendLine("PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR) — SIGEPIR");
        plain.AppendLine(new string('=', 64));
        if (model.EsCorreoPrueba) plain.AppendLine("*** CORREO DE PRUEBA DEL SISTEMA DE NOTIFICACIONES ***");
        plain.AppendLine($"Estimado/a {model.NombreDestinatario},");
        plain.AppendLine($"Resumen de alertas vigentes ({model.UnidadOrganicaEtiqueta}) al corte {model.FechaCorte:dd/MM/yyyy}:");
        plain.AppendLine($"- Total: {model.TotalAlertas} | Críticas: {model.Criticas} | Altas: {model.Altas} | Medias: {model.Medias}");
        plain.AppendLine();
        foreach (var item in model.Alertas)
        {
            plain.AppendLine($"[{item.Severidad.ToUpperInvariant()}] ({item.Codigo}) CUI {item.Cui} — {item.ProyectoCorto} ({item.UnidadOrganica})");
            plain.AppendLine($"  {item.Titulo}: {item.Texto}");
            plain.AppendLine($"  Situación: {item.Situacion}{(item.FechaReferencia.HasValue ? $" | Ref.: {item.FechaReferencia.Value:dd/MM/yyyy}" : string.Empty)}");
            plain.AppendLine($"  Enlace: {baseUrl}/seguimiento/cartera?cui={item.Cui}");
            plain.AppendLine();
        }
        plain.AppendLine($"Bandeja completa: {alertasUrl}");
        plain.AppendLine("Correo automático institucional — No responder a esta dirección.");

        return (subject, html, plain.ToString());
    }

    public (string Subject, string HtmlBody, string PlainTextBody) BuildAlertaInmediata(MvcsAlertaInmediataEmailModel model)
    {
        var a = model.Alerta;
        var prefijoPrueba = model.EsCorreoPrueba ? "[PRUEBA] " : string.Empty;
        var subject = $"{prefijoPrueba}[MVCS · PNSR] Alerta {a.Severidad} ({a.Codigo}) — CUI {a.Cui}: {Truncate(a.ProyectoCorto, 65)}";

        var baseUrl = NormalizeBaseUrl(model.FrontendBaseUrl);
        var proyectoUrl = $"{baseUrl}/seguimiento/cartera?cui={Uri.EscapeDataString(a.Cui)}";
        var alertasUrl = $"{baseUrl}/seguimiento/alertas";
        var preheader = $"Alerta {a.Severidad} ({a.Codigo}) en CUI {a.Cui} ({a.ProyectoCorto}): {a.Situacion}";

        var bodyContent = new StringBuilder();

        if (model.EsCorreoPrueba)
        {
            bodyContent.Append(BuildTestBannerHtml());
        }

        bodyContent.Append($"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:18px;">
              <tr>
                <td style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:15px;line-height:1.55;color:{GrisEstructura};">
                  <p style="margin:0 0 8px 0;">Estimado/a <strong>{Enc(model.NombreDestinatario)}</strong>{(string.IsNullOrWhiteSpace(model.CargoDestinatario) ? string.Empty : $" <span style=\"color:{GrisSecundario};font-size:13px;\">({Enc(model.CargoDestinatario)})</span>")},</p>
                  <p style="margin:0;color:{GrisSecundario};font-size:14px;">
                    Se ha detectado una alerta que requiere atención prioritaria en la cartera de inversiones del <strong>PNSR</strong>:
                  </p>
                </td>
              </tr>
            </table>

            <!-- Tarjeta principal de alerta -->
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{Blanco};border:1px solid {GrisBorde};border-left:5px solid {RojoNacional};border-radius:6px;margin-bottom:22px;">
              <tr>
                <td style="padding:18px 20px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:12px;">
                    <tr>
                      <td>{BuildSeverityBadge(a.Severidad)} &nbsp;<span style="font-size:12px;font-weight:700;color:{GrisSecundario};">Regla {Enc(a.Codigo)}</span></td>
                      <td align="right" style="font-size:12px;color:{GrisSecundario};">Unidad Orgánica: <strong style="color:{GrisEstructura};">{Enc(a.UnidadOrganica)}</strong></td>
                    </tr>
                  </table>

                  <div style="font-size:17px;font-weight:700;color:{GrisEstructura};line-height:1.35;margin-bottom:8px;">
                    {Enc(a.Titulo)}
                  </div>
                  <div style="font-size:14px;color:{GrisSecundario};line-height:1.5;margin-bottom:16px;">
                    {Enc(a.Texto)}
                  </div>

                  <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{FondoSutil};border:1px solid {GrisBorde};border-radius:5px;">
                    <tr>
                      <td style="padding:12px 14px;">
                        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="font-size:13px;color:{GrisEstructura};">
                          <tr>
                            <td style="padding:4px 0;width:150px;color:{GrisSecundario};font-weight:600;">Proyecto (CUI):</td>
                            <td style="padding:4px 0;"><strong>{Enc(a.Cui)}</strong> — {Enc(a.ProyectoCorto)}</td>
                          </tr>
                          <tr>
                            <td style="padding:4px 0;color:{GrisSecundario};font-weight:600;">Situación actual:</td>
                            <td style="padding:4px 0;color:#7A0712;font-weight:600;">{Enc(a.Situacion)}</td>
                          </tr>
                          <tr>
                            <td style="padding:4px 0;color:{GrisSecundario};font-weight:600;">Fecha de referencia:</td>
                            <td style="padding:4px 0;">{(a.FechaReferencia.HasValue ? a.FechaReferencia.Value.ToString("dd/MM/yyyy") : "No especificada")}</td>
                          </tr>
                          <tr>
                            <td style="padding:4px 0;color:{GrisSecundario};font-weight:600;">Fecha de corte:</td>
                            <td style="padding:4px 0;">{model.FechaCorte:dd/MM/yyyy}</td>
                          </tr>
                        </table>
                      </td>
                    </tr>
                  </table>
                </td>
              </tr>
            </table>
            """);

        // Botones de acción (Ver proyecto + Bandeja de alertas)
        bodyContent.Append($"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:8px;">
              <tr>
                <td align="center" style="padding:4px 0;">
                  <a href="{Enc(proyectoUrl)}" target="_blank" style="display:inline-block;padding:12px 24px;background-color:{AzulInstitucional};color:{Blanco};font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:14px;font-weight:700;text-decoration:none;border-radius:6px;margin:0 6px 8px 6px;">
                    Revisar proyecto CUI {Enc(a.Cui)} &rarr;
                  </a>
                  <a href="{Enc(alertasUrl)}" target="_blank" style="display:inline-block;padding:11px 20px;background-color:{Blanco};color:{AzulInstitucionalDark};border:1px solid {AzulInstitucional};font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:14px;font-weight:600;text-decoration:none;border-radius:6px;margin:0 6px 8px 6px;">
                    Ver todas las alertas
                  </a>
                </td>
              </tr>
            </table>
            """);

        var html = WrapInMvcsShell(
            preheader: preheader,
            badgeText: $"ALERTA {a.Severidad.ToUpperInvariant()}",
            title: $"Notificación de Alerta — CUI {a.Cui}",
            subtitle: $"Regla {a.Codigo} · Corte {model.FechaCorte:dd/MM/yyyy}",
            logoUrl: model.LogoUrl,
            innerHtml: bodyContent.ToString(),
            frontendBaseUrl: baseUrl);

        var plain = new StringBuilder();
        plain.AppendLine("MINISTERIO DE VIVIENDA, CONSTRUCCIÓN Y SANEAMIENTO");
        plain.AppendLine("PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR) — SIGEPIR");
        plain.AppendLine(new string('=', 64));
        if (model.EsCorreoPrueba) plain.AppendLine("*** CORREO DE PRUEBA DEL SISTEMA DE NOTIFICACIONES ***");
        plain.AppendLine($"Estimado/a {model.NombreDestinatario},");
        plain.AppendLine();
        plain.AppendLine($"ALERTA {a.Severidad.ToUpperInvariant()} ({a.Codigo}): {a.Titulo}");
        plain.AppendLine($"Proyecto: CUI {a.Cui} — {a.ProyectoCorto} (UO: {a.UnidadOrganica})");
        plain.AppendLine($"Detalle: {a.Texto}");
        plain.AppendLine($"Situación: {a.Situacion}");
        if (a.FechaReferencia.HasValue) plain.AppendLine($"Fecha referencia: {a.FechaReferencia.Value:dd/MM/yyyy}");
        plain.AppendLine($"Fecha corte: {model.FechaCorte:dd/MM/yyyy}");
        plain.AppendLine();
        plain.AppendLine($"Ver proyecto: {proyectoUrl}");
        plain.AppendLine($"Bandeja de alertas: {alertasUrl}");
        plain.AppendLine("Correo automático institucional — No responder a esta dirección.");

        return (subject, html, plain.ToString());
    }

    public (string Subject, string HtmlBody, string PlainTextBody) BuildAsignacionProyectos(MvcsAsignacionProyectosEmailModel model)
    {
        var count = model.Proyectos.Count;
        var subject = count == 1
            ? $"[MVCS · PNSR] Asignación de proyecto CUI {model.Proyectos[0].Cui} ({model.Proyectos[0].RolAsignado}) — SIGEPIR"
            : $"[MVCS · PNSR] Se le han asignado {count} proyectos en SIGEPIR";

        var baseUrl = NormalizeBaseUrl(model.FrontendBaseUrl);
        var soloValidador = model.Proyectos.All(p => string.Equals(p.RolAsignado, "Validador", StringComparison.OrdinalIgnoreCase));
        var ctaUrl = soloValidador ? $"{baseUrl}/seguimiento/validar" : $"{baseUrl}/seguimiento/registro-semanal";
        var ctaLabel = soloValidador ? "Ir a Validar avance" : "Ir a Registro semanal";
        var preheader = count == 1
            ? $"Se le asignó el proyecto CUI {model.Proyectos[0].Cui} como {model.Proyectos[0].RolAsignado} en SIGEPIR."
            : $"Se le asignaron {count} proyectos en SIGEPIR ({model.FechaAsignacion:dd/MM/yyyy}).";

        var body = new StringBuilder();
        body.Append($"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:18px;">
              <tr>
                <td style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:15px;line-height:1.55;color:{GrisEstructura};">
                  <p style="margin:0 0 8px 0;">Estimado/a <strong>{Enc(model.NombreDestinatario)}</strong>{(string.IsNullOrWhiteSpace(model.CargoDestinatario) ? string.Empty : $" <span style=\"color:{GrisSecundario};font-size:13px;\">({Enc(model.CargoDestinatario)})</span>")},</p>
                  <p style="margin:0;color:{GrisSecundario};font-size:14px;">
                    <strong>{Enc(model.AsignadoPor)}</strong> le ha asignado {(count == 1 ? "el siguiente proyecto" : $"los siguientes <strong>{count} proyectos</strong>")} en el <strong>Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos (SIGEPIR)</strong> con fecha <strong>{model.FechaAsignacion:dd/MM/yyyy}</strong>.
                  </p>
                </td>
              </tr>
            </table>
            """);

        if (!string.IsNullOrWhiteSpace(model.Motivo))
        {
            body.Append($"""
                <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{FondoSutil};border:1px solid {GrisBorde};border-left:4px solid {AzulInstitucional};border-radius:5px;margin-bottom:18px;">
                  <tr>
                    <td style="padding:10px 14px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:13px;color:{GrisEstructura};">
                      <strong>Nota / Motivo:</strong> {Enc(model.Motivo)}
                    </td>
                  </tr>
                </table>
                """);
        }

        body.Append($"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="border:1px solid {GrisBorde};border-collapse:collapse;margin-bottom:22px;border-radius:6px;overflow:hidden;">
              <thead>
                <tr style="background-color:{AzulInstitucionalDark};">
                  <th align="left" style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};width:86px;">CUI</th>
                  <th align="left" style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};">Proyecto</th>
                  <th align="left" style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};width:105px;">Rol</th>
                  <th align="center" style="padding:10px 10px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-transform:uppercase;letter-spacing:0.5px;color:{Blanco};width:78px;">Ficha</th>
                </tr>
              </thead>
              <tbody>
            """);

        var mostrados = model.Proyectos.Take(30).ToList();
        for (var i = 0; i < mostrados.Count; i++)
        {
            var p = mostrados[i];
            var rowBg = i % 2 == 0 ? Blanco : FondoSutil;
            var proyectoUrl = $"{baseUrl}/seguimiento/cartera?cui={Uri.EscapeDataString(p.Cui)}";
            var rolBg = string.Equals(p.RolAsignado, "Validador", StringComparison.OrdinalIgnoreCase) ? "#FEF3E6" : AzulSoft;
            var rolFg = string.Equals(p.RolAsignado, "Validador", StringComparison.OrdinalIgnoreCase) ? "#9A4A00" : AzulInstitucionalDark;
            body.Append($"""
                <tr style="background-color:{rowBg};border-top:1px solid {GrisBorde};">
                  <td style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12px;font-weight:700;color:{AzulInstitucionalDark};white-space:nowrap;">{Enc(p.Cui)}</td>
                  <td style="padding:10px 12px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12.5px;color:{GrisEstructura};line-height:1.4;">
                    <div>{Enc(Truncate(p.NombreProyecto, 150))}</div>
                    <div style="font-size:11px;color:{GrisSecundario};margin-top:2px;">UO: {Enc(p.UnidadOrganica)}</div>
                  </td>
                  <td style="padding:10px 12px;">
                    <span style="display:inline-block;background-color:{rolBg};color:{rolFg};border-radius:999px;padding:3px 9px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;white-space:nowrap;">{Enc(p.RolAsignado)}</span>
                  </td>
                  <td align="center" style="padding:10px 10px;">
                    <a href="{Enc(proyectoUrl)}" target="_blank" style="display:inline-block;padding:5px 10px;background-color:{AzulInstitucional};color:{Blanco};font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;text-decoration:none;border-radius:4px;">Abrir</a>
                  </td>
                </tr>
                """);
        }

        body.Append("</tbody></table>");

        if (count > mostrados.Count)
        {
            body.Append($"""
                <p style="margin:-12px 0 18px 0;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12px;color:{GrisSecundario};">
                  Y {count - mostrados.Count} proyecto(s) adicional(es) disponibles en su bandeja de SIGEPIR.
                </p>
                """);
        }

        body.Append(BuildPrimaryCtaButton(ctaLabel, ctaUrl));

        var html = WrapInMvcsShell(
            preheader: preheader,
            badgeText: "ASIGNACIÓN DE CARTERA",
            title: count == 1 ? $"Proyecto asignado · CUI {model.Proyectos[0].Cui}" : $"{count} proyectos asignados a su gestión",
            subtitle: $"Notificación oficial SIGEPIR · {model.FechaAsignacion:dd/MM/yyyy}",
            logoUrl: model.LogoUrl,
            innerHtml: body.ToString(),
            frontendBaseUrl: baseUrl);

        var plain = new StringBuilder();
        plain.AppendLine("MINISTERIO DE VIVIENDA, CONSTRUCCIÓN Y SANEAMIENTO");
        plain.AppendLine("PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR) — SIGEPIR");
        plain.AppendLine(new string('=', 64));
        plain.AppendLine($"Estimado/a {model.NombreDestinatario},");
        plain.AppendLine($"{model.AsignadoPor} le ha asignado {count} proyecto(s) el {model.FechaAsignacion:dd/MM/yyyy}:");
        if (!string.IsNullOrWhiteSpace(model.Motivo)) plain.AppendLine($"Motivo: {model.Motivo}");
        plain.AppendLine();
        foreach (var p in mostrados)
        {
            plain.AppendLine($"- CUI {p.Cui} [{p.RolAsignado}] ({p.UnidadOrganica}): {p.NombreProyecto}");
            plain.AppendLine($"  {baseUrl}/seguimiento/cartera?cui={Uri.EscapeDataString(p.Cui)}");
        }
        plain.AppendLine();
        plain.AppendLine($"Acceder a SIGEPIR: {ctaUrl}");
        plain.AppendLine("Correo automático institucional — No responder a esta dirección.");

        return (subject, html, plain.ToString());
    }

    public (string Subject, string HtmlBody, string PlainTextBody) BuildRecuperacionClave(MvcsRecuperacionClaveEmailModel model)
    {
        var subject = "[MVCS · PNSR] Código de recuperación de contraseña — SIGEPIR";
        var baseUrl = NormalizeBaseUrl(model.FrontendBaseUrl);
        var loginUrl = $"{baseUrl}/seguimiento/acceso";
        var preheader = $"Tu código de verificación SIGEPIR es {model.CodigoVerificacion} (vigente por {model.MinutosVigencia} minutos).";

        var body = new StringBuilder();
        body.Append($"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-bottom:18px;">
              <tr>
                <td style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:15px;line-height:1.55;color:{GrisEstructura};">
                  <p style="margin:0 0 8px 0;">Estimado/a <strong>{Enc(model.NombreDestinatario)}</strong>{(string.IsNullOrWhiteSpace(model.CargoDestinatario) ? string.Empty : $" <span style=\"color:{GrisSecundario};font-size:13px;\">({Enc(model.CargoDestinatario)})</span>")},</p>
                  <p style="margin:0;color:{GrisSecundario};font-size:14px;">
                    Hemos recibido una solicitud para restablecer la contraseña de acceso a tu cuenta en el <strong>Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos (SIGEPIR)</strong>.
                  </p>
                </td>
              </tr>
            </table>

            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{AzulSoft};border:1px solid #B6D6F6;border-radius:8px;margin-bottom:20px;">
              <tr>
                <td align="center" style="padding:20px 16px;">
                  <div style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;letter-spacing:1px;text-transform:uppercase;color:{AzulInstitucionalDark};margin-bottom:8px;">
                    CÓDIGO DE VERIFICACIÓN
                  </div>
                  <div style="font-family:'Consolas','Courier New',monospace;font-size:34px;font-weight:800;letter-spacing:8px;color:{AzulInstitucionalDark};line-height:1.2;">
                    {Enc(model.CodigoVerificacion)}
                  </div>
                  <div style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12px;color:{GrisSecundario};margin-top:8px;">
                    Vigente durante <strong>{model.MinutosVigencia} minutos</strong> · De un solo uso
                  </div>
                </td>
              </tr>
            </table>

            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#FFF7E6;border:1px solid #F6D58E;border-left:4px solid {RojoNacionalDark};border-radius:5px;margin-bottom:20px;">
              <tr>
                <td style="padding:10px 14px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12.5px;color:#7C4A03;line-height:1.5;">
                  <strong>Aviso de seguridad:</strong> Si no solicitaste restablecer tu contraseña, ignora este mensaje. Nunca compartas este código con terceros.
                </td>
              </tr>
            </table>
            """);

        body.Append(BuildPrimaryCtaButton("Ir a SIGEPIR para restablecer", loginUrl));

        var html = WrapInMvcsShell(
            preheader: preheader,
            badgeText: "RECUPERACIÓN DE ACCESO",
            title: "Restablecimiento de contraseña",
            subtitle: "Código de verificación temporal · SIGEPIR",
            logoUrl: model.LogoUrl,
            innerHtml: body.ToString(),
            frontendBaseUrl: baseUrl);

        var plain = new StringBuilder();
        plain.AppendLine("MINISTERIO DE VIVIENDA, CONSTRUCCIÓN Y SANEAMIENTO");
        plain.AppendLine("PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR) — SIGEPIR");
        plain.AppendLine(new string('=', 64));
        plain.AppendLine($"Estimado/a {model.NombreDestinatario},");
        plain.AppendLine();
        plain.AppendLine($"Tu código de verificación para restablecer la contraseña es: {model.CodigoVerificacion}");
        plain.AppendLine($"Vigencia: {model.MinutosVigencia} minutos (de un solo uso).");
        plain.AppendLine();
        plain.AppendLine($"Acceder a SIGEPIR: {loginUrl}");
        plain.AppendLine("Si no solicitaste este cambio, ignora este correo.");

        return (subject, html, plain.ToString());
    }

    private static string WrapInMvcsShell(
        string preheader,
        string badgeText,
        string title,
        string subtitle,
        string? logoUrl,
        string innerHtml,
        string frontendBaseUrl)
    {
        var brandBlock = !string.IsNullOrWhiteSpace(logoUrl)
            ? $"""
              <img src="{Enc(logoUrl)}" alt="Ministerio de Vivienda, Construcción y Saneamiento — PNSR" style="max-height:46px;max-width:260px;display:block;border:0;" />
              """
            : $"""
              <table role="presentation" cellpadding="0" cellspacing="0" border="0">
                <tr>
                  <td valign="middle" style="background-color:{RojoNacional};color:{Blanco};font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:800;letter-spacing:0.8px;padding:7px 9px;border-radius:4px;text-align:center;line-height:1.1;">
                    PERÚ
                  </td>
                  <td valign="middle" style="padding-left:11px;border-left:2px solid {GrisBorde};padding-right:4px;">
                    <div style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12px;font-weight:700;color:{GrisEstructura};line-height:1.25;">
                      Ministerio de Vivienda,<br/>Construcción y Saneamiento
                    </div>
                    <div style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:600;color:{AzulInstitucional};margin-top:2px;">
                      Programa Nacional de Saneamiento Rural — PNSR
                    </div>
                  </td>
                </tr>
              </table>
              """;

        var currentYear = DateTime.UtcNow.Year;

        return $"""
            <!DOCTYPE html>
            <html lang="es">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
              <meta http-equiv="X-UA-Compatible" content="IE=edge" />
              <title>{Enc(title)}</title>
            </head>
            <body style="margin:0;padding:0;background-color:{FondoExterno};-webkit-font-smoothing:antialiased;">
              <!-- Preheader oculto para bandeja de entrada -->
              <div style="display:none;max-height:0;overflow:hidden;mso-hide:all;font-size:1px;line-height:1px;color:{FondoExterno};">
                {Enc(preheader)}
              </div>

              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{FondoExterno};padding:24px 12px;">
                <tr>
                  <td align="center">
                    <table role="presentation" width="680" cellpadding="0" cellspacing="0" border="0" style="width:100%;max-width:680px;background-color:{Blanco};border:1px solid {GrisBorde};border-radius:8px;overflow:hidden;box-shadow:0 2px 8px rgba(8,40,80,0.06);">

                      <!-- Franja superior oficial MVCS (Rojo Nacional + Azul Institucional) -->
                      <tr>
                        <td style="padding:0;line-height:0;font-size:0;">
                          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                            <tr>
                              <td width="65%" height="6" style="background-color:{RojoNacional};height:6px;line-height:6px;font-size:0;">&nbsp;</td>
                              <td width="35%" height="6" style="background-color:{AzulInstitucionalDark};height:6px;line-height:6px;font-size:0;">&nbsp;</td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Cabecera institucional MVCS / PNSR -->
                      <tr>
                        <td style="padding:18px 26px;background-color:{Blanco};border-bottom:1px solid {GrisBorde};">
                          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                            <tr>
                              <td valign="middle" align="left">
                                {brandBlock}
                              </td>
                              <td valign="middle" align="right" style="padding-left:12px;">
                                <span style="display:inline-block;background-color:{AzulSoft};color:{AzulInstitucionalDark};border:1px solid #B6D6F6;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:10px;font-weight:800;letter-spacing:0.8px;padding:5px 10px;border-radius:999px;text-transform:uppercase;">
                                  {Enc(badgeText)}
                                </span>
                                <div style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;color:{GrisSecundario};margin-top:5px;">
                                  SIGEPIR · Monitoreo de Cartera
                                </div>
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                      <!-- Banner de título institucional -->
                      <tr>
                        <td style="padding:20px 26px;background-color:{AzulInstitucionalDark};background-image:linear-gradient(135deg,{AzulInstitucionalDark} 0%,{AzulInstitucional} 100%);">
                          <div style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:20px;font-weight:700;color:{Blanco};line-height:1.3;margin:0;">
                            {Enc(title)}
                          </div>
                          <div style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:13px;color:#DCEBFA;margin-top:6px;">
                            {Enc(subtitle)}
                          </div>
                        </td>
                      </tr>

                      <!-- Cuerpo principal -->
                      <tr>
                        <td style="padding:24px 26px 26px 26px;background-color:{Blanco};">
                          {innerHtml}
                        </td>
                      </tr>

                      <!-- Pie de página institucional MVCS / PNSR -->
                      <tr>
                        <td style="padding:18px 26px;background-color:{FondoSutil};border-top:1px solid {GrisBorde};">
                          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0">
                            <tr>
                              <td style="font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;line-height:1.55;color:{GrisSecundario};">
                                <strong style="color:{GrisEstructura};">Ministerio de Vivienda, Construcción y Saneamiento — Programa Nacional de Saneamiento Rural (PNSR)</strong><br/>
                                SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos · Central telefónica: (01) 211-7930 · Perú<br/>
                                Este es un mensaje automático de uso interno institucional; por favor no responda directamente a esta dirección.
                                &nbsp;·&nbsp;<a href="{Enc(frontendBaseUrl)}/seguimiento/dashboard" target="_blank" style="color:{AzulInstitucional};text-decoration:underline;">Ir a la plataforma SIGEPIR</a>
                              </td>
                            </tr>
                            <tr>
                              <td style="padding-top:10px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:10px;color:#8A96A8;">
                                &copy; {currentYear} MVCS — PNSR · Oficina de Tecnologías de Información / Unidad de Planeamiento y Presupuesto.
                              </td>
                            </tr>
                          </table>
                        </td>
                      </tr>

                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string BuildKpiCard(string label, string value, string accentColor, string bgColor) => $"""
        <td width="25%" valign="top" style="background-color:{bgColor};border:1px solid {GrisBorde};border-top:3px solid {accentColor};border-radius:6px;padding:12px 10px;text-align:center;font-family:'Segoe UI',Arial,Helvetica,sans-serif;">
          <div style="font-size:22px;font-weight:800;color:{accentColor};line-height:1.15;">{Enc(value)}</div>
          <div style="font-size:10px;font-weight:700;letter-spacing:0.5px;color:{GrisEstructura};margin-top:4px;text-transform:uppercase;">{Enc(label)}</div>
        </td>
        """;

    private static string BuildSeverityBadge(string severidad)
    {
        var (bg, fg, border) = severidad switch
        {
            "Crítica" => ("#FDECEC", "#7A0712", "#F5B7B7"),
            "Alta" => ("#FEF3E6", "#9A4A00", "#F8D0A3"),
            _ => (AzulSoft, AzulInstitucionalDark, "#B6D6F6")
        };

        return $"""
            <span style="display:inline-block;background-color:{bg};color:{fg};border:1px solid {border};border-radius:999px;padding:3px 9px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:11px;font-weight:700;white-space:nowrap;">
              {Enc(severidad)}
            </span>
            """;
    }

    private static string BuildPrimaryCtaButton(string label, string url) => $"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin-top:6px;">
          <tr>
            <td align="center">
              <a href="{Enc(url)}" target="_blank" style="display:inline-block;padding:12px 26px;background-color:{AzulInstitucional};color:{Blanco};font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:14px;font-weight:700;text-decoration:none;border-radius:6px;border-bottom:2px solid {AzulInstitucionalDark};">
                {Enc(label)} &rarr;
              </a>
            </td>
          </tr>
        </table>
        """;

    private static string BuildTestBannerHtml() => $"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:#FFF7E6;border:1px solid #F6D58E;border-left:4px solid {RojoNacionalDark};border-radius:5px;margin-bottom:16px;">
          <tr>
            <td style="padding:10px 14px;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12px;color:#7C4A03;">
              <strong>CORREO DE PRUEBA:</strong> Este mensaje fue generado para validar el formato institucional MVCS/PNSR y la conectividad del servicio de correo de SIGEPIR.
            </td>
          </tr>
        </table>
        """;

    private static string NormalizeBaseUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "https://geovisor.pnsr.gob.pe";
        return url.Trim().TrimEnd('/');
    }

    private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static string Truncate(string? value, int maxLen)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= maxLen) return value ?? string.Empty;
        return value[..(maxLen - 1)] + "…";
    }
}
