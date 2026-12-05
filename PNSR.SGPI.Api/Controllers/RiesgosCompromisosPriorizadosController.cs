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
public sealed class RiesgosCompromisosPriorizadosController(
    IRiesgoService riesgoService,
    ICompromisoService compromisoService,
    IPriorizadoService priorizadoService,
    ICurrentUserService currentUser,
    IValidator<RiesgoUpsertRequest> riesgoValidator,
    IValidator<RechazarRiesgoRequest> rechazarValidator,
    IValidator<ObservarRiesgoRequest> observarValidator,
    IValidator<CompromisoUpsertRequest> compromisoValidator,
    IValidator<PriorizadoUpsertRequest> priorizadoValidator) : ControllerBase
{
    [HttpGet("riesgos")]
    [Authorize(Policy = PermissionCodes.RiesgosVer)]
    public async Task<ActionResult<IReadOnlyList<RiesgoResumenDto>>> GetRiesgos(
        [FromQuery] string? uo, [FromQuery] string? q, [FromQuery] string? niv,
        [FromQuery] string? est = "act", [FromQuery] string? p = null, [FromQuery] string? i = null, [FromQuery] string? cat = null,
        CancellationToken ct = default)
        => Ok(await riesgoService.GetRiesgosAsync(uo, q, niv, est, p, i, cat, ct));

    [HttpPost("riesgos")]
    public async Task<ActionResult<RiesgoDetalleDto>> CreateRiesgo([FromBody] RiesgoUpsertRequest request, CancellationToken ct)
    {
        if (!currentUser.HasPermission(PermissionCodes.RiesgosCrearEditar)
            && !currentUser.HasPermission(PermissionCodes.RiesgosNotificarUpp))
        {
            throw new Domain.Common.DomainExceptions.ForbiddenAccessException(
                "No cuenta con permiso para registrar ni notificar riesgos.", PermissionCodes.RiesgosCrearEditar);
        }

        await riesgoValidator.ValidateAndThrowAsync(request, ct);
        var created = await riesgoService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetRiesgoById), new { id = created.Resumen.Id }, created);
    }

    [HttpGet("riesgos/{id:long}")]
    [Authorize(Policy = PermissionCodes.RiesgosVer)]
    public async Task<ActionResult<RiesgoDetalleDto>> GetRiesgoById([FromRoute] long id, CancellationToken ct)
        => Ok(await riesgoService.GetByIdAsync(id, ct));

    [HttpPut("riesgos/{id:long}")]
    [Authorize(Policy = PermissionCodes.RiesgosCrearEditar)]
    public async Task<ActionResult<RiesgoDetalleDto>> UpdateRiesgo(
        [FromRoute] long id,
        [FromBody] RiesgoUpsertRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken ct)
    {
        await riesgoValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await riesgoService.UpdateAsync(id, request, ParseIfMatch(ifMatch), ct));
    }

    [HttpPost("riesgos/{id:long}/aceptar")]
    [Authorize(Policy = PermissionCodes.RiesgosAceptarRechazar)]
    public async Task<ActionResult<RiesgoDetalleDto>> AceptarRiesgo([FromRoute] long id, CancellationToken ct)
        => Ok(await riesgoService.AceptarAsync(id, ct));

    [HttpPost("riesgos/{id:long}/rechazar")]
    [Authorize(Policy = PermissionCodes.RiesgosAceptarRechazar)]
    public async Task<ActionResult<RiesgoDetalleDto>> RechazarRiesgo([FromRoute] long id, [FromBody] RechazarRiesgoRequest request, CancellationToken ct)
    {
        await rechazarValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await riesgoService.RechazarAsync(id, request, ct));
    }

    [HttpPost("riesgos/{id:long}/validar")]
    [Authorize(Policy = PermissionCodes.RiesgosValidar)]
    public async Task<ActionResult<RiesgoDetalleDto>> ValidarRiesgo([FromRoute] long id, CancellationToken ct)
        => Ok(await riesgoService.ValidarAsync(id, ct));

    [HttpPost("riesgos/{id:long}/observar")]
    [Authorize(Policy = PermissionCodes.RiesgosValidar)]
    public async Task<ActionResult<RiesgoDetalleDto>> ObservarRiesgo([FromRoute] long id, [FromBody] ObservarRiesgoRequest request, CancellationToken ct)
    {
        await observarValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await riesgoService.ObservarAsync(id, request, ct));
    }

    [HttpGet("compromisos")]
    [Authorize(Policy = PermissionCodes.CompromisosVer)]
    public async Task<ActionResult<CompromisosBandejaResponse>> GetCompromisos(CancellationToken ct)
        => Ok(await compromisoService.GetCompromisosAsync(ct));

    [HttpPost("compromisos")]
    [Authorize(Policy = PermissionCodes.CompromisosCrear)]
    public async Task<ActionResult<CompromisoDto>> CreateCompromiso([FromBody] CompromisoUpsertRequest request, CancellationToken ct)
    {
        await compromisoValidator.ValidateAndThrowAsync(request, ct);
        var created = await compromisoService.CreateAsync(request, ct);
        return Created($"/api/v1/compromisos/{created.Id}", created);
    }

    [HttpPut("compromisos/{id:long}")]
    [Authorize(Policy = PermissionCodes.CompromisosEditar)]
    public async Task<ActionResult<CompromisoDto>> UpdateCompromiso(
        [FromRoute] long id,
        [FromBody] CompromisoUpsertRequest request,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken ct)
    {
        await compromisoValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await compromisoService.UpdateAsync(id, request, ParseIfMatch(ifMatch), ct));
    }

    [HttpGet("priorizados")]
    [Authorize(Policy = PermissionCodes.PriorizadosVer)]
    public async Task<ActionResult<PriorizadosEstadoResponse>> GetPriorizados(CancellationToken ct)
        => Ok(await priorizadoService.GetEstadoAsync(ct));

    [HttpPost("priorizados")]
    [Authorize(Policy = PermissionCodes.PriorizadosGestionar)]
    public async Task<ActionResult<PriorizadosEstadoResponse>> AplicarCambioPriorizado([FromBody] PriorizadoUpsertRequest request, CancellationToken ct)
    {
        await priorizadoValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await priorizadoService.AplicarCambioAsync(request, ct));
    }

    private static int? ParseIfMatch(string? raw)
        => int.TryParse(raw?.Trim('"'), out var v) ? v : null;
}
