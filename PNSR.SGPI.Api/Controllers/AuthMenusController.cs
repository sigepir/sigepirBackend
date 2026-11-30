using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PNSR.SGPI.Application.DTOs;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Api.Controllers;

[ApiController]
[Route("api/v1")]
public sealed class AuthMenusController(
    IAuthService authService,
    IValidator<LoginRequest> loginValidator) : ControllerBase
{
    [HttpPost("auth/login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        return Ok(await authService.LoginAsync(request, ct));
    }

    [HttpPost("auth/refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    public async Task<ActionResult<LoginResponse>> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
        => Ok(await authService.RefreshAsync(request, ct));

    [HttpPost("auth/logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await authService.LogoutAsync(ct);
        return NoContent();
    }

    [HttpGet("auth/me")]
    [Authorize]
    public async Task<ActionResult<MeResponse>> GetMe(CancellationToken ct)
        => Ok(await authService.GetMeAsync(ct));

    [HttpPatch("auth/me/preferencias")]
    [Authorize]
    public async Task<IActionResult> UpdatePreferencias([FromBody] PreferenciaNavRequest request, CancellationToken ct)
    {
        await authService.UpdatePreferenciaNavAsync(request, ct);
        return NoContent();
    }

    [HttpGet("menus/mios")]
    [Authorize]
    public async Task<ActionResult<IReadOnlyList<MenuItemDto>>> GetMyMenus(CancellationToken ct)
        => Ok(await authService.GetMyMenusAsync(ct));
}
