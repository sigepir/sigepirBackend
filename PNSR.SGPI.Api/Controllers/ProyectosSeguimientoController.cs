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
public sealed class ProyectosSeguimientoController(
    IProyectoService proyectoService,
    ISeguimientoService seguimientoService,
    IValidator<SeguimientoSemanalRequest> seguimientoValidator,
    IValidator<ReprogramarHitoRequest> reprogramarValidator,
    IValidator<ConciliarContrasteRequest> conciliarValidator,
    IValidator<ProyeccionMensualRequest> proyeccionValidator) : ControllerBase
{
    [HttpGet("dashboard/resumen")]
    [Authorize(Policy = PermissionCodes.DashboardVer)]
    public async Task<ActionResult<DashboardResumenDto>> GetDashboardResumen(
        [FromQuery] string? uo, [FromQuery] string? pri, [FromQuery] string? tipoCartera, CancellationToken ct)
        => Ok(await proyectoService.GetDashboardResumenAsync(uo, pri, tipoCartera, ct));

    [HttpGet("busqueda")]
    [Authorize(Policy = PermissionCodes.ProyectosVer)]
    public async Task<ActionResult<BusquedaGlobalResponse>> SearchGlobal([FromQuery] string q, CancellationToken ct)
        => Ok(await proyectoService.SearchGlobalAsync(q, ct));

    [HttpGet("proyectos")]
    [Authorize(Policy = PermissionCodes.ProyectosVer)]
    public async Task<ActionResult<PagedResult<ProyectoResumenDto>>> GetProyectos([FromQuery] ProyectoFilterQuery filter, CancellationToken ct)
        => Ok(await proyectoService.GetProyectosAsync(filter, ct));

    [HttpGet("proyectos/{cui}")]
    [Authorize(Policy = PermissionCodes.ProyectosVer)]
    public async Task<ActionResult<ProyectoFicha360Dto>> GetFicha360([FromRoute] string cui, CancellationToken ct)
        => Ok(await proyectoService.GetFicha360Async(cui, ct));

    [HttpGet("proyectos/{cui}/lectura-ia")]
    [Authorize(Policy = PermissionCodes.ProyectosVer)]
    public async Task<ActionResult<LecturaIaProyectoDto>> GetLecturaIa(
        [FromRoute] string cui,
        [FromQuery] bool refresh = false,
        CancellationToken ct = default)
        => Ok(await proyectoService.GetLecturaIaAsync(cui, refresh, ct));

    [HttpPost("proyectos/{cui}/hitos")]
    [Authorize(Policy = PermissionCodes.SeguimientoRegistrar)]
    public async Task<ActionResult<HitoDto>> CrearHito(
        [FromRoute] string cui,
        [FromBody] CrearHitoRequest request,
        CancellationToken ct)
        => Ok(await proyectoService.CrearHitoAsync(cui, request, ct));

    [HttpPatch("proyectos/{cui}/hitos/{hitoId:long}/validar")]
    [Authorize(Policy = PermissionCodes.SeguimientoValidar)]
    public async Task<ActionResult<HitoDto?>> ValidarHito(
        [FromRoute] string cui,
        [FromRoute] long hitoId,
        [FromBody] ValidarHitoRequest request,
        CancellationToken ct)
    {
        var res = await proyectoService.ValidarHitoAsync(cui, hitoId, request, ct);
        return res is null ? NoContent() : Ok(res);
    }

    [HttpPost("proyectos/{cui}/hitos/{hitoId:long}/reprogramar")]
    [Authorize(Policy = PermissionCodes.SeguimientoRegistrar)]
    public async Task<ActionResult<HitoDto>> ReprogramarHito(
        [FromRoute] string cui,
        [FromRoute] long hitoId,
        [FromBody] ReprogramarHitoRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken ct)
    {
        await reprogramarValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await proyectoService.ReprogramarHitoAsync(cui, hitoId, request, ParseIfMatch(ifMatch), ct));
    }

    [HttpPost("proyectos/{cui}/contrastes/{contrasteId:long}/conciliar")]
    [Authorize(Policy = PermissionCodes.ContrasteConciliar)]
    public async Task<ActionResult<ContrasteFuenteDto>> ConciliarContraste(
        [FromRoute] string cui,
        [FromRoute] long contrasteId,
        [FromBody] ConciliarContrasteRequest request,
        CancellationToken ct)
    {
        await conciliarValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await proyectoService.ConciliarContrasteAsync(cui, contrasteId, request, ct));
    }

    [HttpGet("seguimiento")]
    [Authorize(Policy = PermissionCodes.SeguimientoVer)]
    public async Task<ActionResult<SeguimientoBandejaResponse>> GetSeguimientoBandeja(CancellationToken ct)
        => Ok(await seguimientoService.GetBandejaAsync(ct));

    [HttpPost("proyectos/{cui}/seguimiento")]
    [Authorize(Policy = PermissionCodes.SeguimientoRegistrar)]
    public async Task<ActionResult<SeguimientoBandejaItemDto>> RegistrarSeguimiento(
        [FromRoute] string cui,
        [FromBody] SeguimientoSemanalRequest request,
        CancellationToken ct)
    {
        await seguimientoValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await seguimientoService.RegistrarSeguimientoAsync(cui, request, ct));
    }

    [HttpPost("proyectos/{cui}/riesgos/revision-semanal")]
    [Authorize(Policy = PermissionCodes.RiesgosRevisarSemanal)]
    public async Task<IActionResult> ConfirmarRevisionSemanal([FromRoute] string cui, CancellationToken ct)
    {
        await seguimientoService.ConfirmarRevisionRiesgosAsync(cui, ct);
        return NoContent();
    }

    [HttpGet("proyectos/{cui}/proyeccion-mensual")]
    [Authorize(Policy = PermissionCodes.SeguimientoVer)]
    public async Task<ActionResult<IReadOnlyList<ProyeccionMensualDto>>> GetProyeccionesMensuales(
        [FromRoute] string cui, CancellationToken ct)
        => Ok(await seguimientoService.GetProyeccionesMensualesAsync(cui, ct));

    [HttpPost("proyectos/{cui}/proyeccion-mensual")]
    [Authorize(Policy = PermissionCodes.ProyeccionMensualRegistrar)]
    public async Task<ActionResult<ProyeccionMensualDto>> RegistrarProyeccionMensual(
        [FromRoute] string cui,
        [FromBody] ProyeccionMensualRequest request,
        CancellationToken ct)
    {
        await proyeccionValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await seguimientoService.RegistrarProyeccionMensualAsync(cui, request, ct));
    }

    [HttpGet("proyectos/{cui}/cartas-fianza")]
    [Authorize(Policy = PermissionCodes.ProyectosVer)]
    public async Task<ActionResult<IReadOnlyList<CartaFianzaDto>>> GetCartasFianza(
        [FromRoute] string cui, CancellationToken ct)
        => Ok(await seguimientoService.GetCartasFianzaAsync(cui, ct));

    [HttpPatch("proyectos/{cui}/cartas-fianza")]
    [Authorize(Policy = PermissionCodes.CartasFianzaEditar)]
    public async Task<ActionResult<IReadOnlyList<CartaFianzaDto>>> UpdateCartasFianza(
        [FromRoute] string cui,
        [FromBody] IReadOnlyDictionary<string, DateOnly> updates,
        CancellationToken ct)
        => Ok(await seguimientoService.UpdateCartasFianzaAsync(cui, updates, ct));

    [HttpGet("proyectos/{cui}/valorizaciones")]
    [Authorize(Policy = PermissionCodes.ProyectosVer)]
    public async Task<ActionResult<IReadOnlyList<ValorizacionDto>>> GetValorizaciones(
        [FromRoute] string cui, CancellationToken ct)
        => Ok(await seguimientoService.GetValorizacionesAsync(cui, ct));

    private static int? ParseIfMatch(string? raw)
        => int.TryParse(raw?.Trim('"'), out var v) ? v : null;
}
