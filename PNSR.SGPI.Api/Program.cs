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
using PNSR.SGPI.Api.Middleware;
using PNSR.SGPI.Api.Services;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Infrastructure;
using PNSR.SGPI.Infrastructure.Persistence;
using PNSR.SGPI.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// 0. Archivo externo opcional de secretos (ideal para IIS en QAS/PROD fuera de la carpeta de publicación)
// Las variables de entorno del sistema / IIS se re-aplican encima para mantener la máxima prioridad.
var externalSecretsFile = builder.Configuration["SIGEPIR_SECRETS_FILE"]
    ?? Environment.GetEnvironmentVariable("SIGEPIR_SECRETS_FILE");
if (!string.IsNullOrWhiteSpace(externalSecretsFile) && File.Exists(externalSecretsFile))
{
    builder.Configuration.AddJsonFile(externalSecretsFile, optional: true, reloadOnChange: true);
    builder.Configuration.AddEnvironmentVariables();
}

// 1. Servicios Web API, ProblemDetails (RFC 9457), HealthChecks y Contexto de Usuario
builder.Services.AddHttpContextAccessor();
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
var allowedCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendCorsPolicy", policy =>
    {
        policy
            .WithOrigins(allowedCorsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("X-Correlation-Id", "X-Verification-Code", "X-Content-Sha256", "ETag", "X-Data-Source", "X-Ssp-Updated-At", "X-Total-Count", "Server-Timing")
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
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<RequestAuditLoggingMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    await DevDatabaseBootstrap.SeedDevelopmentDataAsync(app.Services);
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

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseCors("FrontendCorsPolicy");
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
