using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Application.Security;
using PNSR.SGPI.Application.Validators;
using PNSR.SGPI.Domain.Services;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.ExternalServices;
using PNSR.SGPI.Infrastructure.ExternalServices.Email;
using PNSR.SGPI.Infrastructure.ExternalServices.Ssp;
using PNSR.SGPI.Infrastructure.Persistence;
using PNSR.SGPI.Infrastructure.Persistence.Interceptors;
using PNSR.SGPI.Infrastructure.Services;

namespace PNSR.SGPI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddMemoryCache();

        // 1. Servicios puros de Dominio
        services.AddSingleton<RiskScoringService>();
        services.AddSingleton<ProjectProjectionService>();
        services.AddSingleton<AlertEvaluationService>();
        services.AddSingleton<ProgressReconciliationService>();
        services.AddSingleton<PasswordPolicyValidator>();

        // 2. FluentValidation (capa Application)
        services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

        // 3. Interceptores MVCS + DbContext SQL Server (BD_SIGEPIR)
        services.AddScoped<SoftDeleteSaveChangesInterceptor>();
        services.AddScoped<AuditFieldsSaveChangesInterceptor>();
        services.AddScoped<AuditEventSaveChangesInterceptor>();
        services.AddSingleton<IPnsrMonitoreoCacheInvalidator, PnsrMonitoreoCacheInvalidator>();
        services.AddSingleton<PnsrMonitoreoCacheInvalidationInterceptor>();

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.UseSqlServer(
                configuration.GetConnectionString("SqlServerConnection"),
                sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(3, TimeSpan.FromSeconds(10), null);
                    sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                });

            options.AddInterceptors(
                sp.GetRequiredService<SoftDeleteSaveChangesInterceptor>(),
                sp.GetRequiredService<AuditFieldsSaveChangesInterceptor>(),
                sp.GetRequiredService<AuditEventSaveChangesInterceptor>(),
                sp.GetRequiredService<PnsrMonitoreoCacheInvalidationInterceptor>());
        });

        // 4. Autenticación JWT Bearer + Políticas RBAC por permiso atómico
        var jwtSettings = configuration.GetSection("JwtSettings").Get<JwtSettings>()
            ?? throw new InvalidOperationException("La sección 'JwtSettings' no está configurada en el appsettings.");

        var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
        if (!envName.Equals("Development", StringComparison.OrdinalIgnoreCase)
            && (string.IsNullOrWhiteSpace(jwtSettings.SecretKey)
                || jwtSettings.SecretKey.Contains("CAMBIAR_EN_PRODUCCION", StringComparison.OrdinalIgnoreCase)
                || jwtSettings.SecretKey.Length < 32))
        {
            throw new InvalidOperationException(
                "JwtSettings:SecretKey no puede usar un valor placeholder ni tener menos de 32 caracteres fuera de Development.");
        }

        services.AddSingleton(jwtSettings);

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = !envName.Equals("Development", StringComparison.OrdinalIgnoreCase);
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1)
            };
            options.Events = new JwtBearerEvents
            {
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    var traceId = context.HttpContext.Items.TryGetValue("CorrelationId", out var c)
                        ? c?.ToString() : context.HttpContext.TraceIdentifier;
                    var problem = new ProblemDetails
                    {
                        Type = "https://sigepir.pnsr.gob.pe/errors/unauthorized",
                        Title = "No autorizado",
                        Status = StatusCodes.Status401Unauthorized,
                        Detail = "Token de autenticación ausente, inválido o expirado.",
                        Instance = context.HttpContext.Request.Path
                    };
                    problem.Extensions["errorCode"] = "NO_AUTORIZADO";
                    problem.Extensions["traceId"] = traceId;
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/problem+json";
                    await context.Response.WriteAsync(JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                },
                OnForbidden = async context =>
                {
                    var traceId = context.HttpContext.Items.TryGetValue("CorrelationId", out var c)
                        ? c?.ToString() : context.HttpContext.TraceIdentifier;
                    var problem = new ProblemDetails
                    {
                        Type = "https://sigepir.pnsr.gob.pe/errors/forbidden",
                        Title = "Acceso denegado",
                        Status = StatusCodes.Status403Forbidden,
                        Detail = "No cuenta con permisos suficientes para ejecutar esta operación.",
                        Instance = context.HttpContext.Request.Path
                    };
                    problem.Extensions["errorCode"] = "PERMISO_INSUFICIENTE";
                    problem.Extensions["traceId"] = traceId;
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/problem+json";
                    await context.Response.WriteAsync(JsonSerializer.Serialize(problem, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                }
            };
        });

        var authBuilder = services.AddAuthorizationBuilder();
        foreach (var perm in PermissionCodes.All)
        {
            authBuilder.AddPolicy(perm, policy => policy.RequireClaim("perm", perm));
        }

        // 5. Clientes HTTP externos (D1 SSP, D2 Datos Abiertos MEF, OECE/SEACE)
        var externalApis = configuration.GetSection("ExternalApis").Get<ExternalApiSettings>()
            ?? new ExternalApiSettings
            {
                SeaceUrl = "https://contratacionesabiertas.oece.gob.pe/api/v1/",
                SsiMefUrl = "https://api.datosabiertos.mef.gob.pe/",
                SspMvcsUrl = "https://api.vivienda.gob.pe/ssp/v1/"
            };
        services.AddSingleton(externalApis);

        services.AddHttpClient("SeaceClient", c =>
        {
            c.BaseAddress = new Uri(externalApis.SeaceUrl);
            c.DefaultRequestHeaders.Add("Accept", "application/json");
            c.Timeout = TimeSpan.FromSeconds(120);
        });
        services.AddHttpClient("MefDatosAbiertosClient", c =>
        {
            c.BaseAddress = new Uri(externalApis.MefDatosAbiertosUrl);
            c.DefaultRequestHeaders.Add("Accept", "application/json");
            c.Timeout = TimeSpan.FromSeconds(60);
        });
        services.AddHttpClient("InvierteSsiWsClient", c =>
        {
            c.BaseAddress = new Uri(externalApis.InvierteWsUrl);
            c.DefaultRequestHeaders.Add("Accept", "application/json, text/javascript, */*; q=0.01");
            c.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
            c.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131.0.0.0 Safari/537.36");
            c.DefaultRequestHeaders.Referrer = new Uri("https://ofi5.mef.gob.pe/ssi/");
            c.Timeout = TimeSpan.FromSeconds(45);
        });
        services.AddHttpClient("SspMvcsClient", c =>
        {
            c.BaseAddress = new Uri(externalApis.SspMvcsUrl);
            c.DefaultRequestHeaders.Add("Accept", "application/json");
            c.Timeout = TimeSpan.FromSeconds(30);
        });

        // 6. Puertos de integración y adaptadores (SSP-MVCS como única fuente oficial de proyectos)
        services.AddScoped<ISspClient, SspMonitoreoSspClient>();

        services.AddScoped<IMefPublicDataClient, MefPublicDataClient>();
        services.AddScoped<IInviertePeClient, InviertePeClient>();
        services.AddScoped<ISeaceClient, SeaceOcdsClient>();
        services.AddScoped<ICurvaSOficialClient, CurvaSOficialAdapter>();
        services.AddScoped<IValorizacionesExternasClient, SspValorizacionesAdapter>();
        services.AddScoped<IDestrabeFuenteExterna, DestrabeFuenteExternaAdapter>();
        services.Configure<OgeiDataViewsOptions>(configuration.GetSection(OgeiDataViewsOptions.SectionName));
        services.AddScoped<OgeiSqlViewsClient>();
        services.AddScoped<ISiafOgeiViewClient>(sp => sp.GetRequiredService<OgeiSqlViewsClient>());
        services.AddScoped<ISigaOgeiViewClient>(sp => sp.GetRequiredService<OgeiSqlViewsClient>());
        services.AddScoped<IPnsrMonitoreoService, PnsrMonitoreoService>();

        services.Configure<FileStorageOptions>(configuration.GetSection(FileStorageOptions.SectionName));
        var fileStorageOptions = configuration.GetSection(FileStorageOptions.SectionName).Get<FileStorageOptions>() ?? new FileStorageOptions();
        services.AddHttpClient("GoogleDriveClient", c =>
        {
            c.Timeout = TimeSpan.FromSeconds(Math.Clamp(fileStorageOptions.GoogleDrive.TimeoutSeconds, 15, 300));
        });

        var storageProvider = fileStorageOptions.Provider ?? "LOCAL_DEV";
        if (storageProvider.Equals("GOOGLE_DRIVE", StringComparison.OrdinalIgnoreCase))
            services.AddSingleton<IFileStorage, GoogleDriveFileStorage>();
        else
            services.AddSingleton<IFileStorage, LocalDevFileStorage>();

        services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
        var aiOpts = configuration.GetSection(AiOptions.SectionName).Get<AiOptions>() ?? new AiOptions();
        services.AddHttpClient("AiAdvisorClient", c =>
        {
            c.Timeout = TimeSpan.FromSeconds(Math.Clamp(aiOpts.TimeoutSeconds, 5, 90));
        });
        services.AddScoped<IAiProjectAdvisorClient, AiProjectAdvisorClient>();

        services.AddSingleton<IDocumentGenerator, DocumentGenerator>();

        // 6.1 Correo electrónico institucional MVCS/PNSR y plantillas HTML
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddSingleton<IMvcsEmailTemplateBuilder, MvcsEmailTemplateBuilder>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();

        // 7. Servicios de aplicación respaldados por EF Core
        services.AddScoped<IParameterCache, ParameterCacheService>();
        services.AddScoped<IdentityAndAuthService>();
        services.AddScoped<IIdentityProvider>(sp => sp.GetRequiredService<IdentityAndAuthService>());
        services.AddScoped<IAuthService>(sp => sp.GetRequiredService<IdentityAndAuthService>());

        services.AddScoped<CatalogoAndParametroService>();
        services.AddScoped<ICatalogoQueryService>(sp => sp.GetRequiredService<CatalogoAndParametroService>());
        services.AddScoped<IParametroService>(sp => sp.GetRequiredService<CatalogoAndParametroService>());

        services.AddScoped<ProyectoAndSeguimientoService>();
        services.AddScoped<IProyectoService>(sp => sp.GetRequiredService<ProyectoAndSeguimientoService>());
        services.AddScoped<ISeguimientoService>(sp => sp.GetRequiredService<ProyectoAndSeguimientoService>());

        services.AddScoped<IRiesgoService, RiesgoService>();
        services.AddScoped<ICompromisoService, CompromisoService>();
        services.AddScoped<IPriorizadoService, PriorizadoService>();

        services.AddScoped<IAlertaService, AlertaService>();
        services.AddScoped<INotificacionService, NotificacionService>();
        services.AddScoped<IReporteService, ReporteService>();
        services.AddScoped<IArchivoService, ArchivoService>();
        services.AddScoped<ISincronizacionService, SincronizacionService>();
        services.AddScoped<IAdminAuditoriaService, AdminAuditoriaService>();
        services.AddScoped<IEquipoDestrabeService, EquipoDestrabeService>();

        // 8. Integración oficial API Monitoreo SSP-MVCS (tipos 1..10, token thread-safe y sincronización paginada)
        services.AddSspMonitoreoIntegration(configuration);

        // 9. Job periódico de alertas e integridad de archivos Drive
        services.AddHostedService<SscpiMaintenanceBackgroundService>();

        return services;
    }

    /// <summary>
    /// Registra <see cref="SspOptions"/> (vía IOptions), el proveedor thread-safe de JWT
    /// (<see cref="ISspTokenProvider"/>), el Typed HttpClient <see cref="ISspMonitoreoClient"/>
    /// y el servicio de sincronización paginada <see cref="ISspSincronizacionService"/>.
    /// </summary>
    public static IServiceCollection AddSspMonitoreoIntegration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SspOptions>(configuration.GetSection(SspOptions.SectionName));

        var sspOptions = configuration.GetSection(SspOptions.SectionName).Get<SspOptions>() ?? new SspOptions();
        var normalizedBaseUrl = sspOptions.BaseUrl.TrimEnd('/') + "/";
        var timeout = TimeSpan.FromSeconds(Math.Clamp(sspOptions.TimeoutSeconds, 5, 180));

        // Cliente HTTP dedicado para POST /api/v1/auth/login (evita recursión con el cliente autenticado)
        services.AddHttpClient(SspTokenProvider.AuthHttpClientName, client =>
        {
            client.BaseAddress = new Uri(normalizedBaseUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = timeout;
        })
        .ConfigurePrimaryHttpMessageHandler(() => CreateSspSocketsHttpHandler(sspOptions));

        // Singleton: comparte la caché del JWT y el SemaphoreSlim entre todos los requests concurrentes
        services.AddSingleton<ISspTokenProvider, SspTokenProvider>();

        // Typed HttpClient para GET /api/v1/pnsr/monitoreo (tipos 1 al 10) con descompresión gzip/br automática
        services.AddHttpClient<ISspMonitoreoClient, SspMonitoreoHttpClient>(client =>
        {
            client.BaseAddress = new Uri(normalizedBaseUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = timeout;
        })
        .ConfigurePrimaryHttpMessageHandler(() => CreateSspSocketsHttpHandler(sspOptions));

        services.AddScoped<ISspSincronizacionService, SspSincronizacionService>();

        return services;
    }

    internal static SocketsHttpHandler CreateSspSocketsHttpHandler(SspOptions sspOptions)
    {
        var fallbackIps = (sspOptions.FallbackIps ?? [])
            .Select(raw => IPAddress.TryParse(raw?.Trim(), out var ip) ? ip : null)
            .Where(ip => ip is not null)
            .Cast<IPAddress>()
            .Distinct()
            .ToArray();

        var sspHost = Uri.TryCreate(sspOptions.BaseUrl, UriKind.Absolute, out var baseUri)
            ? baseUri.Host
            : string.Empty;

        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            ConnectTimeout = TimeSpan.FromSeconds(15)
        };

        if (fallbackIps.Length == 0 || string.IsNullOrWhiteSpace(sspHost))
            return handler;

        handler.ConnectCallback = async (context, ct) =>
        {
            var host = context.DnsEndPoint.Host;
            var port = context.DnsEndPoint.Port;

            var candidates = new List<(IPAddress Ip, TimeSpan Timeout)>();
            try
            {
                var dnsIps = await Dns.GetHostAddressesAsync(host, ct);
                // 1) Primero IPs públicas resueltas por DNS
                foreach (var ip in dnsIps.Where(ip => !IsPrivateIpv4(ip)))
                    candidates.Add((ip, TimeSpan.FromSeconds(10)));
                // 2) Luego IPs privadas (timeout corto de 2.5s para no colgar si no hay ruta interna)
                foreach (var ip in dnsIps.Where(IsPrivateIpv4))
                    candidates.Add((ip, TimeSpan.FromMilliseconds(2500)));
            }
            catch (SocketException)
            {
                // Si el DNS falla por completo, pasamos directo a FallbackIps
            }

            // 3) Respaldo WAF público solo para el host SSP configurado (mantiene TLS SNI y Host intactos)
            if (string.Equals(host, sspHost, StringComparison.OrdinalIgnoreCase))
            {
                var seen = candidates.Select(c => c.Ip).ToHashSet();
                foreach (var fallbackIp in fallbackIps)
                {
                    if (seen.Add(fallbackIp))
                        candidates.Add((fallbackIp, TimeSpan.FromSeconds(10)));
                }
            }

            Exception? lastError = null;
            foreach (var (ip, connectTimeout) in candidates)
            {
                var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                {
                    NoDelay = true
                };
                try
                {
                    using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    attemptCts.CancelAfter(connectTimeout);
                    await socket.ConnectAsync(ip, port, attemptCts.Token);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    socket.Dispose();
                    lastError = ex;
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }

            throw lastError ?? new SocketException((int)SocketError.HostUnreachable);
        };

        return handler;
    }

    internal static bool IsPrivateIpv4(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        if (ip.AddressFamily != AddressFamily.InterNetwork)
            return false;

        var b = ip.GetAddressBytes();
        return b[0] == 10
            || (b[0] == 172 && b[1] is >= 16 and <= 31)
            || (b[0] == 192 && b[1] == 168)
            || (b[0] == 169 && b[1] == 254);
    }
}
