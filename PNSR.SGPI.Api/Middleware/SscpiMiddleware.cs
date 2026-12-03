using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PNSR.SGPI.Application.Interfaces;
using static PNSR.SGPI.Domain.Common.DomainExceptions;

namespace PNSR.SGPI.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var raw)
            && Guid.TryParse(raw.FirstOrDefault(), out var parsed)
            ? parsed
            : Guid.NewGuid();

        context.Items["CorrelationId"] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId.ToString();
            return Task.CompletedTask;
        });

        await next(context);
    }
}

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var traceId = context.Items.TryGetValue("CorrelationId", out var c) ? c?.ToString() : context.TraceIdentifier;

        ProblemDetails problem;
        int statusCode;

        switch (ex)
        {
            case ValidationException vex:
                statusCode = StatusCodes.Status400BadRequest;
                var errors = vex.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                problem = new ValidationProblemDetails(errors)
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/validation",
                    Title = "Error de validación",
                    Status = statusCode,
                    Detail = "Uno o más campos no cumplen las reglas de validación.",
                    Instance = context.Request.Path
                };
                break;

            case DomainRuleException dex:
                statusCode = StatusCodes.Status400BadRequest;
                problem = new ProblemDetails
                {
                    Type = $"https://sscpi.pnsr.gob.pe/errors/{dex.Code.ToLowerInvariant()}",
                    Title = "Regla de negocio incumplida",
                    Status = statusCode,
                    Detail = dex.Message,
                    Instance = context.Request.Path
                };
                break;

            case UnauthorizedAccessException uex when IsFileSystemPermissionError(uex):
                logger.LogError(uex, "Error de permisos de almacenamiento en {Path} (TraceId: {TraceId})", context.Request.Path, traceId);
                statusCode = StatusCodes.Status500InternalServerError;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/storage-permission",
                    Title = "Error de almacenamiento interno",
                    Status = statusCode,
                    Detail = "El servidor no cuenta con permisos de escritura en el repositorio de archivos configurado.",
                    Instance = context.Request.Path
                };
                break;

            case UnauthorizedAccessException uex:
                statusCode = StatusCodes.Status401Unauthorized;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/unauthorized",
                    Title = "No autorizado",
                    Status = statusCode,
                    Detail = uex.Message,
                    Instance = context.Request.Path
                };
                break;

            case ArgumentException aex:
                statusCode = StatusCodes.Status400BadRequest;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/bad-request",
                    Title = "Parámetro inválido",
                    Status = statusCode,
                    Detail = aex.Message,
                    Instance = context.Request.Path
                };
                break;

            case OperationCanceledException when context.RequestAborted.IsCancellationRequested:
                statusCode = 499;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/client-closed",
                    Title = "Solicitud cancelada por el cliente",
                    Status = statusCode,
                    Detail = "La operación fue cancelada antes de completarse.",
                    Instance = context.Request.Path
                };
                break;

            case TimeoutException or TaskCanceledException:
                logger.LogWarning(ex, "Timeout invocando recurso externo en {Path} (TraceId: {TraceId})", context.Request.Path, traceId);
                statusCode = StatusCodes.Status504GatewayTimeout;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/gateway-timeout",
                    Title = "Tiempo de espera agotado",
                    Status = statusCode,
                    Detail = "Un servicio externo (SSP/MEF/OGEI) excedió el tiempo máximo de respuesta.",
                    Instance = context.Request.Path
                };
                break;

            case HttpRequestException hex:
                logger.LogError(hex, "Error de comunicación con servicio externo en {Path} (TraceId: {TraceId})", context.Request.Path, traceId);
                statusCode = StatusCodes.Status502BadGateway;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/bad-gateway",
                    Title = "Error en servicio externo",
                    Status = statusCode,
                    Detail = "No se pudo completar la comunicación con el servicio externo solicitado.",
                    Instance = context.Request.Path
                };
                break;

            case ForbiddenAccessException fex:
                statusCode = StatusCodes.Status403Forbidden;
                try
                {
                    var adminAud = context.RequestServices.GetService<IAdminAuditoriaService>();
                    if (adminAud is not null)
                        await adminAud.LogAccesoDenegadoAsync(context.Request.Path, context.Request.Method, fex.MissingPermission, context.RequestAborted);
                }
                catch { /* no bloquear respuesta 403 */ }

                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/forbidden",
                    Title = "Acceso denegado",
                    Status = statusCode,
                    Detail = fex.Message,
                    Instance = context.Request.Path
                };
                break;

            case NotFoundException nex:
                statusCode = StatusCodes.Status404NotFound;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/not-found",
                    Title = "Recurso no encontrado",
                    Status = statusCode,
                    Detail = nex.Message,
                    Instance = context.Request.Path
                };
                break;

            case ConcurrencyConflictException or DbUpdateConcurrencyException:
                statusCode = StatusCodes.Status409Conflict;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/concurrency-conflict",
                    Title = "Conflicto de concurrencia optimista",
                    Status = statusCode,
                    Detail = ex.Message,
                    Instance = context.Request.Path
                };
                break;

            default:
                logger.LogError(ex, "Error no controlado en {Path} (TraceId: {TraceId})", context.Request.Path, traceId);
                statusCode = StatusCodes.Status500InternalServerError;
                problem = new ProblemDetails
                {
                    Type = "https://sscpi.pnsr.gob.pe/errors/internal-server-error",
                    Title = "Error interno del servidor",
                    Status = statusCode,
                    Detail = "Ocurrió un error inesperado procesando la solicitud.",
                    Instance = context.Request.Path
                };
                break;
        }

        problem.Extensions["traceId"] = traceId;
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    private static bool IsFileSystemPermissionError(UnauthorizedAccessException ex) =>
        (ex.TargetSite?.DeclaringType?.Namespace?.StartsWith("System.IO", StringComparison.Ordinal) ?? false)
        || ex.Message.Contains("Access to the path", StringComparison.OrdinalIgnoreCase)
        || ex.Message.Contains("Acceso denegado a la ruta", StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// Audita en [Aud].[AccesosDenegados] todo 403 emitido por ASP.NET Core Authorization Policies.
/// </summary>
public sealed class ForbiddenAuditAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            var missingPerm = policy.Requirements
                .OfType<Microsoft.AspNetCore.Authorization.Infrastructure.ClaimsAuthorizationRequirement>()
                .FirstOrDefault(r => r.ClaimType == "perm")?
                .AllowedValues?.FirstOrDefault();

            try
            {
                var adminAud = context.RequestServices.GetService<IAdminAuditoriaService>();
                if (adminAud is not null)
                    await adminAud.LogAccesoDenegadoAsync(context.Request.Path, context.Request.Method, missingPerm, context.RequestAborted);
            }
            catch { /* no bloquear respuesta 403 */ }
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }
}

