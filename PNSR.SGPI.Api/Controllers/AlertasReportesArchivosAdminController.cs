using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;

namespace PNSR.SGPI.Api.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class AlertasReportesArchivosAdminController(
    IAlertaService alertaService,
    IReporteService reporteService,
    IArchivoService archivoService,
    ISincronizacionService sincronizacionService,
    IAdminAuditoriaService adminAuditoriaService,
    IValidator<UsuarioAdminUpsertRequest> usuarioValidator,
    IValidator<RolAdminUpsertRequest> rolValidator) : ControllerBase
{
    [HttpGet("alertas")]
    [Authorize(Policy = PermissionCodes.AlertasVer)]
    public async Task<ActionResult<AlertasResumenResponse>> GetAlertas([FromQuery] string? sev, CancellationToken ct)
        => Ok(await alertaService.GetAlertasAsync(sev, ct));

    [HttpPost("alertas/recalcular")]
    [Authorize(Policy = PermissionCodes.SincronizacionEjecutar)]
    public async Task<ActionResult<object>> RecalcularAlertas(CancellationToken ct)
    {
        var evaluadas = await alertaService.RecalcularAlertasAsync(ct);
        return Ok(new { alertasEvaluadas = evaluadas });
    }

    [HttpGet("reportes/ayuda-memoria/{cui}")]
    [Authorize(Policy = PermissionCodes.ReportesExportarOficial)]
    public async Task<IActionResult> GetAyudaMemoria(
        [FromRoute] string cui,
        [FromQuery] string tipo = "ej",
        [FromQuery] string formato = "json",
        CancellationToken ct = default)
    {
        if (formato.Equals("json", StringComparison.OrdinalIgnoreCase))
            return Ok(await reporteService.GetAyudaMemoriaJsonAsync(cui, tipo, ct));

        var file = await reporteService.ExportAyudaMemoriaAsync(cui, tipo, formato, ct);
        Response.Headers["X-Verification-Code"] = file.CodigoVerificacion;
        Response.Headers["X-Content-Sha256"] = file.HashSha256;
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("reportes/exportar/{tipo}")]
    [Authorize(Policy = PermissionCodes.ReportesExportarOficial)]
    public async Task<IActionResult> ExportTabular(
        [FromRoute] string tipo,
        [FromQuery] string formato = "xlsx",
        CancellationToken ct = default)
    {
        var file = await reporteService.ExportReporteTabularAsync(tipo, formato, ct);
        Response.Headers["X-Verification-Code"] = file.CodigoVerificacion;
        Response.Headers["X-Content-Sha256"] = file.HashSha256;
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("reportes/verificar/{codigo}")]
    [Authorize(Policy = PermissionCodes.ReportesVerificar)]
    public async Task<ActionResult<VerificacionDocumentoDto>> VerificarCodigo([FromRoute] string codigo, CancellationToken ct)
    {
        var result = await reporteService.VerificarCodigoAsync(codigo, ct);
        if (result is null)
        {
            return NotFound(new ProblemDetails
            {
                Type = "https://sigepir.pnsr.gob.pe/errors/not-found",
                Title = "Documento no encontrado",
                Status = StatusCodes.Status404NotFound,
                Detail = $"No existe ningún documento oficial registrado con código '{codigo}'.",
                Instance = HttpContext.Request.Path,
                Extensions = { ["errorCode"] = "CODIGO_VERIFICACION_NO_ENCONTRADO" }
            });
        }
        return Ok(result);
    }

    [HttpGet("reportes/bitacora")]
    [Authorize(Policy = PermissionCodes.ReportesVer)]
    public async Task<ActionResult<PagedResult<ExportacionBitacoraDto>>> GetBitacora(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
        => Ok(await reporteService.GetBitacoraAsync(page, pageSize, ct));

    [HttpPost("archivos")]
    [Authorize(Policy = PermissionCodes.ArchivosSubir)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<ArchivoMetadataDto>> UploadArchivo(
        IFormFile file,
        [FromForm] string entidadTipo,
        [FromForm] long entidadId,
        [FromForm] string tipoEvidencia,
        CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails { Title = "Archivo vacío", Detail = "Debe adjuntar un archivo válido." });

        await using var stream = file.OpenReadStream();
        var meta = await archivoService.UploadAsync(stream, file.FileName, file.ContentType, entidadTipo, entidadId, tipoEvidencia, ct);
        return Created($"/api/v1/archivos/{meta.Id}/descargar", meta);
    }

    [HttpGet("archivos/{id:long}/descargar")]
    [Authorize(Policy = PermissionCodes.ArchivosDescargar)]
    public async Task<IActionResult> DownloadArchivo([FromRoute] long id, CancellationToken ct)
    {
        var result = await archivoService.DownloadAsync(id, ct);
        if (result is null)
        {
            return NotFound(new ProblemDetails
            {
                Type = "https://sigepir.pnsr.gob.pe/errors/not-found",
                Title = "Archivo no encontrado",
                Status = StatusCodes.Status404NotFound,
                Detail = $"No se encontró el archivo #{id}.",
                Instance = HttpContext.Request.Path,
                Extensions = { ["errorCode"] = "ARCHIVO_NO_ENCONTRADO" }
            });
        }
        return File(result.Value.Content, result.Value.MimeType, result.Value.FileName);
    }

    [HttpGet("sincronizacion/lotes")]
    [Authorize(Policy = PermissionCodes.SincronizacionVer)]
    public async Task<ActionResult<IReadOnlyList<LoteCargaDto>>> GetLotes(CancellationToken ct)
        => Ok(await sincronizacionService.GetLotesAsync(ct));

    [HttpPost("sincronizacion/{fuenteCodigo}/ejecutar")]
    [Authorize(Policy = PermissionCodes.SincronizacionEjecutar)]
    [RequestSizeLimit(104_857_600)]
    public async Task<ActionResult<LoteCargaDto>> EjecutarSync([FromRoute] string fuenteCodigo, IFormFile? csvFile, CancellationToken ct)
    {
        Stream? stream = csvFile?.OpenReadStream();
        try
        {
            var lote = await sincronizacionService.EjecutarSyncAsync(fuenteCodigo, stream, ct, csvFile?.FileName);
            if (lote.Estado == "FALLIDO")
                return StatusCode(StatusCodes.Status502BadGateway, lote);
            if (string.Equals(fuenteCodigo.Trim(), "SSP", StringComparison.OrdinalIgnoreCase))
            {
                // Mantener alineado el snapshot nacional del Geovisor tras una sincronización manual SSP (Admin/UPP)
                var monitoreoSvc = HttpContext.RequestServices.GetService<IPnsrMonitoreoService>();
                if (monitoreoSvc is not null)
                    await monitoreoSvc.RefreshCarteraNacionalAsync(tipo: 1, ct);
            }
            return Accepted(lote);
        }
        finally
        {
            if (stream is not null) await stream.DisposeAsync();
        }
    }

    [HttpGet("auditoria/eventos")]
    [HttpGet("admin/auditoria")]
    [Authorize(Policy = PermissionCodes.AdminAuditoriaVer)]
    public async Task<ActionResult<PagedResult<EventoAuditoriaDto>>> GetEventosAuditoria(
        [FromQuery] string? entidad, [FromQuery] long? usuarioId,
        [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta,
        [FromQuery] Guid? correlacionId, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        CancellationToken ct = default)
        => Ok(await adminAuditoriaService.GetEventosAuditoriaAsync(entidad, usuarioId, desde, hasta, correlacionId, page, pageSize, ct));

    [HttpGet("admin/usuarios")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosVer)]
    public async Task<ActionResult<IReadOnlyList<UsuarioAdminDto>>> GetUsuarios(CancellationToken ct)
        => Ok(await adminAuditoriaService.GetUsuariosAsync(ct));

    [HttpPost("admin/usuarios")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosGestionar)]
    public async Task<ActionResult<UsuarioAdminDto>> UpsertUsuario([FromBody] UsuarioAdminUpsertRequest request, CancellationToken ct)
    {
        await usuarioValidator.ValidateAndThrowAsync(request, ct);
        var user = await adminAuditoriaService.UpsertUsuarioAsync(request, ct);
        return Created($"/api/v1/admin/usuarios/{user.Id}", user);
    }

    [HttpPut("admin/usuarios/{id:long}")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosGestionar)]
    public async Task<ActionResult<UsuarioAdminDto>> UpdateUsuario(
        [FromRoute] long id,
        [FromBody] UsuarioAdminUpsertRequest request,
        CancellationToken ct)
    {
        var req = request with { Id = id };
        await usuarioValidator.ValidateAndThrowAsync(req, ct);
        var user = await adminAuditoriaService.UpsertUsuarioAsync(req, ct);
        return Ok(user);
    }

    [HttpPatch("admin/usuarios/{id:long}/estado")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosGestionar)]
    public async Task<ActionResult<UsuarioAdminDto>> SetUsuarioEstado(
        [FromRoute] long id,
        [FromBody] UsuarioEstadoRequest request,
        CancellationToken ct)
        => Ok(await adminAuditoriaService.SetUsuarioActivoAsync(id, request.Activo, ct));

    [HttpGet("admin/roles")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosRoles)]
    public async Task<ActionResult<IReadOnlyList<RolAdminDto>>> GetRoles(CancellationToken ct)
        => Ok(await adminAuditoriaService.GetRolesAsync(ct));

    [HttpPost("admin/roles")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosRoles)]
    public async Task<ActionResult<RolAdminDto>> CreateRol([FromBody] RolAdminUpsertRequest request, CancellationToken ct)
    {
        var req = request with { Id = null };
        await rolValidator.ValidateAndThrowAsync(req, ct);
        var rol = await adminAuditoriaService.UpsertRolAsync(req, ct);
        return Created($"/api/v1/admin/roles/{rol.Id}", rol);
    }

    [HttpPut("admin/roles/{id:long}")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosRoles)]
    public async Task<ActionResult<RolAdminDto>> UpdateRol(
        [FromRoute] long id,
        [FromBody] RolAdminUpsertRequest request,
        CancellationToken ct)
    {
        var req = request with { Id = id };
        await rolValidator.ValidateAndThrowAsync(req, ct);
        return Ok(await adminAuditoriaService.UpsertRolAsync(req, ct));
    }

    [HttpGet("admin/permisos")]
    [Authorize(Policy = PermissionCodes.AdminUsuariosRoles)]
    public async Task<ActionResult<IReadOnlyList<PermisoAdminDto>>> GetPermisos(CancellationToken ct)
        => Ok(await adminAuditoriaService.GetPermisosAsync(ct));
}
