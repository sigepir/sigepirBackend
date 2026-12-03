using System.Security.Claims;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Api.Services;

public sealed class HttpCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private HttpContext? Context => httpContextAccessor.HttpContext;
    private ClaimsPrincipal? User => Context?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public long? UsuarioId
    {
        get
        {
            var raw = User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? User?.FindFirstValue("sub");
            return long.TryParse(raw, out var id) ? id : null;
        }
    }

    public string? Correo => User?.FindFirstValue(ClaimTypes.Email) ?? User?.FindFirstValue("email");

    public Guid CorrelationId
    {
        get
        {
            if (Context?.Items.TryGetValue("CorrelationId", out var val) == true && val is Guid g)
                return g;
            return Guid.NewGuid();
        }
    }

    public string? IpOrigen => Context?.Connection.RemoteIpAddress?.ToString();
    public string? AgenteNavegador => Context?.Request.Headers.UserAgent.ToString();

    public bool HasGlobalScope =>
        !IsAuthenticated
        || string.Equals(User?.FindFirstValue("scope_global"), "S", StringComparison.OrdinalIgnoreCase);

    public IReadOnlyCollection<long> AllowedUnitIds =>
        User?.FindAll("uo_id")
            .Select(c => long.TryParse(c.Value, out var id) ? id : 0)
            .Where(id => id > 0)
            .ToArray()
        ?? Array.Empty<long>();

    public IReadOnlyCollection<string> Permissions =>
        User?.FindAll("perm").Select(c => c.Value).ToArray() ?? Array.Empty<string>();

    public IReadOnlyCollection<string> Roles =>
        User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray() ?? Array.Empty<string>();

    public bool HasPermission(string permissionCode) =>
        Permissions.Contains(permissionCode, StringComparer.OrdinalIgnoreCase)
        || Roles.Contains("ADMINISTRADOR", StringComparer.OrdinalIgnoreCase);

    public bool CanAccessUnit(long unidadOrganicaId) =>
        HasGlobalScope || AllowedUnitIds.Contains(unidadOrganicaId);

    public bool CanValidateUnit(long unidadOrganicaId) =>
        Roles.Contains("ADMINISTRADOR", StringComparer.OrdinalIgnoreCase)
        || User?.FindAll("uo_val").Any(c => long.TryParse(c.Value, out var id) && id == unidadOrganicaId) == true;
}
