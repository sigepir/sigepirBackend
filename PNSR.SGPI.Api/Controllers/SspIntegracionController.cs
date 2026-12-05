using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PNSR.SGPI.Application.DTOs.Ssp;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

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
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConsultarProyectoPorSeccion(
        int idProyecto,
        int tipo,
        CancellationToken ct)
    {
        if (idProyecto <= 0)
            throw new DomainRuleException("ID_PROYECTO_INVALIDO", "El parámetro 'idProyecto' debe ser mayor a cero.");

        if (tipo is < 1 or > 10)
            throw new DomainRuleException("TIPO_SECCION_INVALIDO", "El parámetro 'tipo' debe estar entre 1 y 10.");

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
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SspSincronizacionSeccionResultDto>> SincronizarSeccion(
        int tipo,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        if (tipo is < 1 or > 10)
            throw new DomainRuleException("TIPO_SECCION_INVALIDO", "El parámetro 'tipo' debe estar entre 1 y 10.");

        var seccion = (SspSeccionTipo)tipo;
        var resultado = await sspSincronizacionService.SincronizarSeccionAsync(seccion, pageSize, ct);
        return Ok(resultado);
    }
}
