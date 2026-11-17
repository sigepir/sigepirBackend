// ============================================================================
// Archivo: Program.cs
// Capa:    PNSR.SGPI.Api (Punto de entrada)
// Descripción: Configuración principal de la aplicación .NET 10.
//              Utiliza Minimal Hosting Model con Controllers.
//              Incluye: CORS para Angular, Swagger con JWT, autenticación
//              y registro de servicios de infraestructura.
// ============================================================================

using Microsoft.OpenApi;
using PNSR.SGPI.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// =============================================================================
// 1. REGISTRO DE SERVICIOS
// =============================================================================

// Agrega los controladores MVC al contenedor de servicios
builder.Services.AddControllers();

// Agrega los servicios de la capa de infraestructura (DbContext, JWT, HttpClients)
builder.Services.AddInfrastructure(builder.Configuration);

// =============================================================================
// 2. CONFIGURACIÓN DE CORS — Permite peticiones desde el frontend Angular
// =============================================================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDevPolicy", policy =>
    {
        policy
            .WithOrigins("http://localhost:4200")  // Origen del frontend Angular
            .AllowAnyHeader()                      // Permite cualquier cabecera (Authorization, Content-Type, etc.)
            .AllowAnyMethod()                      // Permite todos los métodos HTTP (GET, POST, PUT, DELETE, etc.)
            .AllowCredentials();                   // Permite el envío de cookies y credenciales
    });
});

// =============================================================================
// 3. CONFIGURACIÓN DE SWAGGER / OPENAPI CON SOPORTE JWT
// =============================================================================
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    // Información general del API para la documentación de Swagger
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PNSR SGPI — API de Seguimiento de Proyectos de Inversión",
        Version = "v1",
        Description = "API del Sistema de Seguimiento y Control de Proyectos de Inversión " +
                      "del Programa Nacional de Saneamiento Rural (PNSR) — " +
                      "Ministerio de Vivienda, Construcción y Saneamiento.",
        Contact = new OpenApiContact
        {
            Name = "Equipo PNSR - Oficina de Tecnologías de la Información",
            Email = "soporte.sgpi@pnsr.gob.pe"
        }
    });

    // Esquema de seguridad JWT Bearer para el botón de autorización en Swagger
    var jwtSecurityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Ingrese el token JWT con el prefijo Bearer.\n\nEjemplo: **Bearer eyJhbGciOiJIUzI1NiIs...**",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    };

    // Registra el esquema de seguridad en Swagger con identificador "Bearer"
    options.AddSecurityDefinition("Bearer", jwtSecurityScheme);

    // Aplica el esquema de seguridad globalmente a todos los endpoints.
    // Swashbuckle v11 requiere un Func<OpenApiDocument, OpenApiSecurityRequirement>.
    options.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer"), new List<string>() }
    });
});

// =============================================================================
// CONSTRUCCIÓN DE LA APLICACIÓN
// =============================================================================
var app = builder.Build();

// =============================================================================
// 4. CONFIGURACIÓN DEL PIPELINE DE MIDDLEWARE
// =============================================================================

// Habilita Swagger solo en entorno de desarrollo
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "PNSR SGPI API v1");
        options.DocumentTitle = "SGPI — Documentación del API";
    });
}

// Redirige las peticiones HTTP a HTTPS
app.UseHttpsRedirection();

// Aplica la política de CORS configurada para Angular
app.UseCors("AngularDevPolicy");

// Middleware de autenticación — valida el token JWT en cada petición
app.UseAuthentication();

// Middleware de autorización — verifica permisos y roles
app.UseAuthorization();

// Mapea los controladores MVC al pipeline de rutas
app.MapControllers();

// =============================================================================
// INICIO DE LA APLICACIÓN
// =============================================================================
app.Run();
