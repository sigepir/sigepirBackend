using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;

namespace PNSR.SGPI.Api.Controllers;

/// <summary>
/// Gestión de notificaciones in-app y despacho de correos electrónicos institucionales
/// con línea gráfica MVCS — PNSR.
/// </summary>
[ApiController]
[Route("api/v1/notificaciones")]
[Authorize]
public sealed class NotificacionesController(
    INotificacionService notificacionService,
    IAlertaService alertaService) : ControllerBase
{
    /// <summary>
    /// Obtiene la bandeja de notificaciones del usuario autenticado (in-app y/o correo) junto con el contador de no leídas.
    /// </summary>
    [HttpGet]
    [Authorize(Policy = PermissionCodes.AlertasVer)]
    public async Task<ActionResult<NotificacionesBandejaResponse>> GetMisNotificaciones(
        [FromQuery] bool soloNoLeidas = false,
        [FromQuery] string? canal = null,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
        => Ok(await notificacionService.GetMisNotificacionesAsync(soloNoLeidas, canal, limit, ct));

    /// <summary>
    /// Marca una notificación específica como leída para el usuario actual.
    /// </summary>
    [HttpPost("{id:long}/leer")]
    [Authorize(Policy = PermissionCodes.AlertasVer)]
    public async Task<IActionResult> MarcarLeida([FromRoute] long id, CancellationToken ct = default)
    {
        await notificacionService.MarcarLeidaAsync(id, ct);
        return NoContent();
    }

    /// <summary>
    /// Marca todas las notificaciones pendientes del usuario actual como leídas.
    /// </summary>
    [HttpPost("leer-todas")]
    [Authorize(Policy = PermissionCodes.AlertasVer)]
    public async Task<ActionResult<object>> MarcarTodasLeidas(CancellationToken ct = default)
    {
        var marcadas = await notificacionService.MarcarTodasLeidasAsync(ct);
        return Ok(new { marcadas });
    }

    /// <summary>
    /// Recalcula las alertas vigentes (A01..A18) y despacha notificaciones in-app y/o por correo electrónico
    /// institucional MVCS (deduplicadas por alerta, usuario y canal).
    /// </summary>
    [HttpPost("alertas/recalcular-y-notificar")]
    [Authorize(Policy = PermissionCodes.SincronizacionEjecutar)]
    public async Task<ActionResult<DespachoAlertasResultadoDto>> RecalcularYNotificar(
        [FromBody] DespachoAlertasRequest? request,
        CancellationToken ct = default)
    {
        await alertaService.RecalcularAlertasAsync(ct);
        var resultado = await notificacionService.DespacharNotificacionesAlertasAsync(request, ct);
        return Ok(resultado);
    }

    /// <summary>
    /// Envía bajo demanda un correo resumen ejecutivo (línea gráfica MVCS/PNSR) con las alertas vigentes visibles.
    /// Si no se envía destinatarioCorreo, se utiliza el correo del usuario autenticado.
    /// </summary>
    [HttpPost("correo/resumen")]
    [Authorize(Policy = PermissionCodes.AlertasVer)]
    public async Task<ActionResult<CorreoEnvioResultadoDto>> EnviarResumenCorreo(
        [FromBody] EnviarResumenCorreoRequest? request,
        CancellationToken ct = default)
        => Ok(await notificacionService.EnviarResumenCorreoAsync(request ?? new EnviarResumenCorreoRequest(), ct));

    /// <summary>
    /// Envía un correo de prueba con datos de muestra y línea gráfica oficial MVCS/PNSR
    /// para validar la configuración SMTP o generar una vista previa en disco (FILE_PREVIEW).
    /// </summary>
    [HttpPost("correo/prueba")]
    [Authorize(Policy = PermissionCodes.ParametrosEditar)]
    public async Task<ActionResult<CorreoEnvioResultadoDto>> EnviarCorreoPrueba(
        [FromBody] EnviarCorreoPruebaRequest request,
        CancellationToken ct = default)
        => Ok(await notificacionService.EnviarCorreoPruebaAsync(request, ct));

    /// <summary>
    /// Devuelve el HTML renderizado de la plantilla institucional MVCS/PNSR (tipo: "resumen" o "inmediata")
    /// para previsualizar el diseño directamente en el navegador.
    /// </summary>
    [HttpGet("correo/preview-html")]
    [Authorize(Policy = PermissionCodes.AlertasVer)]
    [Produces("text/html")]
    public async Task<ContentResult> PreviewHtml(
        [FromQuery] string tipo = "resumen",
        [FromQuery] string? severidadMinima = null,
        CancellationToken ct = default)
    {
        var html = await notificacionService.PrevisualizarPlantillaHtmlAsync(tipo, severidadMinima, ct);
        return Content(html, "text/html; charset=utf-8");
    }
}
