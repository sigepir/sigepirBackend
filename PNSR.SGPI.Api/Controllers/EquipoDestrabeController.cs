using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;

namespace PNSR.SGPI.Api.Controllers;

[ApiController]
[Route("api/v1")]
[Authorize]
public sealed class EquipoDestrabeController(
    IEquipoDestrabeService service) : ControllerBase
{
    [HttpGet("equipo/usuarios")]
    [Authorize(Policy = PermissionCodes.EquipoVer)]
    public async Task<ActionResult<IReadOnlyList<EquipoUsuarioDto>>> GetEquipoUsuarios(CancellationToken ct)
        => Ok(await service.GetEquipoUsuariosAsync(ct));

    [HttpPut("equipo/asignaciones/{cui}")]
    [Authorize(Policy = PermissionCodes.EquipoAsignar)]
    public async Task<IActionResult> AssignProyecto(
        [FromRoute] string cui,
        [FromBody] AsignacionProyectoRequest request,
        CancellationToken ct)
    {
        await service.AssignProyectoAsync(cui, request, ct);
        return NoContent();
    }

    [HttpPost("equipo/asignaciones/lote")]
    [Authorize(Policy = PermissionCodes.EquipoAsignar)]
    public async Task<ActionResult<object>> AssignLote(
        [FromBody] AsignacionLoteRequest request,
        CancellationToken ct)
    {
        var aplicadas = await service.AssignProyectosLoteAsync(request, ct);
        return Ok(new { aplicadas });
    }

    [HttpPatch("equipo/usuarios/{usuarioId:long}/perfil")]
    [Authorize(Policy = PermissionCodes.EquipoCambiarPerfil)]
    public async Task<ActionResult<EquipoUsuarioDto>> CambiarPerfilUsuario(
        [FromRoute] long usuarioId,
        [FromBody] CambiarPerfilEquipoRequest request,
        CancellationToken ct)
        => Ok(await service.CambiarPerfilUsuarioAsync(usuarioId, request, ct));

    [HttpPatch("seguimiento/{cui}/validar")]
    [Authorize(Policy = PermissionCodes.SeguimientoValidar)]
    public async Task<ActionResult<SeguimientoBandejaItemDto>> ValidarSeguimiento(
        [FromRoute] string cui,
        [FromBody] ValidarSeguimientoRequest request,
        CancellationToken ct)
        => Ok(await service.ValidarSeguimientoAsync(cui, request, ct));

    [HttpGet("destrabe")]
    [Authorize(Policy = PermissionCodes.DestrabeVer)]
    public async Task<ActionResult<DestrabeEstadoResponse>> GetDestrabeEstado(CancellationToken ct)
        => Ok(await service.GetDestrabeEstadoAsync(ct));

    [HttpPut("destrabe/{cui}")]
    [Authorize(Policy = PermissionCodes.DestrabeGestionar)]
    public async Task<ActionResult<DestrabeFichaDto>> UpsertDestrabe(
        [FromRoute] string cui,
        [FromBody] DestrabeUpsertRequest request,
        CancellationToken ct)
        => Ok(await service.UpsertDestrabeAsync(cui, request, ct));

    [HttpDelete("destrabe/{cui}")]
    [Authorize(Policy = PermissionCodes.DestrabeGestionar)]
    public async Task<IActionResult> DeleteDestrabe(
        [FromRoute] string cui,
        [FromQuery] string motivo,
        CancellationToken ct)
    {
        await service.DeleteDestrabeAsync(cui, motivo, ct);
        return NoContent();
    }

    [HttpPost("destrabe/cargas")]
    [Authorize(Policy = PermissionCodes.DestrabeGestionar)]
    public async Task<ActionResult<DestrabeCargaLogDto>> AplicarDestrabeLote(
        [FromBody] DestrabeCargaLoteRequest request,
        CancellationToken ct)
        => Ok(await service.AplicarDestrabeLoteAsync(request, ct));
}
