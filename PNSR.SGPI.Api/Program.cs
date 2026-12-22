using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using PNSR.SGPI.Api.Logging;
using PNSR.SGPI.Api.Middleware;
using PNSR.SGPI.Api.Services;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure;
using PNSR.SGPI.Infrastructure.Persistence;
using PNSR.SGPI.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Servicios Web API, ProblemDetails (RFC 9457), HealthChecks, Logging diario rotativo y Contexto de Usuario
builder.Services.AddHttpContextAccessor();
builder.Services.Configure<FileLoggingOptions>(builder.Configuration.GetSection(FileLoggingOptions.SectionName));
builder.Services.AddSingleton<ILoggerProvider, DailyRollingFileLoggerProvider>();
builder.Services.AddScoped<ICurrentUserService, HttpCurrentUserService>();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ForbiddenAuditAuthorizationMiddlewareResultHandler>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(["application/json", "application/geo+json"]);
});
builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>("sqlserver");

// Rate limiting contra fuerza bruta en /auth/* y protección general de API
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        var traceId = context.HttpContext.Items.TryGetValue("CorrelationId", out var c)
            ? c?.ToString() : context.HttpContext.TraceIdentifier;
        var problem = new ProblemDetails
        {
            Type = "https://sigepir.pnsr.gob.pe/errors/rate-limit-exceeded",
            Title = "Demasiadas solicitudes",
            Status = StatusCodes.Status429TooManyRequests,
            Detail = "Se superó el límite de solicitudes permitidas. Intente nuevamente en unos segundos.",
            Instance = context.HttpContext.Request.Path
        };
        problem.Extensions["errorCode"] = "LIMITE_SOLICITUDES";
        problem.Extensions["traceId"] = traceId;
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "application/problem+json";
        await context.HttpContext.Response.WriteAsync(
            JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            token);
    };
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.PermitLimit = 15;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        httpContext.Request.Path.StartsWithSegments("/health")
            ? RateLimitPartition.GetNoLimiter("health")
            : RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 300,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
});

// 2. Infraestructura Clean Architecture (EF Core 5 esquemas MVCS, RBAC, Puertos externos)
builder.Services.AddInfrastructure(builder.Configuration);

// 3. CORS para el frontend Angular 22 (configurable por ambiente vía Cors:AllowedOrigins)
var rawCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200", "http://192.168.74.12"];
var allowedCorsOrigins = rawCorsOrigins
    .Where(o => !string.IsNullOrWhiteSpace(o))
    .Select(o => Uri.TryCreate(o.Trim(), UriKind.Absolute, out var u) ? $"{u.Scheme}://{u.Authority}" : o.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCorsPolicy", policy =>
    {
        policy
            .WithOrigins(allowedCorsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("X-Correlation-Id", "X-Verification-Code", "X-Content-Sha256", "ETag", "X-Data-Source", "X-Ssp-Updated-At", "X-Ssp-Next-Update-At", "X-Total-Count", "Server-Timing")
            .AllowCredentials();
    });
});

// 4. OpenAPI / Swagger con soporte JWT Bearer
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PNSR SIGEPIR — API de Seguimiento de Proyectos de Inversión y Riesgos",
        Version = "v1",
        Description = "API REST (/api/v1) de SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos del PNSR (MVCS — RD N.° 001-2023-VIVIENDA/OGEI)."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Pegue únicamente el token JWT obtenido en /api/v1/auth/login (Swagger agregará el prefijo 'Bearer ' automáticamente).",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", document), [] }
    });

    // Incluir comentarios XML del proyecto API y Application en Swagger UI
    var apiXml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(apiXml))
        options.IncludeXmlComments(apiXml, includeControllerXmlComments: true);

    var appXml = Path.Combine(AppContext.BaseDirectory, "PNSR.SGPI.Application.xml");
    if (File.Exists(appXml))
        options.IncludeXmlComments(appXml);
});

var app = builder.Build();

