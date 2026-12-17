using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PNSR.SGPI.Application.Interfaces;
using PNSR.SGPI.Domain.Common;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Aud;
using PNSR.SGPI.Domain.Entities.Cfg;
using PNSR.SGPI.Domain.Entities.Ext;
using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Infrastructure.Persistence.Configurations;
using PNSR.SGPI.Infrastructure.Persistence.Converters;

namespace PNSR.SGPI.Infrastructure.Persistence;

/// <summary>
/// Contexto EF Core alineado 1:1 a BD_SSCPI (76 tablas + 1 vista en 5 esquemas MVCS: Sec, Cfg, Ext, App, Aud).
/// Aplica ValueConverter global bool ↔ CHAR(1) ('S'/'N') y Global Query Filters de borrado lógico y alcance por unidad.
/// </summary>
public class ApplicationDbContext : DbContext
{
    private readonly ICurrentUserService? _currentUser;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentUserService? currentUser = null)
        : base(options)
    {
        _currentUser = currentUser;
    }

    private bool HasGlobalScope => _currentUser is null || !_currentUser.IsAuthenticated || _currentUser.HasGlobalScope;
    private IReadOnlyCollection<long> AllowedUnitIds => _currentUser?.AllowedUnitIds ?? Array.Empty<long>();

    // =========================================================================
    // [Sec] — 10 tablas
    // =========================================================================
    public DbSet<UnidadOrganica> UnidadesOrganicas => Set<UnidadOrganica>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<PoliticaContrasena> PoliticasContrasena => Set<PoliticaContrasena>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RolPermiso> RolPermisos => Set<RolPermiso>();
    public DbSet<UsuarioRol> UsuarioRoles => Set<UsuarioRol>();
    public DbSet<UsuarioUnidad> UsuarioUnidades => Set<UsuarioUnidad>();
    public DbSet<Menu> Menus => Set<Menu>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();

    // =========================================================================
    // [Cfg] — 28 tablas (22 maestras normalizadas + 6 configuración)
    // =========================================================================
    public DbSet<TipoUnidad> TiposUnidad => Set<TipoUnidad>();
    public DbSet<Ubigeo> Ubigeos => Set<Ubigeo>();
    public DbSet<EtapaProyecto> EtapasProyecto => Set<EtapaProyecto>();
    public DbSet<ModalidadEjecucion> ModalidadesEjecucion => Set<ModalidadEjecucion>();
    public DbSet<EstadoProyecto> EstadosProyecto => Set<EstadoProyecto>();
    public DbSet<MetaPriorizada> MetasPriorizadas => Set<MetaPriorizada>();
    public DbSet<CategoriaRiesgo> CategoriasRiesgo => Set<CategoriaRiesgo>();
    public DbSet<EscalaProbabilidad> EscalasProbabilidad => Set<EscalaProbabilidad>();
    public DbSet<EscalaImpacto> EscalasImpacto => Set<EscalaImpacto>();
    public DbSet<NivelRiesgo> NivelesRiesgo => Set<NivelRiesgo>();
    public DbSet<EstadoRiesgo> EstadosRiesgo => Set<EstadoRiesgo>();
    public DbSet<EstrategiaRiesgo> EstrategiasRiesgo => Set<EstrategiaRiesgo>();
    public DbSet<ComponenteObra> ComponentesObra => Set<ComponenteObra>();
    public DbSet<OrigenRiesgo> OrigenesRiesgo => Set<OrigenRiesgo>();
    public DbSet<TipoAlerta> TiposAlerta => Set<TipoAlerta>();
    public DbSet<TipoEvidencia> TiposEvidencia => Set<TipoEvidencia>();
    public DbSet<FormatoReporte> FormatosReporte => Set<FormatoReporte>();
    public DbSet<TipoExportacion> TiposExportacion => Set<TipoExportacion>();
    public DbSet<MecanismoFuente> MecanismosFuente => Set<MecanismoFuente>();
    public DbSet<EstadoLote> EstadosLote => Set<EstadoLote>();
    public DbSet<EstadoConciliacion> EstadosConciliacion => Set<EstadoConciliacion>();
    public DbSet<AccionPriorizacion> AccionesPriorizacion => Set<AccionPriorizacion>();
    public DbSet<Parametro> Parametros => Set<Parametro>();
    public DbSet<ParametroHistorial> ParametroHistoriales => Set<ParametroHistorial>();
    public DbSet<UmbralRiesgo> UmbralesRiesgo => Set<UmbralRiesgo>();
    public DbSet<AnticipacionAlerta> AnticipacionesAlerta => Set<AnticipacionAlerta>();
    public DbSet<ReglaAlerta> ReglasAlerta => Set<ReglaAlerta>();
    public DbSet<PlantillaDocumento> PlantillasDocumento => Set<PlantillaDocumento>();
    public DbSet<CalendarioCorte> CalendariosCorte => Set<CalendarioCorte>();

    // =========================================================================
    // [Ext] — 10 tablas
    // =========================================================================
    public DbSet<Fuente> Fuentes => Set<Fuente>();
    public DbSet<SecretoReferencia> SecretoReferencias => Set<SecretoReferencia>();
    public DbSet<MapeoCampo> MapeoCampos => Set<MapeoCampo>();
    public DbSet<TrabajoSincronizacion> TrabajosSincronizacion => Set<TrabajoSincronizacion>();
    public DbSet<LoteCarga> LotesCarga => Set<LoteCarga>();
    public DbSet<ErrorCarga> ErroresCarga => Set<ErrorCarga>();
    public DbSet<CacheSspProyecto> CacheSspProyectos => Set<CacheSspProyecto>();
    public DbSet<CacheSspMonitoreoRaw> CacheSspMonitoreoRaw => Set<CacheSspMonitoreoRaw>();
    public DbSet<CacheMefPresupuesto> CacheMefPresupuestos => Set<CacheMefPresupuesto>();
    public DbSet<CacheCurvaSOficial> CacheCurvaSOficiales => Set<CacheCurvaSOficial>();
    public DbSet<StagingCarga> StagingCargas => Set<StagingCarga>();

    // =========================================================================
    // [App] — 25 tablas + 1 vista consolidada
    // =========================================================================
    public DbSet<Archivo> Archivos => Set<Archivo>();
    public DbSet<ProyectoGestion> ProyectoGestiones => Set<ProyectoGestion>();
    public DbSet<ProyectoConsolidadoView> ProyectosConsolidados => Set<ProyectoConsolidadoView>();
    public DbSet<ProyeccionFinanciera> ProyeccionesFinancieras => Set<ProyeccionFinanciera>();
    public DbSet<Hito> Hitos => Set<Hito>();
    public DbSet<HitoReprogramacion> HitoReprogramaciones => Set<HitoReprogramacion>();
    public DbSet<SeguimientoSemanal> SeguimientosSemanales => Set<SeguimientoSemanal>();
    public DbSet<SeguimientoHito> SeguimientoHitos => Set<SeguimientoHito>();
    public DbSet<RevisionRiesgo> RevisionesRiesgo => Set<RevisionRiesgo>();
    public DbSet<Priorizacion> Priorizaciones => Set<Priorizacion>();
    public DbSet<PriorizacionHistorial> PriorizacionHistoriales => Set<PriorizacionHistorial>();
    public DbSet<ContrasteFuente> ContrastesFuente => Set<ContrasteFuente>();
    public DbSet<Riesgo> Riesgos => Set<Riesgo>();
    public DbSet<RiesgoCategoria> RiesgoCategorias => Set<RiesgoCategoria>();
    public DbSet<RiesgoHistorial> RiesgoHistoriales => Set<RiesgoHistorial>();
    public DbSet<PlanAccion> PlanAcciones => Set<PlanAccion>();
    public DbSet<PlanAccionEvidencia> PlanAccionEvidencias => Set<PlanAccionEvidencia>();
    public DbSet<RiesgoSugerencia> RiesgoSugerencias => Set<RiesgoSugerencia>();
    public DbSet<Compromiso> Compromisos => Set<Compromiso>();
    public DbSet<CompromisoHistorial> CompromisoHistoriales => Set<CompromisoHistorial>();
    public DbSet<CompromisoEvidencia> CompromisoEvidencias => Set<CompromisoEvidencia>();
    public DbSet<Alerta> Alertas => Set<Alerta>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<NotificacionLectura> NotificacionLecturas => Set<NotificacionLectura>();
    public DbSet<GeneracionAyudaMemoria> GeneracionesAyudaMemoria => Set<GeneracionAyudaMemoria>();
    public DbSet<Exportacion> Exportaciones => Set<Exportacion>();
    public DbSet<CorteCerrado> CortesCerrados => Set<CorteCerrado>();
    public DbSet<ProyeccionMensual> ProyeccionesMensuales => Set<ProyeccionMensual>();
    public DbSet<ProyeccionMensualSemana> ProyeccionMensualSemanas => Set<ProyeccionMensualSemana>();
    public DbSet<CartaFianza> CartasFianza => Set<CartaFianza>();
    public DbSet<Valorizacion> Valorizaciones => Set<Valorizacion>();
    public DbSet<DestrabeFicha> DestrabeFichas => Set<DestrabeFicha>();
    public DbSet<DestrabeCarga> DestrabeCargas => Set<DestrabeCarga>();

    // =========================================================================
    // [Aud] — 3 tablas
    // =========================================================================
    public DbSet<EventoAuditoria> EventosAuditoria => Set<EventoAuditoria>();
    public DbSet<SesionAuditoria> SesionAuditorias => Set<SesionAuditoria>();
    public DbSet<AccesoDenegado> AccesosDenegados => Set<AccesoDenegado>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Regla MVCS LI-OTI.001 §3.7: todos los booleanos en BD son CHAR(1) ('S'/'N')
        configurationBuilder.Properties<bool>()
            .HaveConversion<SiNoBoolConverter>()
            .HaveColumnType("char(1)");

        configurationBuilder.Properties<DateTimeOffset>()
            .HaveColumnType("datetimeoffset(0)");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ConfigureAllMvcsTables();
        ApplyGlobalQueryFilters(modelBuilder);
    }

    private void ApplyGlobalQueryFilters(ModelBuilder modelBuilder)
    {
        // Filtro global de borrado lógico (!Eliminado) en todas las entidades ILogicalDeletable
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ILogicalDeletable).IsAssignableFrom(entityType.ClrType)
                && entityType.ClrType != typeof(ProyectoGestion)
                && entityType.ClrType != typeof(Riesgo)
                && entityType.ClrType != typeof(SeguimientoSemanal))
            {
                var param = Expression.Parameter(entityType.ClrType, "e");
                var prop = Expression.Property(param, nameof(ILogicalDeletable.Eliminado));
                var filter = Expression.Lambda(Expression.Equal(prop, Expression.Constant(false)), param);
                entityType.SetQueryFilter(filter);
            }
        }

        // Filtros combinados de borrado lógico + alcance transversal por Unidad Orgánica (Sec.UsuarioUnidades)
        modelBuilder.Entity<ProyectoGestion>().HasQueryFilter(e =>
            !e.Eliminado && (HasGlobalScope || AllowedUnitIds.Contains(e.UnidadOrganicaId)));

        modelBuilder.Entity<Riesgo>().HasQueryFilter(e =>
            !e.Eliminado && (HasGlobalScope || (e.ProyectoGestion != null && AllowedUnitIds.Contains(e.ProyectoGestion.UnidadOrganicaId))));

        modelBuilder.Entity<SeguimientoSemanal>().HasQueryFilter(e =>
            !e.Eliminado && (HasGlobalScope || (e.ProyectoGestion != null && AllowedUnitIds.Contains(e.ProyectoGestion.UnidadOrganicaId))));

        modelBuilder.Entity<Alerta>().HasQueryFilter(e =>
            HasGlobalScope || (e.ProyectoGestion != null && AllowedUnitIds.Contains(e.ProyectoGestion.UnidadOrganicaId)));

        modelBuilder.Entity<Exportacion>().HasQueryFilter(e =>
            HasGlobalScope || (e.UnidadOrganicaId.HasValue && AllowedUnitIds.Contains(e.UnidadOrganicaId.Value)));
    }
}
