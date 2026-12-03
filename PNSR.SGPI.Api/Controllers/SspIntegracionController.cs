using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;

namespace PNSR.SGPI.Api.Controllers;

[ApiController]
[Route("api/integraciones/ssp")]
[Authorize]
public sealed class SspIntegracionController(
    ISspSincronizacionService sspSincronizacionService) : ControllerBase
{
    [HttpGet("proyecto/{idProyecto:int}/seccion/{tipo:int}")]
    [Authorize(Policy = PermissionCodes.ProyectosVer)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarProyectoPorSeccion(
        int idProyecto,
        int tipo,
        CancellationToken ct)
    {
        if (idProyecto <= 0)
            return BadRequest(new { mensaje = "El parámetro 'idProyecto' debe ser mayor a cero." });

        if (tipo is < 1 or > 10)
            return BadRequest(new { mensaje = "El parámetro 'tipo' debe estar entre 1 y 10." });

        var seccion = (SspSeccionTipo)tipo;
        var data = await sspSincronizacionService.ConsultarProyectoPorSeccionAsync(idProyecto, seccion, ct);

        return Ok(new
        {
            idProyecto,
            tipo,
            seccion = seccion.ToString(),
            data
        });
    }

    [HttpPost("sincronizar/{tipo:int}")]
    [Authorize(Policy = PermissionCodes.SincronizacionEjecutar)]
    [ProducesResponseType(typeof(SspSincronizacionSeccionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SspSincronizacionSeccionResultDto>> SincronizarSeccion(
        int tipo,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        if (tipo is < 1 or > 10)
            return BadRequest(new { mensaje = "El parámetro 'tipo' debe estar entre 1 y 10." });

        var seccion = (SspSeccionTipo)tipo;
        var resultado = await sspSincronizacionService.SincronizarSeccionAsync(seccion, pageSize, ct);
        return Ok(resultado);
    }
}
