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
    IAlertaService alertaService) : ControllerBase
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
}
