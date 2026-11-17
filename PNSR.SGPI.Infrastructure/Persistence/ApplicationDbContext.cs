// ============================================================================
// Archivo: ApplicationDbContext.cs
// Capa:    PNSR.SGPI.Infrastructure - Persistencia
// Descripción: Contexto de base de datos de Entity Framework Core configurado
//              para SQL Server 2022. Punto central de acceso a la base de datos
//              del Sistema de Seguimiento y Control de Proyectos de Inversión.
// ============================================================================

using Microsoft.EntityFrameworkCore;

namespace PNSR.SGPI.Infrastructure.Persistence;

/// <summary>
/// Contexto principal de Entity Framework Core para el SGPI.
/// Hereda de DbContext y se configura para conectarse a SQL Server 2022.
/// </summary>
public class ApplicationDbContext : DbContext
{
    /// <summary>
    /// Constructor que recibe las opciones de configuración del DbContext
    /// mediante inyección de dependencias.
    /// </summary>
    /// <param name="options">Opciones de configuración del contexto (cadena de conexión, proveedor, etc.).</param>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // =========================================================================
    // DbSets — Registrar aquí las entidades del dominio conforme se vayan creando.
    // Ejemplo:
    //   public DbSet<ProyectoInversion> ProyectosInversion => Set<ProyectoInversion>();
    // =========================================================================

    /// <summary>
    /// Configuración del modelo de datos mediante Fluent API.
    /// Se aplican las configuraciones de entidad definidas en el ensamblado actual.
    /// </summary>
    /// <param name="modelBuilder">Constructor del modelo de EF Core.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplica todas las configuraciones de entidad (IEntityTypeConfiguration<T>)
        // que se encuentren en este ensamblado de forma automática.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