// 5. Pipeline HTTP
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});
// CORS debe ir ANTES de GlobalExceptionMiddleware, RateLimiter y HttpsRedirection
// para que incluso las respuestas 401/403/429/500 incluyan Access-Control-Allow-Origin.
app.UseCors("FrontendCorsPolicy");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<RequestAuditLoggingMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    await DevDatabaseBootstrap.SeedDevelopmentDataAsync(app.Services);
}
else
{
    var startupLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("SigepirStartup");
    var sqlConn = app.Configuration.GetConnectionString("SqlServerConnection") ?? string.Empty;
    var jwtSecret = app.Configuration["JwtSettings:SecretKey"] ?? string.Empty;
    if (sqlConn.Contains("CAMBIAR_EN_", StringComparison.OrdinalIgnoreCase))
        startupLogger.LogCritical("SEGURIDAD/CONFIG: ConnectionStrings:SqlServerConnection aún contiene un valor de plantilla en ambiente {Env}. Configure appsettings.{Env}.json o variables de entorno IIS.", app.Environment.EnvironmentName, app.Environment.EnvironmentName);
    if (jwtSecret.Contains("CAMBIAR_EN_", StringComparison.OrdinalIgnoreCase) || jwtSecret.Length < 32)
        startupLogger.LogCritical("SEGURIDAD/CONFIG: JwtSettings:SecretKey no está configurado con una clave segura (>=32 caracteres) en ambiente {Env}.", app.Environment.EnvironmentName);
}

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("QAS"))
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "PNSR SIGEPIR API v1");
        options.DocumentTitle = "SIGEPIR — Documentación del API";
        // Evita que Chrome se congele al renderizar payloads grandes (cartera nacional sin paginación)
        options.ConfigObject.AdditionalItems["syntaxHighlight"] = new Dictionary<string, object>
        {
            ["activated"] = false
        };
    });
}

if (app.Environment.IsProduction())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseResponseCompression();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<IdempotencyMiddleware>();

var healthOptions = new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString(), description = e.Value.Description })
        }));
    }
};
app.MapHealthChecks("/health", healthOptions);
app.MapHealthChecks("/health/ready", healthOptions);
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });

app.MapGet("/", (IHostEnvironment env) =>
{
    var showSwagger = env.IsDevelopment() || env.IsEnvironment("QAS");
    var limaTime = TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.UtcNow,
        TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "SA Pacific Standard Time" : "America/Lima"));
    var swaggerItem = showSwagger
        ? """<li><a href="/swagger">/swagger</a> — Documentación OpenAPI</li>"""
        : string.Empty;

    var html = $$"""
<!DOCTYPE html>
<html lang="es">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>SIGEPIR API · PNSR</title>
  <style>
    body { font-family: system-ui, sans-serif; color: #2b3341; max-width: 640px; margin: 3rem auto; padding: 0 1rem; line-height: 1.6; }
    h1 { font-size: 1.35rem; margin-bottom: 0.25rem; }
    p, li { font-size: 0.95rem; }
    a { color: #0b6ac2; }
    hr { border: 0; border-top: 1px solid #dce3ec; margin: 1.25rem 0; }
  </style>
</head>
<body>
  <main>
    <h1>SIGEPIR — Servicio API REST v1</h1>
    <p>Programa Nacional de Saneamiento Rural (PNSR) · MVCS</p>
    <hr />
    <ul>
      <li><strong>Estado:</strong> Operativo (HTTP 200 OK)</li>
      <li><strong>Ambiente:</strong> {{System.Net.WebUtility.HtmlEncode(env.EnvironmentName)}}</li>
      <li><strong>Ruta base API:</strong> /api/v1</li>
      <li><strong>Hora del servidor (Lima):</strong> {{limaTime:yyyy-MM-dd HH:mm:ss}}</li>
    </ul>
    <p><strong>Endpoints de verificación:</strong></p>
    <ul>
      <li><a href="/health/live">/health/live</a> — Estado del servicio</li>
      <li><a href="/health/ready">/health/ready</a> — Disponibilidad de base de datos</li>
      {{swaggerItem}}
    </ul>
    <hr />
    <p>Este servidor aloja únicamente el Backend API REST de SIGEPIR.</p>
  </main>
</body>
</html>
""";
    return Results.Content(html, "text/html; charset=utf-8");
}).AllowAnonymous().ExcludeFromDescription();

app.MapControllers();

app.Run();

public partial class Program;

file sealed class SqlServerHealthCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy("Base de datos disponible")
            : HealthCheckResult.Unhealthy("Base de datos no disponible");
    }
}