/// <summary>
/// Soporte de cabecera Idempotency-Key en POST críticos para evitar duplicidad de mutaciones.
/// </summary>
public sealed class IdempotencyMiddleware(RequestDelegate next, IMemoryCache cache)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!HttpMethods.IsPost(context.Request.Method)
            || !context.Request.Headers.TryGetValue("Idempotency-Key", out var keyValues)
            || string.IsNullOrWhiteSpace(keyValues.FirstOrDefault()))
        {
            await next(context);
            return;
        }

        var cacheKey = $"IDEMP:{context.Request.Path}:{keyValues.First()}";
        if (cache.TryGetValue(cacheKey, out (int StatusCode, string ContentType, byte[] Body) cached))
        {
            context.Response.StatusCode = cached.StatusCode;
            context.Response.ContentType = cached.ContentType;
            await context.Response.Body.WriteAsync(cached.Body);
            return;
        }

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        await next(context);

        buffer.Position = 0;
        var bytes = buffer.ToArray();
        if (context.Response.StatusCode is >= 200 and < 300)
        {
            cache.Set(cacheKey, (context.Response.StatusCode, context.Response.ContentType ?? "application/json", bytes), TimeSpan.FromMinutes(10));
        }

        await originalBody.WriteAsync(bytes);
        context.Response.Body = originalBody;
    }
}

/// <summary>
/// Cabeceras de seguridad HTTP (OWASP) y no-cache en rutas de autenticación/auditoría.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";

            if (context.Request.Path.StartsWithSegments("/api/v1/auth")
                || context.Request.Path.StartsWithSegments("/api/v1/auditoria"))
            {
                headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
                headers["Pragma"] = "no-cache";
            }
            return Task.CompletedTask;
        });

        await next(context);
    }
}

/// <summary>
/// Registro estructurado por petición HTTP con tiempo de respuesta, CorrelationId y usuario.
/// </summary>
public sealed class RequestAuditLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestAuditLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var start = TimeProvider.System.GetTimestamp();
        await next(context);
        var elapsed = TimeProvider.System.GetElapsedTime(start);

        var corrId = context.Items.TryGetValue("CorrelationId", out var c) ? c?.ToString() : context.TraceIdentifier;
        var userId = context.User.Identity?.IsAuthenticated == true
            ? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            : "anon";

        logger.LogInformation(
            "HTTP {Method} {Path} => {StatusCode} en {ElapsedMs:0.0} ms | User={UserId} | CorrelationId={CorrelationId}",
            context.Request.Method,
            context.Request.Path.Value,
            context.Response.StatusCode,
            elapsed.TotalMilliseconds,
            userId,
            corrId);
    }
}
