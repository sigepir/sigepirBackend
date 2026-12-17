-- 04_ForeignKeys_Indexes.sql | BD_SIGEPIR
USE [BD_SIGEPIR];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestiones_UsuarioValidador' AND parent_object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    ALTER TABLE [App].[ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestiones_UsuarioValidador] FOREIGN KEY ([UsuarioIdValidador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanales_UsuarioValidador' AND parent_object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    ALTER TABLE [App].[SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanales_UsuarioValidador] FOREIGN KEY ([UsuarioIdValidador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_DestrabeFichas_ProyectoGestion' AND parent_object_id = OBJECT_ID(N'[App].[DestrabeFichas]'))
    ALTER TABLE [App].[DestrabeFichas] WITH CHECK ADD CONSTRAINT [FK_DestrabeFichas_ProyectoGestion] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_DestrabeFichas_ProyectoGestionId' AND object_id = OBJECT_ID(N'[App].[DestrabeFichas]'))
    CREATE UNIQUE INDEX [UX_DestrabeFichas_ProyectoGestionId] ON [App].[DestrabeFichas]([ProyectoGestionId]) WHERE [Eliminado] = 'N';
GO

-- Foreign Keys
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ReglasAlertaTipoAlertaId_TiposAlertaTipoAlertaId' AND parent_object_id = OBJECT_ID(N'[Cfg].[ReglasAlerta]'))
    ALTER TABLE [Cfg].[ReglasAlerta] WITH CHECK ADD CONSTRAINT [FK_ReglasAlertaTipoAlertaId_TiposAlertaTipoAlertaId] FOREIGN KEY ([TipoAlertaId]) REFERENCES [Cfg].[TiposAlerta]([TipoAlertaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UnidadesOrganicasTipoUnidadId_TiposUnidadTipoUnidadId' AND parent_object_id = OBJECT_ID(N'[Sec].[UnidadesOrganicas]'))
    ALTER TABLE [Sec].[UnidadesOrganicas] WITH CHECK ADD CONSTRAINT [FK_UnidadesOrganicasTipoUnidadId_TiposUnidadTipoUnidadId] FOREIGN KEY ([TipoUnidadId]) REFERENCES [Cfg].[TiposUnidad]([TipoUnidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UnidadesOrganicasPadre_UnidadesOrganicasUnidadOrganicaId' AND parent_object_id = OBJECT_ID(N'[Sec].[UnidadesOrganicas]'))
    ALTER TABLE [Sec].[UnidadesOrganicas] WITH CHECK ADD CONSTRAINT [FK_UnidadesOrganicasPadre_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaIdPadre]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuariosUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId' AND parent_object_id = OBJECT_ID(N'[Sec].[Usuarios]'))
    ALTER TABLE [Sec].[Usuarios] WITH CHECK ADD CONSTRAINT [FK_UsuariosUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolesPoliticaContrasenaId_PoliticasContrasenaId' AND parent_object_id = OBJECT_ID(N'[Sec].[Roles]'))
    ALTER TABLE [Sec].[Roles] WITH CHECK ADD CONSTRAINT [FK_RolesPoliticaContrasenaId_PoliticasContrasenaId] FOREIGN KEY ([PoliticaContrasenaId]) REFERENCES [Sec].[PoliticasContrasena]([PoliticaContrasenaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolPermisosRolId_RolesRolId' AND parent_object_id = OBJECT_ID(N'[Sec].[RolPermisos]'))
    ALTER TABLE [Sec].[RolPermisos] WITH CHECK ADD CONSTRAINT [FK_RolPermisosRolId_RolesRolId] FOREIGN KEY ([RolId]) REFERENCES [Sec].[Roles]([RolId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolPermisosPermisoId_PermisosPermisoId' AND parent_object_id = OBJECT_ID(N'[Sec].[RolPermisos]'))
    ALTER TABLE [Sec].[RolPermisos] WITH CHECK ADD CONSTRAINT [FK_RolPermisosPermisoId_PermisosPermisoId] FOREIGN KEY ([PermisoId]) REFERENCES [Sec].[Permisos]([PermisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioRolesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Sec].[UsuarioRoles]'))
    ALTER TABLE [Sec].[UsuarioRoles] WITH CHECK ADD CONSTRAINT [FK_UsuarioRolesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioRolesRolId_RolesRolId' AND parent_object_id = OBJECT_ID(N'[Sec].[UsuarioRoles]'))
    ALTER TABLE [Sec].[UsuarioRoles] WITH CHECK ADD CONSTRAINT [FK_UsuarioRolesRolId_RolesRolId] FOREIGN KEY ([RolId]) REFERENCES [Sec].[Roles]([RolId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioUnidadesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Sec].[UsuarioUnidades]'))
    ALTER TABLE [Sec].[UsuarioUnidades] WITH CHECK ADD CONSTRAINT [FK_UsuarioUnidadesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioUnidadesUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId' AND parent_object_id = OBJECT_ID(N'[Sec].[UsuarioUnidades]'))
    ALTER TABLE [Sec].[UsuarioUnidades] WITH CHECK ADD CONSTRAINT [FK_UsuarioUnidadesUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MenusMenuIdPadre_MenusMenuId' AND parent_object_id = OBJECT_ID(N'[Sec].[Menus]'))
    ALTER TABLE [Sec].[Menus] WITH CHECK ADD CONSTRAINT [FK_MenusMenuIdPadre_MenusMenuId] FOREIGN KEY ([MenuIdPadre]) REFERENCES [Sec].[Menus]([MenuId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MenusPermisoId_PermisosPermisoId' AND parent_object_id = OBJECT_ID(N'[Sec].[Menus]'))
    ALTER TABLE [Sec].[Menus] WITH CHECK ADD CONSTRAINT [FK_MenusPermisoId_PermisosPermisoId] FOREIGN KEY ([PermisoId]) REFERENCES [Sec].[Permisos]([PermisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SesionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Sec].[Sesiones]'))
    ALTER TABLE [Sec].[Sesiones] WITH CHECK ADD CONSTRAINT [FK_SesionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParametroHistorialesParametroId_ParametrosParametroId' AND parent_object_id = OBJECT_ID(N'[Cfg].[ParametroHistoriales]'))
    ALTER TABLE [Cfg].[ParametroHistoriales] WITH CHECK ADD CONSTRAINT [FK_ParametroHistorialesParametroId_ParametrosParametroId] FOREIGN KEY ([ParametroId]) REFERENCES [Cfg].[Parametros]([ParametroId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParametroHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Cfg].[ParametroHistoriales]'))
    ALTER TABLE [Cfg].[ParametroHistoriales] WITH CHECK ADD CONSTRAINT [FK_ParametroHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FuentesMecanismoFuenteId_MecanismosFuenteMecanismoFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[Fuentes]'))
    ALTER TABLE [Ext].[Fuentes] WITH CHECK ADD CONSTRAINT [FK_FuentesMecanismoFuenteId_MecanismosFuenteMecanismoFuenteId] FOREIGN KEY ([MecanismoFuenteId]) REFERENCES [Cfg].[MecanismosFuente]([MecanismoFuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SecretoReferenciasFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[SecretoReferencias]'))
    ALTER TABLE [Ext].[SecretoReferencias] WITH CHECK ADD CONSTRAINT [FK_SecretoReferenciasFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MapeoCamposFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[MapeoCampos]'))
    ALTER TABLE [Ext].[MapeoCampos] WITH CHECK ADD CONSTRAINT [FK_MapeoCamposFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TrabajosSincronizacionFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[TrabajosSincronizacion]'))
    ALTER TABLE [Ext].[TrabajosSincronizacion] WITH CHECK ADD CONSTRAINT [FK_TrabajosSincronizacionFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    ALTER TABLE [Ext].[LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaTrabajoSincronizacionId_TrabajosSincronizacionId' AND parent_object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    ALTER TABLE [Ext].[LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaTrabajoSincronizacionId_TrabajosSincronizacionId] FOREIGN KEY ([TrabajoSincronizacionId]) REFERENCES [Ext].[TrabajosSincronizacion]([TrabajoSincronizacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaEstadoLoteId_EstadosLoteEstadoLoteId' AND parent_object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    ALTER TABLE [Ext].[LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaEstadoLoteId_EstadosLoteEstadoLoteId] FOREIGN KEY ([EstadoLoteId]) REFERENCES [Cfg].[EstadosLote]([EstadoLoteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    ALTER TABLE [Ext].[LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ErroresCargaLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[ErroresCarga]'))
    ALTER TABLE [Ext].[ErroresCarga] WITH CHECK ADD CONSTRAINT [FK_ErroresCargaLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosEtapaProyectoId_EtapasProyectoEtapaProyectoId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    ALTER TABLE [Ext].[CacheSspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosEtapaProyectoId_EtapasProyectoEtapaProyectoId] FOREIGN KEY ([EtapaProyectoId]) REFERENCES [Cfg].[EtapasProyecto]([EtapaProyectoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosModalidadEjecucionId_ModalidadesEjecucionId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    ALTER TABLE [Ext].[CacheSspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosModalidadEjecucionId_ModalidadesEjecucionId] FOREIGN KEY ([ModalidadEjecucionId]) REFERENCES [Cfg].[ModalidadesEjecucion]([ModalidadEjecucionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosEstadoProyectoId_EstadosProyectoEstadoProyectoId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    ALTER TABLE [Ext].[CacheSspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosEstadoProyectoId_EstadosProyectoEstadoProyectoId] FOREIGN KEY ([EstadoProyectoId]) REFERENCES [Cfg].[EstadosProyecto]([EstadoProyectoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosUbigeoId_UbigeosUbigeoId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    ALTER TABLE [Ext].[CacheSspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosUbigeoId_UbigeosUbigeoId] FOREIGN KEY ([UbigeoId]) REFERENCES [Cfg].[Ubigeos]([UbigeoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    ALTER TABLE [Ext].[CacheSspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    ALTER TABLE [Ext].[CacheSspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheMefPresupuestosFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheMefPresupuestos]'))
    ALTER TABLE [Ext].[CacheMefPresupuestos] WITH CHECK ADD CONSTRAINT [FK_CacheMefPresupuestosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheMefPresupuestosLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheMefPresupuestos]'))
    ALTER TABLE [Ext].[CacheMefPresupuestos] WITH CHECK ADD CONSTRAINT [FK_CacheMefPresupuestosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheCurvaSOficialesFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheCurvaSOficiales]'))
    ALTER TABLE [Ext].[CacheCurvaSOficiales] WITH CHECK ADD CONSTRAINT [FK_CacheCurvaSOficialesFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheCurvaSOficialesLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[CacheCurvaSOficiales]'))
    ALTER TABLE [Ext].[CacheCurvaSOficiales] WITH CHECK ADD CONSTRAINT [FK_CacheCurvaSOficialesLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StagingCargasLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[StagingCargas]'))
    ALTER TABLE [Ext].[StagingCargas] WITH CHECK ADD CONSTRAINT [FK_StagingCargasLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StagingCargasFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[StagingCargas]'))
    ALTER TABLE [Ext].[StagingCargas] WITH CHECK ADD CONSTRAINT [FK_StagingCargasFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ArchivosTipoEvidenciaId_TiposEvidenciaTipoEvidenciaId' AND parent_object_id = OBJECT_ID(N'[App].[Archivos]'))
    ALTER TABLE [App].[Archivos] WITH CHECK ADD CONSTRAINT [FK_ArchivosTipoEvidenciaId_TiposEvidenciaTipoEvidenciaId] FOREIGN KEY ([TipoEvidenciaId]) REFERENCES [Cfg].[TiposEvidencia]([TipoEvidenciaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ArchivosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Archivos]'))
    ALTER TABLE [App].[Archivos] WITH CHECK ADD CONSTRAINT [FK_ArchivosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesCui_CacheSspProyectosCui' AND parent_object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    ALTER TABLE [App].[ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesCui_CacheSspProyectosCui] FOREIGN KEY ([Cui]) REFERENCES [Ext].[CacheSspProyectos]([Cui]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesUnidadOrganicaId_UnidadesOrganicasId' AND parent_object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    ALTER TABLE [App].[ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesUsuarioIdResponsable_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    ALTER TABLE [App].[ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesUsuarioIdResponsable_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdResponsable]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesFuenteIdPrimaria_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    ALTER TABLE [App].[ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesFuenteIdPrimaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdPrimaria]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnticipacionesAlertaUnidadOrganicaId_UnidadesOrganicasId' AND parent_object_id = OBJECT_ID(N'[Cfg].[AnticipacionesAlerta]'))
    ALTER TABLE [Cfg].[AnticipacionesAlerta] WITH CHECK ADD CONSTRAINT [FK_AnticipacionesAlertaUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnticipacionesAlertaProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[Cfg].[AnticipacionesAlerta]'))
    ALTER TABLE [Cfg].[AnticipacionesAlerta] WITH CHECK ADD CONSTRAINT [FK_AnticipacionesAlertaProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyeccionesFinancierasProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[ProyeccionesFinancieras]'))
    ALTER TABLE [App].[ProyeccionesFinancieras] WITH CHECK ADD CONSTRAINT [FK_ProyeccionesFinancierasProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitosProyectoGestionId_ProyectoGestionesProyectoGestionId' AND parent_object_id = OBJECT_ID(N'[App].[Hitos]'))
    ALTER TABLE [App].[Hitos] WITH CHECK ADD CONSTRAINT [FK_HitosProyectoGestionId_ProyectoGestionesProyectoGestionId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitosFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[Hitos]'))
    ALTER TABLE [App].[Hitos] WITH CHECK ADD CONSTRAINT [FK_HitosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitosLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[App].[Hitos]'))
    ALTER TABLE [App].[Hitos] WITH CHECK ADD CONSTRAINT [FK_HitosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitoReprogramacionesHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[HitoReprogramaciones]'))
    ALTER TABLE [App].[HitoReprogramaciones] WITH CHECK ADD CONSTRAINT [FK_HitoReprogramacionesHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitoReprogramacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[HitoReprogramaciones]'))
    ALTER TABLE [App].[HitoReprogramaciones] WITH CHECK ADD CONSTRAINT [FK_HitoReprogramacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanalesProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    ALTER TABLE [App].[SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanalesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanalesArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    ALTER TABLE [App].[SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanalesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanalesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    ALTER TABLE [App].[SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanalesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientoHitosSeguimientoSemanalId_SeguimientosSemanalesId' AND parent_object_id = OBJECT_ID(N'[App].[SeguimientoHitos]'))
    ALTER TABLE [App].[SeguimientoHitos] WITH CHECK ADD CONSTRAINT [FK_SeguimientoHitosSeguimientoSemanalId_SeguimientosSemanalesId] FOREIGN KEY ([SeguimientoSemanalId]) REFERENCES [App].[SeguimientosSemanales]([SeguimientoSemanalId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientoHitosHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[SeguimientoHitos]'))
    ALTER TABLE [App].[SeguimientoHitos] WITH CHECK ADD CONSTRAINT [FK_SeguimientoHitosHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RevisionesRiesgoProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[RevisionesRiesgo]'))
    ALTER TABLE [App].[RevisionesRiesgo] WITH CHECK ADD CONSTRAINT [FK_RevisionesRiesgoProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RevisionesRiesgoUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[RevisionesRiesgo]'))
    ALTER TABLE [App].[RevisionesRiesgo] WITH CHECK ADD CONSTRAINT [FK_RevisionesRiesgoUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    ALTER TABLE [App].[Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesMetaPriorizadaId_MetasPriorizadasId' AND parent_object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    ALTER TABLE [App].[Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesMetaPriorizadaId_MetasPriorizadasId] FOREIGN KEY ([MetaPriorizadaId]) REFERENCES [Cfg].[MetasPriorizadas]([MetaPriorizadaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    ALTER TABLE [App].[Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    ALTER TABLE [App].[Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    ALTER TABLE [App].[PriorizacionHistoriales] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesAccionPriorizacionId_AccionesId' AND parent_object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    ALTER TABLE [App].[PriorizacionHistoriales] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesAccionPriorizacionId_AccionesId] FOREIGN KEY ([AccionPriorizacionId]) REFERENCES [Cfg].[AccionesPriorizacion]([AccionPriorizacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    ALTER TABLE [App].[PriorizacionHistoriales] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    ALTER TABLE [App].[PriorizacionHistoriales] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    ALTER TABLE [App].[ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteFuenteIdPrimaria_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    ALTER TABLE [App].[ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteFuenteIdPrimaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdPrimaria]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteFuenteIdSecundaria_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    ALTER TABLE [App].[ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteFuenteIdSecundaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdSecundaria]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteEstadoConciliacionId_EstadosConciliacionId' AND parent_object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    ALTER TABLE [App].[ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteEstadoConciliacionId_EstadosConciliacionId] FOREIGN KEY ([EstadoConciliacionId]) REFERENCES [Cfg].[EstadosConciliacion]([EstadoConciliacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteUsuarioIdConciliador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    ALTER TABLE [App].[ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteUsuarioIdConciliador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdConciliador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosProyectoGestionId_ProyectoGestionesProyectoGestionId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosProyectoGestionId_ProyectoGestionesProyectoGestionId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosComponenteObraId_ComponentesObraComponenteObraId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosComponenteObraId_ComponentesObraComponenteObraId] FOREIGN KEY ([ComponenteObraId]) REFERENCES [Cfg].[ComponentesObra]([ComponenteObraId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosOrigenRiesgoId_OrigenesRiesgoOrigenRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosOrigenRiesgoId_OrigenesRiesgoOrigenRiesgoId] FOREIGN KEY ([OrigenRiesgoId]) REFERENCES [Cfg].[OrigenesRiesgo]([OrigenRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEscalaProbabilidadId_EscalasProbabilidadId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEscalaImpactoId_EscalasImpactoEscalaImpactoId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEscalaImpactoId_EscalasImpactoEscalaImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUmbralRiesgoId_UmbralesRiesgoUmbralRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUmbralRiesgoId_UmbralesRiesgoUmbralRiesgoId] FOREIGN KEY ([UmbralRiesgoId]) REFERENCES [Cfg].[UmbralesRiesgo]([UmbralRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosNivelRiesgoId_NivelesRiesgoNivelRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosNivelRiesgoId_NivelesRiesgoNivelRiesgoId] FOREIGN KEY ([NivelRiesgoId]) REFERENCES [Cfg].[NivelesRiesgo]([NivelRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEstadoRiesgoId_EstadosRiesgoEstadoRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEstadoRiesgoId_EstadosRiesgoEstadoRiesgoId] FOREIGN KEY ([EstadoRiesgoId]) REFERENCES [Cfg].[EstadosRiesgo]([EstadoRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEstrategiaRiesgoId_EstrategiasRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEstrategiaRiesgoId_EstrategiasRiesgoId] FOREIGN KEY ([EstrategiaRiesgoId]) REFERENCES [Cfg].[EstrategiasRiesgo]([EstrategiaRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdValidador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdValidador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdValidador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdRechazo_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdRechazo_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdRechazo]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdRegistrador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdRegistrador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdRegistrador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdActualizador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Riesgos]'))
    ALTER TABLE [App].[Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdActualizador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdActualizador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoCategoriasRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoCategorias]'))
    ALTER TABLE [App].[RiesgoCategorias] WITH CHECK ADD CONSTRAINT [FK_RiesgoCategoriasRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoCategoriasCategoriaRiesgoId_CategoriasRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoCategorias]'))
    ALTER TABLE [App].[RiesgoCategorias] WITH CHECK ADD CONSTRAINT [FK_RiesgoCategoriasCategoriaRiesgoId_CategoriasRiesgoId] FOREIGN KEY ([CategoriaRiesgoId]) REFERENCES [Cfg].[CategoriasRiesgo]([CategoriaRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    ALTER TABLE [App].[RiesgoHistoriales] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesEscalaProbabilidadId_EscalasProbabilidadId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    ALTER TABLE [App].[RiesgoHistoriales] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesEscalaImpactoId_EscalasImpactoId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    ALTER TABLE [App].[RiesgoHistoriales] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesEscalaImpactoId_EscalasImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesUmbralRiesgoId_UmbralesRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    ALTER TABLE [App].[RiesgoHistoriales] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesUmbralRiesgoId_UmbralesRiesgoId] FOREIGN KEY ([UmbralRiesgoId]) REFERENCES [Cfg].[UmbralesRiesgo]([UmbralRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    ALTER TABLE [App].[RiesgoHistoriales] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionesRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[PlanAcciones]'))
    ALTER TABLE [App].[PlanAcciones] WITH CHECK ADD CONSTRAINT [FK_PlanAccionesRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionEvidenciasPlanAccionId_PlanAccionesPlanAccionId' AND parent_object_id = OBJECT_ID(N'[App].[PlanAccionEvidencias]'))
    ALTER TABLE [App].[PlanAccionEvidencias] WITH CHECK ADD CONSTRAINT [FK_PlanAccionEvidenciasPlanAccionId_PlanAccionesPlanAccionId] FOREIGN KEY ([PlanAccionId]) REFERENCES [App].[PlanAcciones]([PlanAccionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionEvidenciasArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[PlanAccionEvidencias]'))
    ALTER TABLE [App].[PlanAccionEvidencias] WITH CHECK ADD CONSTRAINT [FK_PlanAccionEvidenciasArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionEvidenciasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[PlanAccionEvidencias]'))
    ALTER TABLE [App].[PlanAccionEvidencias] WITH CHECK ADD CONSTRAINT [FK_PlanAccionEvidenciasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoSugerenciasEscalaProbabilidadId_EscalasProbabilidadId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoSugerencias]'))
    ALTER TABLE [App].[RiesgoSugerencias] WITH CHECK ADD CONSTRAINT [FK_RiesgoSugerenciasEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoSugerenciasEscalaImpactoId_EscalasImpactoId' AND parent_object_id = OBJECT_ID(N'[App].[RiesgoSugerencias]'))
    ALTER TABLE [App].[RiesgoSugerencias] WITH CHECK ADD CONSTRAINT [FK_RiesgoSugerenciasEscalaImpactoId_EscalasImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisosProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[Compromisos]'))
    ALTER TABLE [App].[Compromisos] WITH CHECK ADD CONSTRAINT [FK_CompromisosProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Compromisos]'))
    ALTER TABLE [App].[Compromisos] WITH CHECK ADD CONSTRAINT [FK_CompromisosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoHistorialesCompromisoId_CompromisosCompromisoId' AND parent_object_id = OBJECT_ID(N'[App].[CompromisoHistoriales]'))
    ALTER TABLE [App].[CompromisoHistoriales] WITH CHECK ADD CONSTRAINT [FK_CompromisoHistorialesCompromisoId_CompromisosCompromisoId] FOREIGN KEY ([CompromisoId]) REFERENCES [App].[Compromisos]([CompromisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[CompromisoHistoriales]'))
    ALTER TABLE [App].[CompromisoHistoriales] WITH CHECK ADD CONSTRAINT [FK_CompromisoHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoEvidenciasCompromisoId_CompromisosCompromisoId' AND parent_object_id = OBJECT_ID(N'[App].[CompromisoEvidencias]'))
    ALTER TABLE [App].[CompromisoEvidencias] WITH CHECK ADD CONSTRAINT [FK_CompromisoEvidenciasCompromisoId_CompromisosCompromisoId] FOREIGN KEY ([CompromisoId]) REFERENCES [App].[Compromisos]([CompromisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoEvidenciasArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[CompromisoEvidencias]'))
    ALTER TABLE [App].[CompromisoEvidencias] WITH CHECK ADD CONSTRAINT [FK_CompromisoEvidenciasArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoEvidenciasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[CompromisoEvidencias]'))
    ALTER TABLE [App].[CompromisoEvidencias] WITH CHECK ADD CONSTRAINT [FK_CompromisoEvidenciasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasTipoAlertaId_TiposAlertaTipoAlertaId' AND parent_object_id = OBJECT_ID(N'[App].[Alertas]'))
    ALTER TABLE [App].[Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasTipoAlertaId_TiposAlertaTipoAlertaId] FOREIGN KEY ([TipoAlertaId]) REFERENCES [Cfg].[TiposAlerta]([TipoAlertaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[Alertas]'))
    ALTER TABLE [App].[Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[Alertas]'))
    ALTER TABLE [App].[Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasPlanAccionId_PlanAccionesPlanAccionId' AND parent_object_id = OBJECT_ID(N'[App].[Alertas]'))
    ALTER TABLE [App].[Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasPlanAccionId_PlanAccionesPlanAccionId] FOREIGN KEY ([PlanAccionId]) REFERENCES [App].[PlanAcciones]([PlanAccionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[Alertas]'))
    ALTER TABLE [App].[Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasContrasteFuenteId_ContrastesFuenteContrasteFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[Alertas]'))
    ALTER TABLE [App].[Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasContrasteFuenteId_ContrastesFuenteContrasteFuenteId] FOREIGN KEY ([ContrasteFuenteId]) REFERENCES [App].[ContrastesFuente]([ContrasteFuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionesAlertaId_AlertasAlertaId' AND parent_object_id = OBJECT_ID(N'[App].[Notificaciones]'))
    ALTER TABLE [App].[Notificaciones] WITH CHECK ADD CONSTRAINT [FK_NotificacionesAlertaId_AlertasAlertaId] FOREIGN KEY ([AlertaId]) REFERENCES [App].[Alertas]([AlertaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Notificaciones]'))
    ALTER TABLE [App].[Notificaciones] WITH CHECK ADD CONSTRAINT [FK_NotificacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionLecturasNotificacionId_NotificacionesId' AND parent_object_id = OBJECT_ID(N'[App].[NotificacionLecturas]'))
    ALTER TABLE [App].[NotificacionLecturas] WITH CHECK ADD CONSTRAINT [FK_NotificacionLecturasNotificacionId_NotificacionesId] FOREIGN KEY ([NotificacionId]) REFERENCES [App].[Notificaciones]([NotificacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionLecturasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[NotificacionLecturas]'))
    ALTER TABLE [App].[NotificacionLecturas] WITH CHECK ADD CONSTRAINT [FK_NotificacionLecturasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaPlantillaId_PlantillasDocumentoId' AND parent_object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaPlantillaId_PlantillasDocumentoId] FOREIGN KEY ([PlantillaDocumentoId]) REFERENCES [Cfg].[PlantillasDocumento]([PlantillaDocumentoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaTipoExportacionId_TiposExportacionId' AND parent_object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaTipoExportacionId_TiposExportacionId] FOREIGN KEY ([TipoExportacionId]) REFERENCES [Cfg].[TiposExportacion]([TipoExportacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaFormatoReporteId_FormatosReporteId' AND parent_object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaFormatoReporteId_FormatosReporteId] FOREIGN KEY ([FormatoReporteId]) REFERENCES [Cfg].[FormatosReporte]([FormatoReporteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesTipoExportacionId_TiposExportacionId' AND parent_object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    ALTER TABLE [App].[Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesTipoExportacionId_TiposExportacionId] FOREIGN KEY ([TipoExportacionId]) REFERENCES [Cfg].[TiposExportacion]([TipoExportacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesFormatoReporteId_FormatosReporteId' AND parent_object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    ALTER TABLE [App].[Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesFormatoReporteId_FormatosReporteId] FOREIGN KEY ([FormatoReporteId]) REFERENCES [Cfg].[FormatosReporte]([FormatoReporteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesUnidadOrganicaId_UnidadesOrganicasId' AND parent_object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    ALTER TABLE [App].[Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    ALTER TABLE [App].[Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_EventosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Aud].[Eventos]'))
    ALTER TABLE [Aud].[Eventos] WITH CHECK ADD CONSTRAINT [FK_EventosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SesionAuditoriasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Aud].[SesionAuditorias]'))
    ALTER TABLE [Aud].[SesionAuditorias] WITH CHECK ADD CONSTRAINT [FK_SesionAuditoriasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AccesosDenegadosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Aud].[AccesosDenegados]'))
    ALTER TABLE [Aud].[AccesosDenegados] WITH CHECK ADD CONSTRAINT [FK_AccesosDenegadosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyeccionesMensuales_ProyectoGestiones' AND parent_object_id = OBJECT_ID(N'[App].[ProyeccionesMensuales]'))
    ALTER TABLE [App].[ProyeccionesMensuales] WITH CHECK ADD CONSTRAINT [FK_ProyeccionesMensuales_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyeccionMensualSemanas_Proyecciones' AND parent_object_id = OBJECT_ID(N'[App].[ProyeccionMensualSemanas]'))
    ALTER TABLE [App].[ProyeccionMensualSemanas] WITH CHECK ADD CONSTRAINT [FK_ProyeccionMensualSemanas_Proyecciones] FOREIGN KEY ([ProyeccionMensualId]) REFERENCES [App].[ProyeccionesMensuales]([ProyeccionMensualId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CartasFianza_ProyectoGestiones' AND parent_object_id = OBJECT_ID(N'[App].[CartasFianza]'))
    ALTER TABLE [App].[CartasFianza] WITH CHECK ADD CONSTRAINT [FK_CartasFianza_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Valorizaciones_ProyectoGestiones' AND parent_object_id = OBJECT_ID(N'[App].[Valorizaciones]'))
    ALTER TABLE [App].[Valorizaciones] WITH CHECK ADD CONSTRAINT [FK_Valorizaciones_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
GO

-- Nonclustered Indexes
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Ubigeos_DepartamentoProvincia_NC' AND object_id = OBJECT_ID(N'[Cfg].[Ubigeos]'))
    CREATE NONCLUSTERED INDEX [IDX_Ubigeos_DepartamentoProvincia_NC] ON [Cfg].[Ubigeos]([Departamento], [Provincia]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UnidadesOrganicas_TipoUnidadId_NC' AND object_id = OBJECT_ID(N'[Sec].[UnidadesOrganicas]'))
    CREATE NONCLUSTERED INDEX [IDX_UnidadesOrganicas_TipoUnidadId_NC] ON [Sec].[UnidadesOrganicas]([TipoUnidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UnidadesOrganicas_UnidadOrganicaIdPadre_NC' AND object_id = OBJECT_ID(N'[Sec].[UnidadesOrganicas]'))
    CREATE NONCLUSTERED INDEX [IDX_UnidadesOrganicas_UnidadOrganicaIdPadre_NC] ON [Sec].[UnidadesOrganicas]([UnidadOrganicaIdPadre]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Usuarios_CodigoExterno_U' AND object_id = OBJECT_ID(N'[Sec].[Usuarios]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_Usuarios_CodigoExterno_U] ON [Sec].[Usuarios]([CodigoExterno]) WHERE [CodigoExterno] IS NOT NULL WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Usuarios_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[Sec].[Usuarios]'))
    CREATE NONCLUSTERED INDEX [IDX_Usuarios_UnidadOrganicaId_NC] ON [Sec].[Usuarios]([UnidadOrganicaId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Roles_PoliticaContrasenaId_NC' AND object_id = OBJECT_ID(N'[Sec].[Roles]'))
    CREATE NONCLUSTERED INDEX [IDX_Roles_PoliticaContrasenaId_NC] ON [Sec].[Roles]([PoliticaContrasenaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RolPermisos_PermisoId_NC' AND object_id = OBJECT_ID(N'[Sec].[RolPermisos]'))
    CREATE NONCLUSTERED INDEX [IDX_RolPermisos_PermisoId_NC] ON [Sec].[RolPermisos]([PermisoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UsuarioRoles_RolId_NC' AND object_id = OBJECT_ID(N'[Sec].[UsuarioRoles]'))
    CREATE NONCLUSTERED INDEX [IDX_UsuarioRoles_RolId_NC] ON [Sec].[UsuarioRoles]([RolId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UsuarioUnidades_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[Sec].[UsuarioUnidades]'))
    CREATE NONCLUSTERED INDEX [IDX_UsuarioUnidades_UnidadOrganicaId_NC] ON [Sec].[UsuarioUnidades]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Menus_MenuIdPadre_NC' AND object_id = OBJECT_ID(N'[Sec].[Menus]'))
    CREATE NONCLUSTERED INDEX [IDX_Menus_MenuIdPadre_NC] ON [Sec].[Menus]([MenuIdPadre]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Menus_PermisoId_NC' AND object_id = OBJECT_ID(N'[Sec].[Menus]'))
    CREATE NONCLUSTERED INDEX [IDX_Menus_PermisoId_NC] ON [Sec].[Menus]([PermisoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Sesiones_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Sec].[Sesiones]'))
    CREATE NONCLUSTERED INDEX [IDX_Sesiones_UsuarioId_NC] ON [Sec].[Sesiones]([UsuarioId], [FechaExpiracion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ParametroHistoriales_ParametroId_NC' AND object_id = OBJECT_ID(N'[Cfg].[ParametroHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_ParametroHistoriales_ParametroId_NC] ON [Cfg].[ParametroHistoriales]([ParametroId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ParametroHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Cfg].[ParametroHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_ParametroHistoriales_UsuarioId_NC] ON [Cfg].[ParametroHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Fuentes_MecanismoFuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[Fuentes]'))
    CREATE NONCLUSTERED INDEX [IDX_Fuentes_MecanismoFuenteId_NC] ON [Ext].[Fuentes]([MecanismoFuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SecretoReferencias_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[SecretoReferencias]'))
    CREATE NONCLUSTERED INDEX [IDX_SecretoReferencias_FuenteId_NC] ON [Ext].[SecretoReferencias]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TrabajosSincronizacion_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[TrabajosSincronizacion]'))
    CREATE NONCLUSTERED INDEX [IDX_TrabajosSincronizacion_FuenteId_NC] ON [Ext].[TrabajosSincronizacion]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_FuenteIdFechaCorte_NC' AND object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_FuenteIdFechaCorte_NC] ON [Ext].[LotesCarga]([FuenteId], [FechaCorte] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_TrabajoSincronizacionId_NC' AND object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_TrabajoSincronizacionId_NC] ON [Ext].[LotesCarga]([TrabajoSincronizacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_EstadoLoteId_NC' AND object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_EstadoLoteId_NC] ON [Ext].[LotesCarga]([EstadoLoteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Ext].[LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_UsuarioId_NC] ON [Ext].[LotesCarga]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ErroresCarga_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[ErroresCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_ErroresCarga_LoteCargaId_NC] ON [Ext].[ErroresCarga]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_EtapaProyectoId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_EtapaProyectoId_NC] ON [Ext].[CacheSspProyectos]([EtapaProyectoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_ModalidadEjecucionId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_ModalidadEjecucionId_NC] ON [Ext].[CacheSspProyectos]([ModalidadEjecucionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_EstadoProyectoId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_EstadoProyectoId_NC] ON [Ext].[CacheSspProyectos]([EstadoProyectoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_UbigeoId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_UbigeoId_NC] ON [Ext].[CacheSspProyectos]([UbigeoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_FuenteId_NC] ON [Ext].[CacheSspProyectos]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_LoteCargaId_NC] ON [Ext].[CacheSspProyectos]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheMefPresupuestos_CuiAnioMes_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheMefPresupuestos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_CuiAnioMes_NC] ON [Ext].[CacheMefPresupuestos]([Cui], [Anio], [Mes]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheMefPresupuestos_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheMefPresupuestos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_FuenteId_NC] ON [Ext].[CacheMefPresupuestos]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheMefPresupuestos_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheMefPresupuestos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_LoteCargaId_NC] ON [Ext].[CacheMefPresupuestos]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheCurvaSOficiales_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheCurvaSOficiales]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheCurvaSOficiales_FuenteId_NC] ON [Ext].[CacheCurvaSOficiales]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheCurvaSOficiales_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[CacheCurvaSOficiales]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheCurvaSOficiales_LoteCargaId_NC] ON [Ext].[CacheCurvaSOficiales]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_StagingCargas_LoteCargaIdCui_NC' AND object_id = OBJECT_ID(N'[Ext].[StagingCargas]'))
    CREATE NONCLUSTERED INDEX [IDX_StagingCargas_LoteCargaIdCui_NC] ON [Ext].[StagingCargas]([LoteCargaId], [Cui]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_StagingCargas_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[StagingCargas]'))
    CREATE NONCLUSTERED INDEX [IDX_StagingCargas_FuenteId_NC] ON [Ext].[StagingCargas]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Archivos_EntidadHash_U' AND object_id = OBJECT_ID(N'[App].[Archivos]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_Archivos_EntidadHash_U] ON [App].[Archivos]([EntidadTipo], [EntidadId], [HashSha256]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Archivos_TipoEvidenciaId_NC' AND object_id = OBJECT_ID(N'[App].[Archivos]'))
    CREATE NONCLUSTERED INDEX [IDX_Archivos_TipoEvidenciaId_NC] ON [App].[Archivos]([TipoEvidenciaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Archivos_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[Archivos]'))
    CREATE NONCLUSTERED INDEX [IDX_Archivos_UsuarioId_NC] ON [App].[Archivos]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UnidadOrganicaId_NC] ON [App].[ProyectoGestiones]([UnidadOrganicaId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UsuarioIdResponsable_NC' AND object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UsuarioIdResponsable_NC] ON [App].[ProyectoGestiones]([UsuarioIdResponsable]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_FuenteIdPrimaria_NC' AND object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_FuenteIdPrimaria_NC] ON [App].[ProyectoGestiones]([FuenteIdPrimaria]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_UnidadOrganicaId_U' AND object_id = OBJECT_ID(N'[Cfg].[AnticipacionesAlerta]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_UnidadOrganicaId_U] ON [Cfg].[AnticipacionesAlerta]([UnidadOrganicaId]) WHERE [UnidadOrganicaId] IS NOT NULL AND [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_ProyectoGestionId_U' AND object_id = OBJECT_ID(N'[Cfg].[AnticipacionesAlerta]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_ProyectoGestionId_U] ON [Cfg].[AnticipacionesAlerta]([ProyectoGestionId]) WHERE [ProyectoGestionId] IS NOT NULL AND [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_ProyectoEstadoFecha_NC' AND object_id = OBJECT_ID(N'[App].[Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_ProyectoEstadoFecha_NC] ON [App].[Hitos]([ProyectoGestionId], [EstadoHito], [FechaProgramada]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_FuenteId_NC' AND object_id = OBJECT_ID(N'[App].[Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_FuenteId_NC] ON [App].[Hitos]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[App].[Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_LoteCargaId_NC] ON [App].[Hitos]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_HitoReprogramaciones_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[HitoReprogramaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_HitoReprogramaciones_HitoId_NC] ON [App].[HitoReprogramaciones]([HitoId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_HitoReprogramaciones_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[HitoReprogramaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_HitoReprogramaciones_UsuarioId_NC] ON [App].[HitoReprogramaciones]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientosSemanales_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_ArchivoId_NC] ON [App].[SeguimientosSemanales]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientosSemanales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_UsuarioId_NC] ON [App].[SeguimientosSemanales]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientoHitos_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[SeguimientoHitos]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientoHitos_HitoId_NC] ON [App].[SeguimientoHitos]([HitoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RevisionesRiesgo_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[RevisionesRiesgo]'))
    CREATE NONCLUSTERED INDEX [IDX_RevisionesRiesgo_UsuarioId_NC] ON [App].[RevisionesRiesgo]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_MetaPriorizadaId_NC' AND object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_MetaPriorizadaId_NC] ON [App].[Priorizaciones]([MetaPriorizadaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_ArchivoId_NC] ON [App].[Priorizaciones]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_UsuarioId_NC] ON [App].[Priorizaciones]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_ProyectoGestionId_NC' AND object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_ProyectoGestionId_NC] ON [App].[PriorizacionHistoriales]([ProyectoGestionId], [FechaEvento] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_AccionPriorizacionId_NC' AND object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_AccionPriorizacionId_NC] ON [App].[PriorizacionHistoriales]([AccionPriorizacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_ArchivoId_NC] ON [App].[PriorizacionHistoriales]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[PriorizacionHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_UsuarioId_NC] ON [App].[PriorizacionHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_ProyectoEstado_NC' AND object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_ProyectoEstado_NC] ON [App].[ContrastesFuente]([ProyectoGestionId], [EstadoConciliacionId], [SuperaUmbral]) INCLUDE ([DiferenciaAbs]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_FuenteIdPrimaria_NC' AND object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_FuenteIdPrimaria_NC] ON [App].[ContrastesFuente]([FuenteIdPrimaria]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_FuenteIdSecundaria_NC' AND object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_FuenteIdSecundaria_NC] ON [App].[ContrastesFuente]([FuenteIdSecundaria]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_UsuarioIdConciliador_NC' AND object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_UsuarioIdConciliador_NC] ON [App].[ContrastesFuente]([UsuarioIdConciliador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_ProyectoEstado_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_ProyectoEstado_NC] ON [App].[Riesgos]([ProyectoGestionId], [EstadoRiesgoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_NivelValidacion_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_NivelValidacion_NC] ON [App].[Riesgos]([NivelRiesgoId], [EstadoValidacion]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_HitoId_NC] ON [App].[Riesgos]([HitoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_ComponenteObraId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_ComponenteObraId_NC] ON [App].[Riesgos]([ComponenteObraId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_OrigenRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_OrigenRiesgoId_NC] ON [App].[Riesgos]([OrigenRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EscalaProbabilidadId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EscalaProbabilidadId_NC] ON [App].[Riesgos]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EscalaImpactoId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EscalaImpactoId_NC] ON [App].[Riesgos]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UmbralRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UmbralRiesgoId_NC] ON [App].[Riesgos]([UmbralRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EstrategiaRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EstrategiaRiesgoId_NC] ON [App].[Riesgos]([EstrategiaRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdValidador_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdValidador_NC] ON [App].[Riesgos]([UsuarioIdValidador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdRechazo_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdRechazo_NC] ON [App].[Riesgos]([UsuarioIdRechazo]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdRegistrador_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdRegistrador_NC] ON [App].[Riesgos]([UsuarioIdRegistrador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdActualizador_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdActualizador_NC] ON [App].[Riesgos]([UsuarioIdActualizador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoCategorias_CategoriaRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoCategorias]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoCategorias_CategoriaRiesgoId_NC] ON [App].[RiesgoCategorias]([CategoriaRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_RiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_RiesgoId_NC] ON [App].[RiesgoHistoriales]([RiesgoId], [FechaEvento] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_EscalaProbabilidadId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_EscalaProbabilidadId_NC] ON [App].[RiesgoHistoriales]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_EscalaImpactoId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_EscalaImpactoId_NC] ON [App].[RiesgoHistoriales]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_UmbralRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_UmbralRiesgoId_NC] ON [App].[RiesgoHistoriales]([UmbralRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_UsuarioId_NC] ON [App].[RiesgoHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAcciones_RiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[PlanAcciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAcciones_RiesgoId_NC] ON [App].[PlanAcciones]([RiesgoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAccionEvidencias_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[PlanAccionEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_ArchivoId_NC] ON [App].[PlanAccionEvidencias]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAccionEvidencias_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[PlanAccionEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_UsuarioId_NC] ON [App].[PlanAccionEvidencias]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoSugerencias_Codigo_U' AND object_id = OBJECT_ID(N'[App].[RiesgoSugerencias]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_Codigo_U] ON [App].[RiesgoSugerencias]([Codigo]) WHERE [Codigo] IS NOT NULL WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoSugerencias_EscalaProbabilidadId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoSugerencias]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_EscalaProbabilidadId_NC] ON [App].[RiesgoSugerencias]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoSugerencias_EscalaImpactoId_NC' AND object_id = OBJECT_ID(N'[App].[RiesgoSugerencias]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_EscalaImpactoId_NC] ON [App].[RiesgoSugerencias]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_ProyectoEstadoFecha_NC' AND object_id = OBJECT_ID(N'[App].[Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_ProyectoEstadoFecha_NC] ON [App].[Compromisos]([ProyectoGestionId], [EstadoCompromiso], [FechaCompromiso]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_TipoEstadoFecha_NC' AND object_id = OBJECT_ID(N'[App].[Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_TipoEstadoFecha_NC] ON [App].[Compromisos]([TipoCompromiso], [EstadoCompromiso], [FechaCompromiso]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_UsuarioId_NC] ON [App].[Compromisos]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoHistoriales_CompromisoId_NC' AND object_id = OBJECT_ID(N'[App].[CompromisoHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoHistoriales_CompromisoId_NC] ON [App].[CompromisoHistoriales]([CompromisoId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[CompromisoHistoriales]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoHistoriales_UsuarioId_NC] ON [App].[CompromisoHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoEvidencias_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[CompromisoEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_ArchivoId_NC] ON [App].[CompromisoEvidencias]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoEvidencias_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[CompromisoEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_UsuarioId_NC] ON [App].[CompromisoEvidencias]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_SeveridadProyecto_NC' AND object_id = OBJECT_ID(N'[App].[Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_SeveridadProyecto_NC] ON [App].[Alertas]([Severidad], [ProyectoGestionId]) WHERE [Vigente] = 'S' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_TipoAlertaId_NC' AND object_id = OBJECT_ID(N'[App].[Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_TipoAlertaId_NC] ON [App].[Alertas]([TipoAlertaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_RiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_RiesgoId_NC] ON [App].[Alertas]([RiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_PlanAccionId_NC' AND object_id = OBJECT_ID(N'[App].[Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_PlanAccionId_NC] ON [App].[Alertas]([PlanAccionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_HitoId_NC] ON [App].[Alertas]([HitoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_ContrasteFuenteId_NC' AND object_id = OBJECT_ID(N'[App].[Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_ContrasteFuenteId_NC] ON [App].[Alertas]([ContrasteFuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Notificaciones_UsuarioIdFecha_NC' AND object_id = OBJECT_ID(N'[App].[Notificaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Notificaciones_UsuarioIdFecha_NC] ON [App].[Notificaciones]([UsuarioId], [FechaEnvio] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Notificaciones_AlertaId_NC' AND object_id = OBJECT_ID(N'[App].[Notificaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Notificaciones_AlertaId_NC] ON [App].[Notificaciones]([AlertaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_NotificacionLecturas_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[NotificacionLecturas]'))
    CREATE NONCLUSTERED INDEX [IDX_NotificacionLecturas_UsuarioId_NC] ON [App].[NotificacionLecturas]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_ProyectoGestionId_NC' AND object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_ProyectoGestionId_NC] ON [App].[GeneracionesAyudaMemoria]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_PlantillaDocumentoId_NC' AND object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_PlantillaDocumentoId_NC] ON [App].[GeneracionesAyudaMemoria]([PlantillaDocumentoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_TipoExportacionId_NC' AND object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_TipoExportacionId_NC] ON [App].[GeneracionesAyudaMemoria]([TipoExportacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_FormatoReporteId_NC' AND object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_FormatoReporteId_NC] ON [App].[GeneracionesAyudaMemoria]([FormatoReporteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_UsuarioId_NC] ON [App].[GeneracionesAyudaMemoria]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_UsuarioIdFecha_NC' AND object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_UsuarioIdFecha_NC] ON [App].[Exportaciones]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_TipoExportacionId_NC' AND object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_TipoExportacionId_NC] ON [App].[Exportaciones]([TipoExportacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_FormatoReporteId_NC' AND object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_FormatoReporteId_NC] ON [App].[Exportaciones]([FormatoReporteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[App].[Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_UnidadOrganicaId_NC] ON [App].[Exportaciones]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Eventos_EntidadFecha_NC' AND object_id = OBJECT_ID(N'[Aud].[Eventos]'))
    CREATE NONCLUSTERED INDEX [IDX_Eventos_EntidadFecha_NC] ON [Aud].[Eventos]([NombreEntidad], [EntidadId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Eventos_UsuarioIdFecha_NC' AND object_id = OBJECT_ID(N'[Aud].[Eventos]'))
    CREATE NONCLUSTERED INDEX [IDX_Eventos_UsuarioIdFecha_NC] ON [Aud].[Eventos]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Eventos_CorrelacionId_NC' AND object_id = OBJECT_ID(N'[Aud].[Eventos]'))
    CREATE NONCLUSTERED INDEX [IDX_Eventos_CorrelacionId_NC] ON [Aud].[Eventos]([CorrelacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SesionAuditorias_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Aud].[SesionAuditorias]'))
    CREATE NONCLUSTERED INDEX [IDX_SesionAuditorias_UsuarioId_NC] ON [Aud].[SesionAuditorias]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AccesosDenegados_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Aud].[AccesosDenegados]'))
    CREATE NONCLUSTERED INDEX [IDX_AccesosDenegados_UsuarioId_NC] ON [Aud].[AccesosDenegados]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CartasFianza_ProyectoVencimiento_NC' AND object_id = OBJECT_ID(N'[App].[CartasFianza]'))
    CREATE NONCLUSTERED INDEX [IDX_CartasFianza_ProyectoVencimiento_NC] ON [App].[CartasFianza]([ProyectoGestionId], [FechaVencimiento]) WITH (FILLFACTOR = 80);

-- Indices unicos filtrados (soft-delete)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Priorizaciones_ProyectoGestionId' AND object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Priorizaciones_ProyectoGestionId] ON [App].[Priorizaciones]([ProyectoGestionId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ProyeccionesMensuales_ProyectoMes' AND object_id = OBJECT_ID(N'[App].[ProyeccionesMensuales]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_ProyeccionesMensuales_ProyectoMes] ON [App].[ProyeccionesMensuales]([ProyectoGestionId], [AnioMes]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Valorizaciones_ProyectoNum' AND object_id = OBJECT_ID(N'[App].[Valorizaciones]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Valorizaciones_ProyectoNum] ON [App].[Valorizaciones]([ProyectoGestionId], [NumeroValorizacion]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ProyeccionesFinancieras_Periodo' AND object_id = OBJECT_ID(N'[App].[ProyeccionesFinancieras]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_ProyeccionesFinancieras_Periodo] ON [App].[ProyeccionesFinancieras]([ProyectoGestionId], [Anio], [Mes]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SeguimientosSemanales_ProyectoFechaCorte' AND object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_SeguimientosSemanales_ProyectoFechaCorte] ON [App].[SeguimientosSemanales]([ProyectoGestionId], [FechaCorte]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Hitos_ProyectoCodigo' AND object_id = OBJECT_ID(N'[App].[Hitos]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Hitos_ProyectoCodigo] ON [App].[Hitos]([ProyectoGestionId], [CodigoHito]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SeguimientoHitos_SeguimientoHito' AND object_id = OBJECT_ID(N'[App].[SeguimientoHitos]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_SeguimientoHitos_SeguimientoHito] ON [App].[SeguimientoHitos]([SeguimientoSemanalId], [HitoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_PlanAccionEvidencias_PlanArchivo' AND object_id = OBJECT_ID(N'[App].[PlanAccionEvidencias]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_PlanAccionEvidencias_PlanArchivo] ON [App].[PlanAccionEvidencias]([PlanAccionId], [ArchivoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CompromisoEvidencias_CompromisoArchivo' AND object_id = OBJECT_ID(N'[App].[CompromisoEvidencias]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_CompromisoEvidencias_CompromisoArchivo] ON [App].[CompromisoEvidencias]([CompromisoId], [ArchivoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);

-- Indices no filtrados para cobertura de FKs
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionMensualSemanas_ProyeccionMensualId_NC' AND object_id = OBJECT_ID(N'[App].[ProyeccionMensualSemanas]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyeccionMensualSemanas_ProyeccionMensualId_NC] ON [App].[ProyeccionMensualSemanas]([ProyeccionMensualId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_ProyectoGestionId_NC' AND object_id = OBJECT_ID(N'[App].[Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_ProyectoGestionId_NC] ON [App].[Alertas]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_EstadoConciliacionId_NC' AND object_id = OBJECT_ID(N'[App].[ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_EstadoConciliacionId_NC] ON [App].[ContrastesFuente]([EstadoConciliacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EstadoRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EstadoRiesgoId_NC] ON [App].[Riesgos]([EstadoRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Usuarios_UnidadOrganicaId_FK' AND object_id = OBJECT_ID(N'[Sec].[Usuarios]'))
    CREATE NONCLUSTERED INDEX [IDX_Usuarios_UnidadOrganicaId_FK] ON [Sec].[Usuarios]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UsuarioRoles_RolId_FK' AND object_id = OBJECT_ID(N'[Sec].[UsuarioRoles]'))
    CREATE NONCLUSTERED INDEX [IDX_UsuarioRoles_RolId_FK] ON [Sec].[UsuarioRoles]([RolId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UnidadOrganicaId_FK' AND object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UnidadOrganicaId_FK] ON [App].[ProyectoGestiones]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UsuarioIdResponsable_FK' AND object_id = OBJECT_ID(N'[App].[ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UsuarioIdResponsable_FK] ON [App].[ProyectoGestiones]([UsuarioIdResponsable]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_UnidadOrganicaId_FK' AND object_id = OBJECT_ID(N'[Cfg].[AnticipacionesAlerta]'))
    CREATE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_UnidadOrganicaId_FK] ON [Cfg].[AnticipacionesAlerta]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[Cfg].[AnticipacionesAlerta]'))
    CREATE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_ProyectoGestionId_FK] ON [Cfg].[AnticipacionesAlerta]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_ProyectoGestionId_FK] ON [App].[Riesgos]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_NivelRiesgoId_FK' AND object_id = OBJECT_ID(N'[App].[Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_NivelRiesgoId_FK] ON [App].[Riesgos]([NivelRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAcciones_RiesgoId_FK' AND object_id = OBJECT_ID(N'[App].[PlanAcciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAcciones_RiesgoId_FK] ON [App].[PlanAcciones]([RiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_ProyectoGestionId_FK] ON [App].[Compromisos]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_ProyectoGestionId_FK] ON [App].[Priorizaciones]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionesMensuales_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[ProyeccionesMensuales]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyeccionesMensuales_ProyectoGestionId_FK] ON [App].[ProyeccionesMensuales]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Valorizaciones_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[Valorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Valorizaciones_ProyectoGestionId_FK] ON [App].[Valorizaciones]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionesFinancieras_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[ProyeccionesFinancieras]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyeccionesFinancieras_ProyectoGestionId_FK] ON [App].[ProyeccionesFinancieras]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientosSemanales_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[SeguimientosSemanales]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_ProyectoGestionId_FK] ON [App].[SeguimientosSemanales]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_ProyectoGestionId_FK] ON [App].[Hitos]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientoHitos_SeguimientoSemanalId_FK' AND object_id = OBJECT_ID(N'[App].[SeguimientoHitos]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientoHitos_SeguimientoSemanalId_FK] ON [App].[SeguimientoHitos]([SeguimientoSemanalId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAccionEvidencias_PlanAccionId_FK' AND object_id = OBJECT_ID(N'[App].[PlanAccionEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_PlanAccionId_FK] ON [App].[PlanAccionEvidencias]([PlanAccionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoEvidencias_CompromisoId_FK' AND object_id = OBJECT_ID(N'[App].[CompromisoEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_CompromisoId_FK] ON [App].[CompromisoEvidencias]([CompromisoId]) WITH (FILLFACTOR = 80);
GO

-- View
CREATE OR ALTER VIEW [App].[vw_ProyectoConsolidado]
AS
SELECT
    pg.[ProyectoGestionId],
    pg.[Cui],
    COALESCE(pg.[NombreCorto], LEFT(csp.[NombreOficial], 150)) AS [NombreCorto],
    csp.[NombreOficial],
    uo.[Codigo]                AS [UnidadOrganicaCodigo],
    uo.[Sigla]                 AS [UnidadOrganicaSigla],
    pg.[TipoCartera],
    ep.[Codigo]                AS [EtapaProyectoCodigo],
    ep.[Descripcion]           AS [EtapaProyectoDescripcion],
    me.[Codigo]                AS [ModalidadEjecucionCodigo],
    me.[Descripcion]           AS [ModalidadEjecucionDescripcion],
    es.[Codigo]                AS [EstadoProyectoCodigo],
    es.[Descripcion]           AS [EstadoProyectoDescripcion],
    ub.[CodigoUbigeo],
    ub.[Departamento],
    ub.[Provincia],
    ub.[Distrito],
    ub.[ZonaGeografica],
    csp.[Latitud],
    csp.[Longitud],
    csp.[Beneficiarios],
    csp.[Conexiones],
    csp.[CostoInversion],
    csp.[DeficitEstimado],
    csp.[AvanceFisicoReal],
    csp.[AvanceFisicoProg],
    csp.[RitmoSemanal],
    csp.[FechaTerminoVigente],
    csp.[FechaCorte]           AS [FechaCorteSsp],
    cmp.[Anio]                 AS [AnioPresupuestal],
    cmp.[Pia],
    cmp.[Pim],
    cmp.[Certificado],
    cmp.[Comprometido],
    cmp.[Devengado],
    cmp.[Girado],
    cmp.[EstadoSsi],
    pg.[CulminaAnioVigente],
    pg.[EsMultianualSiguiente],
    pg.[EsSaldoObra],
    pg.[EsCarteraPriorizadaMvcs],
    pg.[UsuarioIdResponsable],
    pr.[TipoPriorizacion],
    mp.[Descripcion]           AS [MetaPriorizadaDescripcion],
    pr.[FechaMeta]             AS [PriorizacionFechaMeta]
FROM [App].[ProyectoGestiones] AS pg
INNER JOIN [Ext].[CacheSspProyectos] AS csp
    ON csp.[Cui] = pg.[Cui]
INNER JOIN [Sec].[UnidadesOrganicas] AS uo
    ON uo.[UnidadOrganicaId] = pg.[UnidadOrganicaId]
INNER JOIN [Cfg].[EtapasProyecto] AS ep
    ON ep.[EtapaProyectoId] = csp.[EtapaProyectoId]
INNER JOIN [Cfg].[ModalidadesEjecucion] AS me
    ON me.[ModalidadEjecucionId] = csp.[ModalidadEjecucionId]
INNER JOIN [Cfg].[EstadosProyecto] AS es
    ON es.[EstadoProyectoId] = csp.[EstadoProyectoId]
LEFT JOIN [Cfg].[Ubigeos] AS ub
    ON ub.[UbigeoId] = csp.[UbigeoId] AND ub.[Eliminado] = 'N'
LEFT JOIN [App].[Priorizaciones] AS pr
    ON pr.[ProyectoGestionId] = pg.[ProyectoGestionId] AND pr.[Eliminado] = 'N' AND pr.[Activo] = 'S'
LEFT JOIN [Cfg].[MetasPriorizadas] AS mp
    ON mp.[MetaPriorizadaId] = pr.[MetaPriorizadaId]
OUTER APPLY (
    SELECT TOP (1)
        m.[Anio], m.[Pia], m.[Pim], m.[Certificado], m.[Comprometido], m.[Devengado], m.[Girado], m.[EstadoSsi]
    FROM [Ext].[CacheMefPresupuestos] AS m
    WHERE m.[Cui] = pg.[Cui] AND m.[Mes] = 0
    ORDER BY m.[Anio] DESC, m.[FechaCorte] DESC
) AS cmp
WHERE pg.[Eliminado] = 'N' AND pg.[Activo] = 'S';
GO

-- Extended Properties
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[vw_ProyectoConsolidado]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Vista canonica que une gestion propia PNSR con caches SSP y MEF sin duplicar columnas.', N'SCHEMA', N'App', N'VIEW', N'vw_ProyectoConsolidado';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[ProyectoGestiones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Gestion propia PNSR enlazada por CUI unico; no duplica datos maestros de SSP/MEF/SEACE.', N'SCHEMA', N'App', N'TABLE', N'ProyectoGestiones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[CacheSspProyectos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Cache de solo lectura sincronizado desde SSP por CUI; nunca editable desde UI.', N'SCHEMA', N'Ext', N'TABLE', N'CacheSspProyectos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[CacheMefPresupuestos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Cache de ejecucion presupuestal publica MEF (D2) o carga CSV controlada.', N'SCHEMA', N'Ext', N'TABLE', N'CacheMefPresupuestos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[ContrastesFuente]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Contraste auditable de avance fisico SSP vs segunda fuente (D3).', N'SCHEMA', N'App', N'TABLE', N'ContrastesFuente';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[Archivos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Metadatos e integridad SHA-256 de archivos en Drive detras de IFileStorage (D7).', N'SCHEMA', N'App', N'TABLE', N'Archivos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Aud].[Eventos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Auditoria inmutable append-only de cambios en negocio, configuracion y seguridad (D6).', N'SCHEMA', N'Aud', N'TABLE', N'Eventos';
GO
