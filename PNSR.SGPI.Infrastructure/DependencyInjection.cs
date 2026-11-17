// ============================================================================
// Archivo: DependencyInjection.cs
// Capa:    PNSR.SGPI.Infrastructure
// Descripción: Clase estática con el método de extensión AddInfrastructure que
//              centraliza el registro de todos los servicios de infraestructura:
//              DbContext (SQL Server), autenticación JWT Bearer y clientes HTTP
//              para las APIs externas (SEACE, SSI-MEF, SSP-MVCS).
// ============================================================================

using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PNSR.SGPI.Infrastructure.Configuration;
using PNSR.SGPI.Infrastructure.ExternalServices;
using PNSR.SGPI.Infrastructure.Persistence;
using PNSR.SGPI.Application.Interfaces;

namespace PNSR.SGPI.Infrastructure;

/// <summary>
/// Clase estática que expone el método de extensión para registrar
/// todos los servicios de la capa de infraestructura en el contenedor de DI.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra los servicios de infraestructura: base de datos, autenticación
    /// y clientes HTTP para APIs externas.
    /// </summary>
    /// <param name="services">Colección de servicios del contenedor de DI.</param>
    /// <param name="configuration">Configuración de la aplicación (appsettings).</param>
    /// <returns>La colección de servicios con los registros añadidos.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // =====================================================================
        // 1. CONFIGURACIÓN DE ENTITY FRAMEWORK CORE — SQL SERVER 2022
        // =====================================================================
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("SqlServerConnection"),
                sqlOptions =>
                {
                    // Habilita la resiliencia ante errores transitorios de SQL Server
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(10),
                        errorNumbersToAdd: null);

                    // Especifica el ensamblado donde se encuentran las migraciones
                    sqlOptions.MigrationsAssembly(
                        typeof(ApplicationDbContext).Assembly.FullName);
                }));

        // =====================================================================
        // 2. CONFIGURACIÓN DE AUTENTICACIÓN JWT BEARER
        // =====================================================================

        // Vincula la sección "JwtSettings" del appsettings al record de configuración
        var jwtSettings = configuration
            .GetSection("JwtSettings")
            .Get<JwtSettings>()
            ?? throw new InvalidOperationException(
                "La sección 'JwtSettings' no está configurada en el appsettings.");

        // Registra el record como singleton para inyectarlo donde se necesite
        services.AddSingleton(jwtSettings);

        // Configura la autenticación con esquema JWT Bearer
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false; // En desarrollo; habilitar en producción
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                // Valida la firma del token con la clave secreta
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),

                // Valida el emisor del token
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,

                // Valida la audiencia del token
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,

                // Valida que el token no haya expirado
                ValidateLifetime = true,

                // Tolerancia de tiempo para la expiración (reloj del servidor)
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        });

        // Registra las políticas de autorización
        services.AddAuthorizationBuilder();

        // =====================================================================
        // 3. CONFIGURACIÓN DE CLIENTES HTTP PARA APIS EXTERNAS
        // =====================================================================

        // Vincula la sección "ExternalApis" del appsettings al record de configuración
        var externalApis = configuration
            .GetSection("ExternalApis")
            .Get<ExternalApiSettings>()
            ?? throw new InvalidOperationException(
                "La sección 'ExternalApis' no está configurada en el appsettings.");

        // Registra el record como singleton
        services.AddSingleton(externalApis);

        // Cliente HTTP tipado para el API de SEACE (contrataciones del Estado)
        services.AddHttpClient("SeaceClient", client =>
        {
            client.BaseAddress = new Uri(externalApis.SeaceUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Cliente HTTP tipado para el API de SSI del MEF (seguimiento de inversiones)
        services.AddHttpClient("SsiMefClient", client =>
        {
            client.BaseAddress = new Uri(externalApis.SsiMefUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Cliente HTTP tipado para el API de SSP del MVCS (seguimiento de proyectos)
        services.AddHttpClient("SspMvcsClient", client =>
        {
            client.BaseAddress = new Uri(externalApis.SspMvcsUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Registra la implementación del servicio de integración externa
        services.AddScoped<IExternalIntegrationService, ExternalIntegrationService>();

        return services;
    }
}
