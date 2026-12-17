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
public sealed class CatalogosParametrosController(
    ICatalogoQueryService catalogoService,
    IParametroService parametroService,
    IAlertaService alertaService,
    IValidator<UpdateParametrosRequest> updateParametrosValidator,
    IValidator<UpdateCalendarioCortesRequest> calendarioCortesValidator) : ControllerBase
{
    [HttpGet("catalogos")]
    public async Task<ActionResult<CatalogosLoteDto>> GetAllCatalogos(CancellationToken ct)
        => Ok(await catalogoService.GetAllAsync(ct));

    [HttpGet("catalogos/unidades-organicas")]
    public async Task<ActionResult<IReadOnlyList<UnidadOrganicaDto>>> GetUnidadesOrganicas(CancellationToken ct)
        => Ok(await catalogoService.GetUnidadesOrganicasAsync(ct));

    [HttpGet("catalogos/escalas-riesgo")]
    public async Task<ActionResult<EscalasRiesgoDto>> GetEscalasRiesgo(CancellationToken ct)
        => Ok(await catalogoService.GetEscalasRiesgoAsync(ct));

    [HttpGet("catalogos/tipos-alerta")]
    public async Task<ActionResult<IReadOnlyList<TipoAlertaDto>>> GetTiposAlerta(CancellationToken ct)
        => Ok(await catalogoService.GetTiposAlertaAsync(ct));

    [HttpGet("catalogos/ubigeo")]
    public async Task<ActionResult<IReadOnlyList<UbigeoDto>>> GetUbigeo([FromQuery] string? dep, [FromQuery] string? prov, CancellationToken ct)
        => Ok(await catalogoService.GetUbigeoCascadeAsync(dep, prov, ct));

    [HttpGet("catalogos/{codigo}")]
    public async Task<ActionResult<IReadOnlyList<CatalogoItemDto>>> GetCatalogoByCode([FromRoute] string codigo, CancellationToken ct)
        => Ok(await catalogoService.GetByCodeAsync(codigo, ct));

    [HttpGet("parametros")]
    [Authorize(Policy = PermissionCodes.ParametrosVer)]
    public async Task<ActionResult<ParametrosConfigDto>> GetParametros(CancellationToken ct)
        => Ok(await parametroService.GetConfigAsync(ct));

    [HttpPut("parametros")]
    [Authorize(Policy = PermissionCodes.ParametrosEditar)]
    public async Task<ActionResult<ParametrosConfigDto>> UpdateParametros([FromBody] UpdateParametrosRequest request, CancellationToken ct)
    {
        await updateParametrosValidator.ValidateAndThrowAsync(request, ct);
        var updated = await parametroService.UpdateConfigAsync(request, ct);
        await alertaService.RecalcularAlertasAsync(ct);
        return Ok(updated);
    }

    [HttpPost("parametros/restablecer-oece")]
    [Authorize(Policy = PermissionCodes.ParametrosEditar)]
    public async Task<ActionResult<EscalasRiesgoDto>> RestablecerOece(CancellationToken ct)
    {
        var escalas = await parametroService.RestablecerOeceAsync(ct);
        await alertaService.RecalcularAlertasAsync(ct);
        return Ok(escalas);
    }

    [HttpGet("parametros/calendario-cortes")]
    [Authorize(Policy = PermissionCodes.ParametrosVer)]
    public async Task<ActionResult<CalendarioCortesDto>> GetCalendarioCortes(CancellationToken ct)
        => Ok(await parametroService.GetCalendarioCortesAsync(ct));

    [HttpPut("parametros/calendario-cortes")]
    [Authorize(Policy = PermissionCodes.CortesConfigurar)]
    public async Task<ActionResult<CalendarioCortesDto>> UpdateCalendarioCortes(
        [FromBody] UpdateCalendarioCortesRequest request, CancellationToken ct)
    {
        await calendarioCortesValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await parametroService.UpdateCalendarioCortesAsync(request, ct));
    }

    [HttpGet("parametros/cortes-cerrados")]
    [Authorize(Policy = PermissionCodes.ParametrosVer)]
    public async Task<ActionResult<IReadOnlyList<CorteCerradoDto>>> GetCortesCerrados(CancellationToken ct)
        => Ok(await parametroService.GetCortesCerradosAsync(ct));

    [HttpPost("parametros/cortes-cerrados")]
    [Authorize(Policy = PermissionCodes.CortesConfigurar)]
    public async Task<ActionResult<CorteCerradoDto>> CerrarCorte(
        [FromBody] CerrarCorteRequest request, CancellationToken ct)
        => Ok(await parametroService.CerrarCorteAsync(request, ct));

    [HttpDelete("parametros/cortes-cerrados/{tipoCorte}/{periodoClave}")]
    [Authorize(Policy = PermissionCodes.CortesConfigurar)]
    public async Task<IActionResult> ReabrirCorte(
        [FromRoute] string tipoCorte, [FromRoute] string periodoClave, CancellationToken ct)
    {
        await parametroService.ReabrirCorteAsync(tipoCorte, periodoClave, ct);
        return NoContent();
    }
}
