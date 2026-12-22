using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PNSR.SGPI.Domain.Entities.Sec;
using PNSR.SGPI.Domain.Entities.Cfg;
using PNSR.SGPI.Domain.Entities.Ext;
using PNSR.SGPI.Domain.Entities.App;
using PNSR.SGPI.Domain.Entities.Aud;

namespace PNSR.SGPI.Infrastructure.Persistence.Configurations;

internal static class MvcsModelBuilderExtensions
{
    public static void ConfigureAllMvcsTables(this ModelBuilder mb)
    {
        ConfigureSec(mb);
        ConfigureCfg(mb);
        ConfigureExt(mb);
        ConfigureApp(mb);
        ConfigureAud(mb);

        // Regla MVCS: ON DELETE NO ACTION en todas las llaves foráneas (0 ciclos de cascada)
        foreach (var fk in mb.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Concurrencia optimista en VersionRegistro para todas las entidades ISoftDeletableEntity
        foreach (var entityType in mb.Model.GetEntityTypes())
        {
            var versionProp = entityType.FindProperty("VersionRegistro");
            if (versionProp is not null)
            {
                versionProp.IsConcurrencyToken = true;
            }
        }
    }

    private static void ConfigureSec(ModelBuilder mb)
    {
        mb.Entity<UnidadOrganica>(e =>
        {
            e.ToTable("MAE_UnidadesOrganicas", "Sec");
            e.HasKey(x => x.UnidadOrganicaId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.TipoUnidad).WithMany().HasForeignKey(x => x.TipoUnidadId);
            e.HasOne(x => x.UnidadPadre).WithMany(x => x.Subunidades).HasForeignKey(x => x.UnidadOrganicaIdPadre);
        });

        mb.Entity<Usuario>(e =>
        {
            e.ToTable("MAE_Usuarios", "Sec");
            e.HasKey(x => x.UsuarioId);
            e.HasIndex(x => x.Correo).IsUnique();
            e.HasOne(x => x.UnidadOrganica).WithMany().HasForeignKey(x => x.UnidadOrganicaId);
        });

        mb.Entity<PoliticaContrasena>(e =>
        {
            e.ToTable("GEN_PoliticasContrasena", "Sec");
            e.HasKey(x => x.PoliticaContrasenaId);
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        mb.Entity<Rol>(e =>
        {
            e.ToTable("MAE_Roles", "Sec");
            e.HasKey(x => x.RolId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.PoliticaContrasena).WithMany().HasForeignKey(x => x.PoliticaContrasenaId);
        });

        mb.Entity<Permiso>(e =>
        {
            e.ToTable("MAE_Permisos", "Sec");
            e.HasKey(x => x.PermisoId);
            e.HasIndex(x => x.Codigo).IsUnique();
        });

        mb.Entity<RolPermiso>(e =>
        {
            e.ToTable("REL_RolPermisos", "Sec");
            e.HasKey(x => x.RolPermisoId);
            e.HasIndex(x => new { x.RolId, x.PermisoId }).IsUnique();
            e.HasOne(x => x.Rol).WithMany(x => x.RolPermisos).HasForeignKey(x => x.RolId);
            e.HasOne(x => x.Permiso).WithMany().HasForeignKey(x => x.PermisoId);
        });

        mb.Entity<UsuarioRol>(e =>
        {
            e.ToTable("REL_UsuarioRoles", "Sec");
            e.HasKey(x => x.UsuarioRolId);
            e.HasIndex(x => new { x.UsuarioId, x.RolId }).IsUnique();
            e.HasOne(x => x.Usuario).WithMany(x => x.UsuarioRoles).HasForeignKey(x => x.UsuarioId);
            e.HasOne(x => x.Rol).WithMany().HasForeignKey(x => x.RolId);
        });

        mb.Entity<UsuarioUnidad>(e =>
        {
            e.ToTable("REL_UsuarioUnidades", "Sec");
            e.HasKey(x => x.UsuarioUnidadId);
            e.HasIndex(x => new { x.UsuarioId, x.UnidadOrganicaId }).IsUnique();
            e.HasOne(x => x.Usuario).WithMany(x => x.UsuarioUnidades).HasForeignKey(x => x.UsuarioId);
            e.HasOne(x => x.UnidadOrganica).WithMany().HasForeignKey(x => x.UnidadOrganicaId);
        });

        mb.Entity<Menu>(e =>
        {
            e.ToTable("MAE_Menus", "Sec");
            e.HasKey(x => x.MenuId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.MenuPadre).WithMany().HasForeignKey(x => x.MenuIdPadre);
            e.HasOne(x => x.Permiso).WithMany().HasForeignKey(x => x.PermisoId);
        });

        mb.Entity<Sesion>(e =>
        {
            e.ToTable("TRS_Sesiones", "Sec");
            e.HasKey(x => x.SesionId);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });
    }

    private static void ConfigureCfg(ModelBuilder mb)
    {
        mb.Entity<TipoUnidad>(e => { e.ToTable("MAE_TiposUnidad", "Cfg"); e.HasKey(x => x.TipoUnidadId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<Ubigeo>(e => { e.ToTable("MAE_Ubigeos", "Cfg"); e.HasKey(x => x.UbigeoId); e.HasIndex(x => x.CodigoUbigeo).IsUnique(); });
        mb.Entity<EtapaProyecto>(e => { e.ToTable("MAE_EtapasProyecto", "Cfg"); e.HasKey(x => x.EtapaProyectoId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<ModalidadEjecucion>(e => { e.ToTable("MAE_ModalidadesEjecucion", "Cfg"); e.HasKey(x => x.ModalidadEjecucionId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<EstadoProyecto>(e => { e.ToTable("MAE_EstadosProyecto", "Cfg"); e.HasKey(x => x.EstadoProyectoId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<MetaPriorizada>(e => { e.ToTable("MAE_MetasPriorizadas", "Cfg"); e.HasKey(x => x.MetaPriorizadaId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<CategoriaRiesgo>(e => { e.ToTable("MAE_CategoriasRiesgo", "Cfg"); e.HasKey(x => x.CategoriaRiesgoId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<EscalaProbabilidad>(e =>
        {
            e.ToTable("MAE_EscalasProbabilidad", "Cfg");
            e.HasKey(x => x.EscalaProbabilidadId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.ValorNumerico).HasPrecision(5, 3);
            e.Property(x => x.ValorOeceBase).HasPrecision(5, 3);
        });
        mb.Entity<EscalaImpacto>(e =>
        {
            e.ToTable("MAE_EscalasImpacto", "Cfg");
            e.HasKey(x => x.EscalaImpactoId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.ValorNumerico).HasPrecision(5, 3);
            e.Property(x => x.ValorOeceBase).HasPrecision(5, 3);
        });
        mb.Entity<NivelRiesgo>(e => { e.ToTable("MAE_NivelesRiesgo", "Cfg"); e.HasKey(x => x.NivelRiesgoId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<EstadoRiesgo>(e => { e.ToTable("MAE_EstadosRiesgo", "Cfg"); e.HasKey(x => x.EstadoRiesgoId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<EstrategiaRiesgo>(e => { e.ToTable("MAE_EstrategiasRiesgo", "Cfg"); e.HasKey(x => x.EstrategiaRiesgoId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<ComponenteObra>(e => { e.ToTable("MAE_ComponentesObra", "Cfg"); e.HasKey(x => x.ComponenteObraId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<OrigenRiesgo>(e => { e.ToTable("MAE_OrigenesRiesgo", "Cfg"); e.HasKey(x => x.OrigenRiesgoId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<TipoAlerta>(e => { e.ToTable("MAE_TiposAlerta", "Cfg"); e.HasKey(x => x.TipoAlertaId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<TipoEvidencia>(e => { e.ToTable("MAE_TiposEvidencia", "Cfg"); e.HasKey(x => x.TipoEvidenciaId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<FormatoReporte>(e => { e.ToTable("MAE_FormatosReporte", "Cfg"); e.HasKey(x => x.FormatoReporteId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<TipoExportacion>(e => { e.ToTable("MAE_TiposExportacion", "Cfg"); e.HasKey(x => x.TipoExportacionId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<MecanismoFuente>(e => { e.ToTable("MAE_MecanismosFuente", "Cfg"); e.HasKey(x => x.MecanismoFuenteId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<EstadoLote>(e => { e.ToTable("MAE_EstadosLote", "Cfg"); e.HasKey(x => x.EstadoLoteId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<EstadoConciliacion>(e => { e.ToTable("MAE_EstadosConciliacion", "Cfg"); e.HasKey(x => x.EstadoConciliacionId); e.HasIndex(x => x.Codigo).IsUnique(); });
        mb.Entity<AccionPriorizacion>(e => { e.ToTable("MAE_AccionesPriorizacion", "Cfg"); e.HasKey(x => x.AccionPriorizacionId); e.HasIndex(x => x.Codigo).IsUnique(); });

        mb.Entity<Parametro>(e => { e.ToTable("GEN_Parametros", "Cfg"); e.HasKey(x => x.ParametroId); e.HasIndex(x => x.Clave).IsUnique(); });
        mb.Entity<ParametroHistorial>(e =>
        {
            e.ToTable("HST_Parametros", "Cfg");
            e.HasKey(x => x.ParametroHistorialId);
            e.HasOne(x => x.Parametro).WithMany().HasForeignKey(x => x.ParametroId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });
        mb.Entity<UmbralRiesgo>(e =>
        {
            e.ToTable("GEN_UmbralesRiesgo", "Cfg");
            e.HasKey(x => x.UmbralRiesgoId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.CorteBajaMax).HasPrecision(5, 3);
            e.Property(x => x.CorteAltaMin).HasPrecision(5, 3);
        });
        mb.Entity<AnticipacionAlerta>(e =>
        {
            e.ToTable("GEN_AnticipacionesAlerta", "Cfg");
            e.HasKey(x => x.AnticipacionAlertaId);
            e.HasOne(x => x.UnidadOrganica).WithMany().HasForeignKey(x => x.UnidadOrganicaId);
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
        });
        mb.Entity<ReglaAlerta>(e =>
        {
            e.ToTable("GEN_ReglasAlerta", "Cfg");
            e.HasKey(x => x.ReglaAlertaId);
            e.HasIndex(x => x.TipoAlertaId).IsUnique();
            e.HasOne(x => x.TipoAlerta).WithOne(x => x.ReglaAlerta).HasForeignKey<ReglaAlerta>(x => x.TipoAlertaId);
        });
        mb.Entity<PlantillaDocumento>(e =>
        {
            e.ToTable("GEN_PlantillasDocumento", "Cfg");
            e.HasKey(x => x.PlantillaDocumentoId);
            e.HasIndex(x => new { x.Codigo, x.VersionDocumento }).IsUnique();
        });
        mb.Entity<CalendarioCorte>(e =>
        {
            e.ToTable("GEN_CalendarioCortes", "Cfg");
            e.HasKey(x => x.CalendarioCorteId);
            e.HasIndex(x => x.Codigo).IsUnique();
        });
    }

    private static void ConfigureExt(ModelBuilder mb)
    {
        mb.Entity<Fuente>(e =>
        {
            e.ToTable("MAE_Fuentes", "Ext");
            e.HasKey(x => x.FuenteId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.MecanismoFuente).WithMany().HasForeignKey(x => x.MecanismoFuenteId);
        });
        mb.Entity<SecretoReferencia>(e =>
        {
            e.ToTable("GEN_SecretoReferencias", "Ext");
            e.HasKey(x => x.SecretoReferenciaId);
            e.HasIndex(x => x.ClaveLogica).IsUnique();
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
        });
        mb.Entity<MapeoCampo>(e =>
        {
            e.ToTable("GEN_MapeoCampos", "Ext");
            e.HasKey(x => x.MapeoCampoId);
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
        });
        mb.Entity<TrabajoSincronizacion>(e =>
        {
            e.ToTable("GEN_TrabajosSincronizacion", "Ext");
            e.HasKey(x => x.TrabajoSincronizacionId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
        });
        mb.Entity<LoteCarga>(e =>
        {
            e.ToTable("TRS_LotesCarga", "Ext");
            e.HasKey(x => x.LoteCargaId);
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
            e.HasOne(x => x.TrabajoSincronizacion).WithMany().HasForeignKey(x => x.TrabajoSincronizacionId);
            e.HasOne(x => x.EstadoLote).WithMany().HasForeignKey(x => x.EstadoLoteId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });
        mb.Entity<ErrorCarga>(e =>
        {
            e.ToTable("LOG_ErroresCarga", "Ext");
            e.HasKey(x => x.ErrorCargaId);
            e.HasOne(x => x.LoteCarga).WithMany(x => x.Errores).HasForeignKey(x => x.LoteCargaId);
        });
        mb.Entity<CacheSspProyecto>(e =>
        {
            e.ToTable("TMP_SspProyectos", "Ext");
            e.HasKey(x => x.Cui);
            e.Property(x => x.CostoInversion).HasPrecision(18, 2);
            e.Property(x => x.DeficitEstimado).HasPrecision(18, 2);
            e.Property(x => x.AvanceFisicoReal).HasPrecision(5, 2);
            e.Property(x => x.AvanceFisicoProg).HasPrecision(5, 2);
            e.Property(x => x.RitmoSemanal).HasPrecision(6, 3);
            e.Property(x => x.Latitud).HasPrecision(9, 6);
            e.Property(x => x.Longitud).HasPrecision(9, 6);
            e.HasOne(x => x.EtapaProyecto).WithMany().HasForeignKey(x => x.EtapaProyectoId);
            e.HasOne(x => x.ModalidadEjecucion).WithMany().HasForeignKey(x => x.ModalidadEjecucionId);
            e.HasOne(x => x.EstadoProyecto).WithMany().HasForeignKey(x => x.EstadoProyectoId);
            e.HasOne(x => x.Ubigeo).WithMany().HasForeignKey(x => x.UbigeoId);
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
            e.HasOne(x => x.LoteCarga).WithMany().HasForeignKey(x => x.LoteCargaId);
        });
        mb.Entity<CacheMefPresupuesto>(e =>
        {
            e.ToTable("TMP_MefPresupuestos", "Ext");
            e.HasKey(x => x.CacheMefPresupuestoId);
            e.HasIndex(x => new { x.Cui, x.Anio, x.Mes, x.FuenteId }).IsUnique();
            e.Property(x => x.Pia).HasPrecision(18, 2);
            e.Property(x => x.Pim).HasPrecision(18, 2);
            e.Property(x => x.Certificado).HasPrecision(18, 2);
            e.Property(x => x.Comprometido).HasPrecision(18, 2);
            e.Property(x => x.Devengado).HasPrecision(18, 2);
            e.Property(x => x.Girado).HasPrecision(18, 2);
            e.Property(x => x.Girado).HasPrecision(18, 2);
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
            e.HasOne(x => x.LoteCarga).WithMany().HasForeignKey(x => x.LoteCargaId);
        });
        mb.Entity<CacheCurvaSOficial>(e =>
        {
            e.ToTable("TMP_CurvaSOficiales", "Ext");
            e.HasKey(x => x.CacheCurvaSOficialId);
            e.HasIndex(x => new { x.Cui, x.FechaPunto, x.FuenteId }).IsUnique();
            e.Property(x => x.ProgramadoPct).HasPrecision(5, 2);
            e.Property(x => x.FisicoPct).HasPrecision(5, 2);
            e.Property(x => x.FinancieroPct).HasPrecision(5, 2);
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
            e.HasOne(x => x.LoteCarga).WithMany().HasForeignKey(x => x.LoteCargaId);
        });
        mb.Entity<StagingCarga>(e =>
        {
            e.ToTable("TMP_Cargas", "Ext");
            e.HasKey(x => x.StagingCargaId);
            e.HasOne(x => x.LoteCarga).WithMany().HasForeignKey(x => x.LoteCargaId);
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
        });
        mb.Entity<CacheSspMonitoreoRaw>(e =>
        {
            e.ToTable("TMP_SspMonitoreo", "Ext");
            e.HasKey(x => x.TipoSeccion);
            e.Property(x => x.HashSha256).HasMaxLength(64).IsFixedLength();
        });
    }

    private static void ConfigureApp(ModelBuilder mb)
    {
        mb.Entity<Archivo>(e =>
        {
            e.ToTable("TRS_Archivos", "App");
            e.HasKey(x => x.ArchivoId);
            e.HasIndex(x => x.DriveFileId).IsUnique();
            e.HasOne(x => x.TipoEvidencia).WithMany().HasForeignKey(x => x.TipoEvidenciaId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<ProyectoGestion>(e =>
        {
            e.ToTable("TRS_ProyectoGestiones", "App");
            e.HasKey(x => x.ProyectoGestionId);
            e.HasIndex(x => x.Cui).IsUnique();
            e.HasOne(x => x.CacheSsp).WithOne().HasForeignKey<ProyectoGestion>(x => x.Cui);
            e.HasOne(x => x.UnidadOrganica).WithMany().HasForeignKey(x => x.UnidadOrganicaId);
            e.HasOne(x => x.UsuarioResponsable).WithMany().HasForeignKey(x => x.UsuarioIdResponsable);
            e.HasOne(x => x.UsuarioValidador).WithMany().HasForeignKey(x => x.UsuarioIdValidador);
            e.HasOne(x => x.FuentePrimaria).WithMany().HasForeignKey(x => x.FuenteIdPrimaria);
        });

        mb.Entity<ProyectoConsolidadoView>(e =>
        {
            e.ToView("vw_ProyectoConsolidado", "App");
            e.HasNoKey();
            e.Property(x => x.CostoInversion).HasPrecision(18, 2);
            e.Property(x => x.DeficitEstimado).HasPrecision(18, 2);
            e.Property(x => x.AvanceFisicoReal).HasPrecision(5, 2);
            e.Property(x => x.AvanceFisicoProg).HasPrecision(5, 2);
            e.Property(x => x.RitmoSemanal).HasPrecision(6, 3);
            e.Property(x => x.Latitud).HasPrecision(9, 6);
            e.Property(x => x.Longitud).HasPrecision(9, 6);
            e.Property(x => x.Pia).HasPrecision(18, 2);
            e.Property(x => x.Pim).HasPrecision(18, 2);
            e.Property(x => x.Certificado).HasPrecision(18, 2);
            e.Property(x => x.Comprometido).HasPrecision(18, 2);
            e.Property(x => x.Devengado).HasPrecision(18, 2);
            e.Property(x => x.Girado).HasPrecision(18, 2);
        });

        mb.Entity<ProyeccionFinanciera>(e =>
        {
            e.ToTable("TRS_ProyeccionesFinancieras", "App");
            e.HasKey(x => x.ProyeccionFinancieraId);
            e.HasIndex(x => new { x.ProyectoGestionId, x.Anio, x.Mes }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.Property(x => x.DevengadoProyectado).HasPrecision(18, 2);
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
        });

        mb.Entity<Hito>(e =>
        {
            e.ToTable("TRS_Hitos", "App");
            e.HasKey(x => x.HitoId);
            e.HasIndex(x => new { x.ProyectoGestionId, x.CodigoHito }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.HasOne(x => x.ProyectoGestion).WithMany(x => x.Hitos).HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.Fuente).WithMany().HasForeignKey(x => x.FuenteId);
            e.HasOne(x => x.LoteCarga).WithMany().HasForeignKey(x => x.LoteCargaId);
        });

        mb.Entity<HitoReprogramacion>(e =>
        {
            e.ToTable("HST_Hitos", "App");
            e.HasKey(x => x.HitoReprogramacionId);
            e.HasOne(x => x.Hito).WithMany(x => x.Reprogramaciones).HasForeignKey(x => x.HitoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<SeguimientoSemanal>(e =>
        {
            e.ToTable("TRS_SeguimientosSemanales", "App");
            e.HasKey(x => x.SeguimientoSemanalId);
            e.HasIndex(x => new { x.ProyectoGestionId, x.FechaCorte }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.Property(x => x.AvanceFisico).HasPrecision(5, 2);
            e.HasOne(x => x.ProyectoGestion).WithMany(x => x.Seguimientos).HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
            e.HasOne(x => x.UsuarioValidador).WithMany().HasForeignKey(x => x.UsuarioIdValidador);
        });

        mb.Entity<SeguimientoHito>(e =>
        {
            e.ToTable("REL_SeguimientoHitos", "App");
            e.HasKey(x => x.SeguimientoHitoId);
            e.HasIndex(x => new { x.SeguimientoSemanalId, x.HitoId }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.HasOne(x => x.SeguimientoSemanal).WithMany(x => x.SeguimientoHitos).HasForeignKey(x => x.SeguimientoSemanalId);
            e.HasOne(x => x.Hito).WithMany().HasForeignKey(x => x.HitoId);
        });

        mb.Entity<RevisionRiesgo>(e =>
        {
            e.ToTable("TRS_RevisionesRiesgo", "App");
            e.HasKey(x => x.RevisionRiesgoId);
            e.HasIndex(x => new { x.ProyectoGestionId, x.FechaRevision }).IsUnique();
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<Priorizacion>(e =>
        {
            e.ToTable("TRS_Priorizaciones", "App");
            e.HasKey(x => x.PriorizacionId);
            e.HasIndex(x => x.ProyectoGestionId).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.HasOne(x => x.ProyectoGestion).WithOne(x => x.Priorizacion).HasForeignKey<Priorizacion>(x => x.ProyectoGestionId);
            e.HasOne(x => x.MetaPriorizada).WithMany().HasForeignKey(x => x.MetaPriorizadaId);
            e.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<PriorizacionHistorial>(e =>
        {
            e.ToTable("HST_Priorizaciones", "App");
            e.HasKey(x => x.PriorizacionHistorialId);
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.AccionPriorizacion).WithMany().HasForeignKey(x => x.AccionPriorizacionId);
            e.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<ContrasteFuente>(e =>
        {
            e.ToTable("TRS_ContrastesFuente", "App");
            e.HasKey(x => x.ContrasteFuenteId);
            e.HasIndex(x => new { x.ProyectoGestionId, x.MetricaCodigo, x.FechaCorte, x.FuenteIdPrimaria, x.FuenteIdSecundaria }).IsUnique();
            e.Property(x => x.ValorPrimario).HasPrecision(12, 4);
            e.Property(x => x.ValorSecundario).HasPrecision(12, 4);
            e.Property(x => x.UmbralAplicado).HasPrecision(12, 4);
            e.Property(x => x.DiferenciaAbs).HasPrecision(12, 4).HasComputedColumnSql("ABS([ValorPrimario] - [ValorSecundario])", stored: true);
            e.Property(x => x.SuperaUmbral).HasComputedColumnSql("CASE WHEN ABS([ValorPrimario] - [ValorSecundario]) > [UmbralAplicado] THEN 'S' ELSE 'N' END", stored: true);
            e.HasOne(x => x.ProyectoGestion).WithMany(x => x.Contrastes).HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.FuentePrimaria).WithMany().HasForeignKey(x => x.FuenteIdPrimaria);
            e.HasOne(x => x.FuenteSecundaria).WithMany().HasForeignKey(x => x.FuenteIdSecundaria);
            e.HasOne(x => x.EstadoConciliacion).WithMany().HasForeignKey(x => x.EstadoConciliacionId);
            e.HasOne(x => x.UsuarioConciliador).WithMany().HasForeignKey(x => x.UsuarioIdConciliador);
        });

        mb.Entity<Riesgo>(e =>
        {
            e.ToTable("TRS_Riesgos", "App");
            e.HasKey(x => x.RiesgoId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.PuntajeCalculado).HasPrecision(5, 3);
            e.HasOne(x => x.ProyectoGestion).WithMany(x => x.Riesgos).HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.Hito).WithMany().HasForeignKey(x => x.HitoId);
            e.HasOne(x => x.ComponenteObra).WithMany().HasForeignKey(x => x.ComponenteObraId);
            e.HasOne(x => x.OrigenRiesgo).WithMany().HasForeignKey(x => x.OrigenRiesgoId);
            e.HasOne(x => x.EscalaProbabilidad).WithMany().HasForeignKey(x => x.EscalaProbabilidadId);
            e.HasOne(x => x.EscalaImpacto).WithMany().HasForeignKey(x => x.EscalaImpactoId);
            e.HasOne(x => x.UmbralRiesgo).WithMany().HasForeignKey(x => x.UmbralRiesgoId);
            e.HasOne(x => x.NivelRiesgo).WithMany().HasForeignKey(x => x.NivelRiesgoId);
            e.HasOne(x => x.EstadoRiesgo).WithMany().HasForeignKey(x => x.EstadoRiesgoId);
            e.HasOne(x => x.EstrategiaRiesgo).WithMany().HasForeignKey(x => x.EstrategiaRiesgoId);
            e.HasOne(x => x.UsuarioValidador).WithMany().HasForeignKey(x => x.UsuarioIdValidador);
            e.HasOne(x => x.UsuarioRechazo).WithMany().HasForeignKey(x => x.UsuarioIdRechazo);
            e.HasOne(x => x.UsuarioRegistrador).WithMany().HasForeignKey(x => x.UsuarioIdRegistrador);
            e.HasOne(x => x.UsuarioActualizador).WithMany().HasForeignKey(x => x.UsuarioIdActualizador);
        });

        mb.Entity<RiesgoCategoria>(e =>
        {
            e.ToTable("REL_RiesgoCategorias", "App");
            e.HasKey(x => new { x.RiesgoId, x.CategoriaRiesgoId });
            e.HasOne(x => x.Riesgo).WithMany(x => x.Categorias).HasForeignKey(x => x.RiesgoId);
            e.HasOne(x => x.CategoriaRiesgo).WithMany().HasForeignKey(x => x.CategoriaRiesgoId);
        });

        mb.Entity<RiesgoHistorial>(e =>
        {
            e.ToTable("HST_Riesgos", "App");
            e.HasKey(x => x.RiesgoHistorialId);
            e.Property(x => x.Puntaje).HasPrecision(5, 3);
            e.HasOne(x => x.Riesgo).WithMany(x => x.Historiales).HasForeignKey(x => x.RiesgoId);
            e.HasOne(x => x.EscalaProbabilidad).WithMany().HasForeignKey(x => x.EscalaProbabilidadId);
            e.HasOne(x => x.EscalaImpacto).WithMany().HasForeignKey(x => x.EscalaImpactoId);
            e.HasOne(x => x.UmbralRiesgo).WithMany().HasForeignKey(x => x.UmbralRiesgoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<PlanAccion>(e =>
        {
            e.ToTable("TRS_PlanAcciones", "App");
            e.HasKey(x => x.PlanAccionId);
            e.HasOne(x => x.Riesgo).WithMany(x => x.PlanAcciones).HasForeignKey(x => x.RiesgoId);
        });

        mb.Entity<PlanAccionEvidencia>(e =>
        {
            e.ToTable("REL_PlanAccionEvidencias", "App");
            e.HasKey(x => x.PlanAccionEvidenciaId);
            e.HasIndex(x => new { x.PlanAccionId, x.ArchivoId }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.HasOne(x => x.PlanAccion).WithMany(x => x.Evidencias).HasForeignKey(x => x.PlanAccionId);
            e.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<RiesgoSugerencia>(e =>
        {
            e.ToTable("GEN_RiesgoSugerencias", "App");
            e.HasKey(x => x.RiesgoSugerenciaId);
            e.HasOne(x => x.EscalaProbabilidad).WithMany().HasForeignKey(x => x.EscalaProbabilidadId);
            e.HasOne(x => x.EscalaImpacto).WithMany().HasForeignKey(x => x.EscalaImpactoId);
        });

        mb.Entity<Compromiso>(e =>
        {
            e.ToTable("TRS_Compromisos", "App");
            e.HasKey(x => x.CompromisoId);
            e.HasIndex(x => x.Codigo).IsUnique();
            e.Property(x => x.TipoCompromiso).HasMaxLength(20).HasDefaultValue("Compromiso");
            e.HasOne(x => x.ProyectoGestion).WithMany(x => x.Compromisos).HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<CompromisoHistorial>(e =>
        {
            e.ToTable("HST_Compromisos", "App");
            e.HasKey(x => x.CompromisoHistorialId);
            e.HasOne(x => x.Compromiso).WithMany(x => x.Historiales).HasForeignKey(x => x.CompromisoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<CompromisoEvidencia>(e =>
        {
            e.ToTable("REL_CompromisoEvidencias", "App");
            e.HasKey(x => x.CompromisoEvidenciaId);
            e.HasIndex(x => new { x.CompromisoId, x.ArchivoId }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.HasOne(x => x.Compromiso).WithMany(x => x.Evidencias).HasForeignKey(x => x.CompromisoId);
            e.HasOne(x => x.Archivo).WithMany().HasForeignKey(x => x.ArchivoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<Alerta>(e =>
        {
            e.ToTable("TRS_Alertas", "App");
            e.HasKey(x => x.AlertaId);
            e.HasIndex(x => x.ClaveDeduplicacion).IsUnique();
            e.HasOne(x => x.TipoAlerta).WithMany().HasForeignKey(x => x.TipoAlertaId);
            e.HasOne(x => x.ProyectoGestion).WithMany(x => x.Alertas).HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.Riesgo).WithMany().HasForeignKey(x => x.RiesgoId);
            e.HasOne(x => x.PlanAccion).WithMany().HasForeignKey(x => x.PlanAccionId);
            e.HasOne(x => x.Hito).WithMany().HasForeignKey(x => x.HitoId);
            e.HasOne(x => x.ContrasteFuente).WithMany().HasForeignKey(x => x.ContrasteFuenteId);
        });

        mb.Entity<Notificacion>(e =>
        {
            e.ToTable("TRS_Notificaciones", "App");
            e.HasKey(x => x.NotificacionId);
            e.HasOne(x => x.Alerta).WithMany().HasForeignKey(x => x.AlertaId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<NotificacionLectura>(e =>
        {
            e.ToTable("REL_NotificacionLecturas", "App");
            e.HasKey(x => new { x.NotificacionId, x.UsuarioId });
            e.HasOne(x => x.Notificacion).WithMany().HasForeignKey(x => x.NotificacionId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<GeneracionAyudaMemoria>(e =>
        {
            e.ToTable("TRS_GeneracionesAyudaMemoria", "App");
            e.HasKey(x => x.GeneracionAyudaMemoriaId);
            e.HasIndex(x => x.CodigoVerificacion).IsUnique();
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
            e.HasOne(x => x.PlantillaDocumento).WithMany().HasForeignKey(x => x.PlantillaDocumentoId);
            e.HasOne(x => x.TipoExportacion).WithMany().HasForeignKey(x => x.TipoExportacionId);
            e.HasOne(x => x.FormatoReporte).WithMany().HasForeignKey(x => x.FormatoReporteId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<Exportacion>(e =>
        {
            e.ToTable("TRS_Exportaciones", "App");
            e.HasKey(x => x.ExportacionId);
            e.HasIndex(x => x.CodigoVerificacion).IsUnique();
            e.HasOne(x => x.TipoExportacion).WithMany().HasForeignKey(x => x.TipoExportacionId);
            e.HasOne(x => x.FormatoReporte).WithMany().HasForeignKey(x => x.FormatoReporteId);
            e.HasOne(x => x.UnidadOrganica).WithMany().HasForeignKey(x => x.UnidadOrganicaId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<CorteCerrado>(e =>
        {
            e.ToTable("TRS_CortesCerrados", "App");
            e.HasKey(x => x.CorteCerradoId);
            e.HasIndex(x => new { x.TipoCorte, x.PeriodoClave }).IsUnique();
        });

        mb.Entity<ProyeccionMensual>(e =>
        {
            e.ToTable("TRS_ProyeccionesMensuales", "App");
            e.HasKey(x => x.ProyeccionMensualId);
            e.HasIndex(x => new { x.ProyectoGestionId, x.AnioMes }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.Property(x => x.AvanceFisicoEsperado).HasPrecision(5, 2);
            e.Property(x => x.DevengadoProyectado).HasPrecision(18, 2);
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
        });

        mb.Entity<ProyeccionMensualSemana>(e =>
        {
            e.ToTable("TRS_ProyeccionMensualSemanas", "App");
            e.HasKey(x => x.ProyeccionSemanaId);
            e.HasIndex(x => new { x.ProyeccionMensualId, x.OrdenSemana }).IsUnique();
            e.Property(x => x.AvanceFisicoEsperado).HasPrecision(5, 2);
            e.HasOne(x => x.ProyeccionMensual).WithMany(x => x.Semanas).HasForeignKey(x => x.ProyeccionMensualId);
        });

        mb.Entity<CartaFianza>(e =>
        {
            e.ToTable("TRS_CartasFianza", "App");
            e.HasKey(x => x.CartaFianzaId);
            e.Property(x => x.Monto).HasPrecision(18, 2);
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
        });

        mb.Entity<Valorizacion>(e =>
        {
            e.ToTable("TRS_Valorizaciones", "App");
            e.HasKey(x => x.ValorizacionId);
            e.HasIndex(x => new { x.ProyectoGestionId, x.NumeroValorizacion }).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.Property(x => x.Monto).HasPrecision(18, 2);
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
        });

        mb.Entity<DestrabeFicha>(e =>
        {
            e.ToTable("TRS_DestrabeFichas", "App");
            e.HasKey(x => x.DestrabeFichaId);
            e.Property(x => x.VersionRegistro).HasColumnName("Version");
            e.HasIndex(x => x.ProyectoGestionId).IsUnique().HasFilter("[Eliminado] = 'N'");
            e.Property(x => x.PresupuestoNecesario2027).HasPrecision(18, 2);
            e.Property(x => x.Apm2027).HasPrecision(18, 2);
            e.HasOne(x => x.ProyectoGestion).WithMany().HasForeignKey(x => x.ProyectoGestionId);
        });

        mb.Entity<DestrabeCarga>(e =>
        {
            e.ToTable("TRS_DestrabeCargas", "App");
            e.HasKey(x => x.DestrabeCargaId);
        });
    }

    private static void ConfigureAud(ModelBuilder mb)
    {
        mb.Entity<EventoAuditoria>(e =>
        {
            e.ToTable("AUD_Eventos", "Aud");
            e.HasKey(x => x.EventoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<SesionAuditoria>(e =>
        {
            e.ToTable("AUD_Sesiones", "Aud");
            e.HasKey(x => x.SesionAuditoriaId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });

        mb.Entity<AccesoDenegado>(e =>
        {
            e.ToTable("AUD_AccesosDenegados", "Aud");
            e.HasKey(x => x.AccesoDenegadoId);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId);
        });
    }
}
