-- 04_ForeignKeys_Indexes.sql | BD_SIGEPIR
USE [BD_SIGEPIR];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestiones_UsuarioValidador' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    ALTER TABLE [App].[TRS_ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestiones_UsuarioValidador] FOREIGN KEY ([UsuarioIdValidador]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanales_UsuarioValidador' AND parent_object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    ALTER TABLE [App].[TRS_SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanales_UsuarioValidador] FOREIGN KEY ([UsuarioIdValidador]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_DestrabeFichas_ProyectoGestion' AND parent_object_id = OBJECT_ID(N'[App].[TRS_DestrabeFichas]'))
    ALTER TABLE [App].[TRS_DestrabeFichas] WITH CHECK ADD CONSTRAINT [FK_DestrabeFichas_ProyectoGestion] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_DestrabeFichas_ProyectoGestionId_U' AND object_id = OBJECT_ID(N'[App].[TRS_DestrabeFichas]'))
    CREATE UNIQUE INDEX [IDX_DestrabeFichas_ProyectoGestionId_U] ON [App].[TRS_DestrabeFichas]([ProyectoGestionId]) WHERE [Eliminado] = 'N';
GO

-- Foreign Keys
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ReglasAlertaTipoAlertaId_TiposAlertaTipoAlertaId' AND parent_object_id = OBJECT_ID(N'[Cfg].[GEN_ReglasAlerta]'))
    ALTER TABLE [Cfg].[GEN_ReglasAlerta] WITH CHECK ADD CONSTRAINT [FK_ReglasAlertaTipoAlertaId_TiposAlertaTipoAlertaId] FOREIGN KEY ([TipoAlertaId]) REFERENCES [Cfg].[MAE_TiposAlerta]([TipoAlertaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UnidadesOrganicasTipoUnidadId_TiposUnidadTipoUnidadId' AND parent_object_id = OBJECT_ID(N'[Sec].[MAE_UnidadesOrganicas]'))
    ALTER TABLE [Sec].[MAE_UnidadesOrganicas] WITH CHECK ADD CONSTRAINT [FK_UnidadesOrganicasTipoUnidadId_TiposUnidadTipoUnidadId] FOREIGN KEY ([TipoUnidadId]) REFERENCES [Cfg].[MAE_TiposUnidad]([TipoUnidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UnidadesOrganicasPadre_UnidadesOrganicasUnidadOrganicaId' AND parent_object_id = OBJECT_ID(N'[Sec].[MAE_UnidadesOrganicas]'))
    ALTER TABLE [Sec].[MAE_UnidadesOrganicas] WITH CHECK ADD CONSTRAINT [FK_UnidadesOrganicasPadre_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaIdPadre]) REFERENCES [Sec].[MAE_UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuariosUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId' AND parent_object_id = OBJECT_ID(N'[Sec].[MAE_Usuarios]'))
    ALTER TABLE [Sec].[MAE_Usuarios] WITH CHECK ADD CONSTRAINT [FK_UsuariosUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[MAE_UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolesPoliticaContrasenaId_PoliticasContrasenaId' AND parent_object_id = OBJECT_ID(N'[Sec].[MAE_Roles]'))
    ALTER TABLE [Sec].[MAE_Roles] WITH CHECK ADD CONSTRAINT [FK_RolesPoliticaContrasenaId_PoliticasContrasenaId] FOREIGN KEY ([PoliticaContrasenaId]) REFERENCES [Sec].[GEN_PoliticasContrasena]([PoliticaContrasenaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolPermisosRolId_RolesRolId' AND parent_object_id = OBJECT_ID(N'[Sec].[REL_RolPermisos]'))
    ALTER TABLE [Sec].[REL_RolPermisos] WITH CHECK ADD CONSTRAINT [FK_RolPermisosRolId_RolesRolId] FOREIGN KEY ([RolId]) REFERENCES [Sec].[MAE_Roles]([RolId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolPermisosPermisoId_PermisosPermisoId' AND parent_object_id = OBJECT_ID(N'[Sec].[REL_RolPermisos]'))
    ALTER TABLE [Sec].[REL_RolPermisos] WITH CHECK ADD CONSTRAINT [FK_RolPermisosPermisoId_PermisosPermisoId] FOREIGN KEY ([PermisoId]) REFERENCES [Sec].[MAE_Permisos]([PermisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioRolesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Sec].[REL_UsuarioRoles]'))
    ALTER TABLE [Sec].[REL_UsuarioRoles] WITH CHECK ADD CONSTRAINT [FK_UsuarioRolesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioRolesRolId_RolesRolId' AND parent_object_id = OBJECT_ID(N'[Sec].[REL_UsuarioRoles]'))
    ALTER TABLE [Sec].[REL_UsuarioRoles] WITH CHECK ADD CONSTRAINT [FK_UsuarioRolesRolId_RolesRolId] FOREIGN KEY ([RolId]) REFERENCES [Sec].[MAE_Roles]([RolId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioUnidadesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Sec].[REL_UsuarioUnidades]'))
    ALTER TABLE [Sec].[REL_UsuarioUnidades] WITH CHECK ADD CONSTRAINT [FK_UsuarioUnidadesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UsuarioUnidadesUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId' AND parent_object_id = OBJECT_ID(N'[Sec].[REL_UsuarioUnidades]'))
    ALTER TABLE [Sec].[REL_UsuarioUnidades] WITH CHECK ADD CONSTRAINT [FK_UsuarioUnidadesUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[MAE_UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MenusMenuIdPadre_MenusMenuId' AND parent_object_id = OBJECT_ID(N'[Sec].[MAE_Menus]'))
    ALTER TABLE [Sec].[MAE_Menus] WITH CHECK ADD CONSTRAINT [FK_MenusMenuIdPadre_MenusMenuId] FOREIGN KEY ([MenuIdPadre]) REFERENCES [Sec].[MAE_Menus]([MenuId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MenusPermisoId_PermisosPermisoId' AND parent_object_id = OBJECT_ID(N'[Sec].[MAE_Menus]'))
    ALTER TABLE [Sec].[MAE_Menus] WITH CHECK ADD CONSTRAINT [FK_MenusPermisoId_PermisosPermisoId] FOREIGN KEY ([PermisoId]) REFERENCES [Sec].[MAE_Permisos]([PermisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SesionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Sec].[TRS_Sesiones]'))
    ALTER TABLE [Sec].[TRS_Sesiones] WITH CHECK ADD CONSTRAINT [FK_SesionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParametroHistorialesParametroId_ParametrosParametroId' AND parent_object_id = OBJECT_ID(N'[Cfg].[HST_Parametros]'))
    ALTER TABLE [Cfg].[HST_Parametros] WITH CHECK ADD CONSTRAINT [FK_ParametroHistorialesParametroId_ParametrosParametroId] FOREIGN KEY ([ParametroId]) REFERENCES [Cfg].[GEN_Parametros]([ParametroId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ParametroHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Cfg].[HST_Parametros]'))
    ALTER TABLE [Cfg].[HST_Parametros] WITH CHECK ADD CONSTRAINT [FK_ParametroHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FuentesMecanismoFuenteId_MecanismosFuenteMecanismoFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[MAE_Fuentes]'))
    ALTER TABLE [Ext].[MAE_Fuentes] WITH CHECK ADD CONSTRAINT [FK_FuentesMecanismoFuenteId_MecanismosFuenteMecanismoFuenteId] FOREIGN KEY ([MecanismoFuenteId]) REFERENCES [Cfg].[MAE_MecanismosFuente]([MecanismoFuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SecretoReferenciasFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[GEN_SecretoReferencias]'))
    ALTER TABLE [Ext].[GEN_SecretoReferencias] WITH CHECK ADD CONSTRAINT [FK_SecretoReferenciasFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_MapeoCamposFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[GEN_MapeoCampos]'))
    ALTER TABLE [Ext].[GEN_MapeoCampos] WITH CHECK ADD CONSTRAINT [FK_MapeoCamposFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TrabajosSincronizacionFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[GEN_TrabajosSincronizacion]'))
    ALTER TABLE [Ext].[GEN_TrabajosSincronizacion] WITH CHECK ADD CONSTRAINT [FK_TrabajosSincronizacionFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    ALTER TABLE [Ext].[TRS_LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaTrabajoSincronizacionId_TrabajosSincronizacionId' AND parent_object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    ALTER TABLE [Ext].[TRS_LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaTrabajoSincronizacionId_TrabajosSincronizacionId] FOREIGN KEY ([TrabajoSincronizacionId]) REFERENCES [Ext].[GEN_TrabajosSincronizacion]([TrabajoSincronizacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaEstadoLoteId_EstadosLoteEstadoLoteId' AND parent_object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    ALTER TABLE [Ext].[TRS_LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaEstadoLoteId_EstadosLoteEstadoLoteId] FOREIGN KEY ([EstadoLoteId]) REFERENCES [Cfg].[MAE_EstadosLote]([EstadoLoteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_LotesCargaUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    ALTER TABLE [Ext].[TRS_LotesCarga] WITH CHECK ADD CONSTRAINT [FK_LotesCargaUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ErroresCargaLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[LOG_ErroresCarga]'))
    ALTER TABLE [Ext].[LOG_ErroresCarga] WITH CHECK ADD CONSTRAINT [FK_ErroresCargaLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[TRS_LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosEtapaProyectoId_EtapasProyectoEtapaProyectoId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    ALTER TABLE [Ext].[TMP_SspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosEtapaProyectoId_EtapasProyectoEtapaProyectoId] FOREIGN KEY ([EtapaProyectoId]) REFERENCES [Cfg].[MAE_EtapasProyecto]([EtapaProyectoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosModalidadEjecucionId_ModalidadesEjecucionId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    ALTER TABLE [Ext].[TMP_SspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosModalidadEjecucionId_ModalidadesEjecucionId] FOREIGN KEY ([ModalidadEjecucionId]) REFERENCES [Cfg].[MAE_ModalidadesEjecucion]([ModalidadEjecucionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosEstadoProyectoId_EstadosProyectoEstadoProyectoId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    ALTER TABLE [Ext].[TMP_SspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosEstadoProyectoId_EstadosProyectoEstadoProyectoId] FOREIGN KEY ([EstadoProyectoId]) REFERENCES [Cfg].[MAE_EstadosProyecto]([EstadoProyectoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosUbigeoId_UbigeosUbigeoId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    ALTER TABLE [Ext].[TMP_SspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosUbigeoId_UbigeosUbigeoId] FOREIGN KEY ([UbigeoId]) REFERENCES [Cfg].[MAE_Ubigeos]([UbigeoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    ALTER TABLE [Ext].[TMP_SspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheSspProyectosLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    ALTER TABLE [Ext].[TMP_SspProyectos] WITH CHECK ADD CONSTRAINT [FK_CacheSspProyectosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[TRS_LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheMefPresupuestosFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]'))
    ALTER TABLE [Ext].[TMP_MefPresupuestos] WITH CHECK ADD CONSTRAINT [FK_CacheMefPresupuestosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheMefPresupuestosLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]'))
    ALTER TABLE [Ext].[TMP_MefPresupuestos] WITH CHECK ADD CONSTRAINT [FK_CacheMefPresupuestosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[TRS_LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheCurvaSOficialesFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_CurvaSOficiales]'))
    ALTER TABLE [Ext].[TMP_CurvaSOficiales] WITH CHECK ADD CONSTRAINT [FK_CacheCurvaSOficialesFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CacheCurvaSOficialesLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_CurvaSOficiales]'))
    ALTER TABLE [Ext].[TMP_CurvaSOficiales] WITH CHECK ADD CONSTRAINT [FK_CacheCurvaSOficialesLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[TRS_LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StagingCargasLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_Cargas]'))
    ALTER TABLE [Ext].[TMP_Cargas] WITH CHECK ADD CONSTRAINT [FK_StagingCargasLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[TRS_LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_StagingCargasFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[Ext].[TMP_Cargas]'))
    ALTER TABLE [Ext].[TMP_Cargas] WITH CHECK ADD CONSTRAINT [FK_StagingCargasFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ArchivosTipoEvidenciaId_TiposEvidenciaTipoEvidenciaId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Archivos]'))
    ALTER TABLE [App].[TRS_Archivos] WITH CHECK ADD CONSTRAINT [FK_ArchivosTipoEvidenciaId_TiposEvidenciaTipoEvidenciaId] FOREIGN KEY ([TipoEvidenciaId]) REFERENCES [Cfg].[MAE_TiposEvidencia]([TipoEvidenciaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ArchivosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Archivos]'))
    ALTER TABLE [App].[TRS_Archivos] WITH CHECK ADD CONSTRAINT [FK_ArchivosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesCui_CacheSspProyectosCui' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    ALTER TABLE [App].[TRS_ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesCui_CacheSspProyectosCui] FOREIGN KEY ([Cui]) REFERENCES [Ext].[TMP_SspProyectos]([Cui]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesUnidadOrganicaId_UnidadesOrganicasId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    ALTER TABLE [App].[TRS_ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[MAE_UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesUsuarioIdResponsable_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    ALTER TABLE [App].[TRS_ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesUsuarioIdResponsable_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdResponsable]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyectoGestionesFuenteIdPrimaria_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    ALTER TABLE [App].[TRS_ProyectoGestiones] WITH CHECK ADD CONSTRAINT [FK_ProyectoGestionesFuenteIdPrimaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdPrimaria]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnticipacionesAlertaUnidadOrganicaId_UnidadesOrganicasId' AND parent_object_id = OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]'))
    ALTER TABLE [Cfg].[GEN_AnticipacionesAlerta] WITH CHECK ADD CONSTRAINT [FK_AnticipacionesAlertaUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[MAE_UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AnticipacionesAlertaProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]'))
    ALTER TABLE [Cfg].[GEN_AnticipacionesAlerta] WITH CHECK ADD CONSTRAINT [FK_AnticipacionesAlertaProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyeccionesFinancierasProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyeccionesFinancieras]'))
    ALTER TABLE [App].[TRS_ProyeccionesFinancieras] WITH CHECK ADD CONSTRAINT [FK_ProyeccionesFinancierasProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitosProyectoGestionId_ProyectoGestionesProyectoGestionId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    ALTER TABLE [App].[TRS_Hitos] WITH CHECK ADD CONSTRAINT [FK_HitosProyectoGestionId_ProyectoGestionesProyectoGestionId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitosFuenteId_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    ALTER TABLE [App].[TRS_Hitos] WITH CHECK ADD CONSTRAINT [FK_HitosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitosLoteCargaId_LotesCargaLoteCargaId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    ALTER TABLE [App].[TRS_Hitos] WITH CHECK ADD CONSTRAINT [FK_HitosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[TRS_LotesCarga]([LoteCargaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitoReprogramacionesHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Hitos]'))
    ALTER TABLE [App].[HST_Hitos] WITH CHECK ADD CONSTRAINT [FK_HitoReprogramacionesHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[TRS_Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HitoReprogramacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Hitos]'))
    ALTER TABLE [App].[HST_Hitos] WITH CHECK ADD CONSTRAINT [FK_HitoReprogramacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanalesProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    ALTER TABLE [App].[TRS_SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanalesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanalesArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    ALTER TABLE [App].[TRS_SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanalesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[TRS_Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientosSemanalesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    ALTER TABLE [App].[TRS_SeguimientosSemanales] WITH CHECK ADD CONSTRAINT [FK_SeguimientosSemanalesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientoHitosSeguimientoSemanalId_SeguimientosSemanalesId' AND parent_object_id = OBJECT_ID(N'[App].[REL_SeguimientoHitos]'))
    ALTER TABLE [App].[REL_SeguimientoHitos] WITH CHECK ADD CONSTRAINT [FK_SeguimientoHitosSeguimientoSemanalId_SeguimientosSemanalesId] FOREIGN KEY ([SeguimientoSemanalId]) REFERENCES [App].[TRS_SeguimientosSemanales]([SeguimientoSemanalId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SeguimientoHitosHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[REL_SeguimientoHitos]'))
    ALTER TABLE [App].[REL_SeguimientoHitos] WITH CHECK ADD CONSTRAINT [FK_SeguimientoHitosHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[TRS_Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RevisionesRiesgoProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_RevisionesRiesgo]'))
    ALTER TABLE [App].[TRS_RevisionesRiesgo] WITH CHECK ADD CONSTRAINT [FK_RevisionesRiesgoProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RevisionesRiesgoUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_RevisionesRiesgo]'))
    ALTER TABLE [App].[TRS_RevisionesRiesgo] WITH CHECK ADD CONSTRAINT [FK_RevisionesRiesgoUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    ALTER TABLE [App].[TRS_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesMetaPriorizadaId_MetasPriorizadasId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    ALTER TABLE [App].[TRS_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesMetaPriorizadaId_MetasPriorizadasId] FOREIGN KEY ([MetaPriorizadaId]) REFERENCES [Cfg].[MAE_MetasPriorizadas]([MetaPriorizadaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    ALTER TABLE [App].[TRS_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[TRS_Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    ALTER TABLE [App].[TRS_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    ALTER TABLE [App].[HST_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesAccionPriorizacionId_AccionesId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    ALTER TABLE [App].[HST_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesAccionPriorizacionId_AccionesId] FOREIGN KEY ([AccionPriorizacionId]) REFERENCES [Cfg].[MAE_AccionesPriorizacion]([AccionPriorizacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    ALTER TABLE [App].[HST_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[TRS_Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PriorizacionHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    ALTER TABLE [App].[HST_Priorizaciones] WITH CHECK ADD CONSTRAINT [FK_PriorizacionHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    ALTER TABLE [App].[TRS_ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteFuenteIdPrimaria_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    ALTER TABLE [App].[TRS_ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteFuenteIdPrimaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdPrimaria]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteFuenteIdSecundaria_FuentesFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    ALTER TABLE [App].[TRS_ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteFuenteIdSecundaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdSecundaria]) REFERENCES [Ext].[MAE_Fuentes]([FuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteEstadoConciliacionId_EstadosConciliacionId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    ALTER TABLE [App].[TRS_ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteEstadoConciliacionId_EstadosConciliacionId] FOREIGN KEY ([EstadoConciliacionId]) REFERENCES [Cfg].[MAE_EstadosConciliacion]([EstadoConciliacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ContrastesFuenteUsuarioIdConciliador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    ALTER TABLE [App].[TRS_ContrastesFuente] WITH CHECK ADD CONSTRAINT [FK_ContrastesFuenteUsuarioIdConciliador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdConciliador]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosProyectoGestionId_ProyectoGestionesProyectoGestionId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosProyectoGestionId_ProyectoGestionesProyectoGestionId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[TRS_Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosComponenteObraId_ComponentesObraComponenteObraId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosComponenteObraId_ComponentesObraComponenteObraId] FOREIGN KEY ([ComponenteObraId]) REFERENCES [Cfg].[MAE_ComponentesObra]([ComponenteObraId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosOrigenRiesgoId_OrigenesRiesgoOrigenRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosOrigenRiesgoId_OrigenesRiesgoOrigenRiesgoId] FOREIGN KEY ([OrigenRiesgoId]) REFERENCES [Cfg].[MAE_OrigenesRiesgo]([OrigenRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEscalaProbabilidadId_EscalasProbabilidadId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[MAE_EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEscalaImpactoId_EscalasImpactoEscalaImpactoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEscalaImpactoId_EscalasImpactoEscalaImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[MAE_EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUmbralRiesgoId_UmbralesRiesgoUmbralRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUmbralRiesgoId_UmbralesRiesgoUmbralRiesgoId] FOREIGN KEY ([UmbralRiesgoId]) REFERENCES [Cfg].[GEN_UmbralesRiesgo]([UmbralRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosNivelRiesgoId_NivelesRiesgoNivelRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosNivelRiesgoId_NivelesRiesgoNivelRiesgoId] FOREIGN KEY ([NivelRiesgoId]) REFERENCES [Cfg].[MAE_NivelesRiesgo]([NivelRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEstadoRiesgoId_EstadosRiesgoEstadoRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEstadoRiesgoId_EstadosRiesgoEstadoRiesgoId] FOREIGN KEY ([EstadoRiesgoId]) REFERENCES [Cfg].[MAE_EstadosRiesgo]([EstadoRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosEstrategiaRiesgoId_EstrategiasRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosEstrategiaRiesgoId_EstrategiasRiesgoId] FOREIGN KEY ([EstrategiaRiesgoId]) REFERENCES [Cfg].[MAE_EstrategiasRiesgo]([EstrategiaRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdValidador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdValidador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdValidador]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdRechazo_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdRechazo_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdRechazo]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdRegistrador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdRegistrador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdRegistrador]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgosUsuarioIdActualizador_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    ALTER TABLE [App].[TRS_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgosUsuarioIdActualizador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdActualizador]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoCategoriasRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[REL_RiesgoCategorias]'))
    ALTER TABLE [App].[REL_RiesgoCategorias] WITH CHECK ADD CONSTRAINT [FK_RiesgoCategoriasRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[TRS_Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoCategoriasCategoriaRiesgoId_CategoriasRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[REL_RiesgoCategorias]'))
    ALTER TABLE [App].[REL_RiesgoCategorias] WITH CHECK ADD CONSTRAINT [FK_RiesgoCategoriasCategoriaRiesgoId_CategoriasRiesgoId] FOREIGN KEY ([CategoriaRiesgoId]) REFERENCES [Cfg].[MAE_CategoriasRiesgo]([CategoriaRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    ALTER TABLE [App].[HST_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[TRS_Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesEscalaProbabilidadId_EscalasProbabilidadId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    ALTER TABLE [App].[HST_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[MAE_EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesEscalaImpactoId_EscalasImpactoId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    ALTER TABLE [App].[HST_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesEscalaImpactoId_EscalasImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[MAE_EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesUmbralRiesgoId_UmbralesRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    ALTER TABLE [App].[HST_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesUmbralRiesgoId_UmbralesRiesgoId] FOREIGN KEY ([UmbralRiesgoId]) REFERENCES [Cfg].[GEN_UmbralesRiesgo]([UmbralRiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    ALTER TABLE [App].[HST_Riesgos] WITH CHECK ADD CONSTRAINT [FK_RiesgoHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionesRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_PlanAcciones]'))
    ALTER TABLE [App].[TRS_PlanAcciones] WITH CHECK ADD CONSTRAINT [FK_PlanAccionesRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[TRS_Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionEvidenciasPlanAccionId_PlanAccionesPlanAccionId' AND parent_object_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]'))
    ALTER TABLE [App].[REL_PlanAccionEvidencias] WITH CHECK ADD CONSTRAINT [FK_PlanAccionEvidenciasPlanAccionId_PlanAccionesPlanAccionId] FOREIGN KEY ([PlanAccionId]) REFERENCES [App].[TRS_PlanAcciones]([PlanAccionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionEvidenciasArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]'))
    ALTER TABLE [App].[REL_PlanAccionEvidencias] WITH CHECK ADD CONSTRAINT [FK_PlanAccionEvidenciasArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[TRS_Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PlanAccionEvidenciasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]'))
    ALTER TABLE [App].[REL_PlanAccionEvidencias] WITH CHECK ADD CONSTRAINT [FK_PlanAccionEvidenciasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoSugerenciasEscalaProbabilidadId_EscalasProbabilidadId' AND parent_object_id = OBJECT_ID(N'[App].[GEN_RiesgoSugerencias]'))
    ALTER TABLE [App].[GEN_RiesgoSugerencias] WITH CHECK ADD CONSTRAINT [FK_RiesgoSugerenciasEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[MAE_EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RiesgoSugerenciasEscalaImpactoId_EscalasImpactoId' AND parent_object_id = OBJECT_ID(N'[App].[GEN_RiesgoSugerencias]'))
    ALTER TABLE [App].[GEN_RiesgoSugerencias] WITH CHECK ADD CONSTRAINT [FK_RiesgoSugerenciasEscalaImpactoId_EscalasImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[MAE_EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisosProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Compromisos]'))
    ALTER TABLE [App].[TRS_Compromisos] WITH CHECK ADD CONSTRAINT [FK_CompromisosProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Compromisos]'))
    ALTER TABLE [App].[TRS_Compromisos] WITH CHECK ADD CONSTRAINT [FK_CompromisosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoHistorialesCompromisoId_CompromisosCompromisoId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Compromisos]'))
    ALTER TABLE [App].[HST_Compromisos] WITH CHECK ADD CONSTRAINT [FK_CompromisoHistorialesCompromisoId_CompromisosCompromisoId] FOREIGN KEY ([CompromisoId]) REFERENCES [App].[TRS_Compromisos]([CompromisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoHistorialesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[HST_Compromisos]'))
    ALTER TABLE [App].[HST_Compromisos] WITH CHECK ADD CONSTRAINT [FK_CompromisoHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoEvidenciasCompromisoId_CompromisosCompromisoId' AND parent_object_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]'))
    ALTER TABLE [App].[REL_CompromisoEvidencias] WITH CHECK ADD CONSTRAINT [FK_CompromisoEvidenciasCompromisoId_CompromisosCompromisoId] FOREIGN KEY ([CompromisoId]) REFERENCES [App].[TRS_Compromisos]([CompromisoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoEvidenciasArchivoId_ArchivosArchivoId' AND parent_object_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]'))
    ALTER TABLE [App].[REL_CompromisoEvidencias] WITH CHECK ADD CONSTRAINT [FK_CompromisoEvidenciasArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[TRS_Archivos]([ArchivoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CompromisoEvidenciasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]'))
    ALTER TABLE [App].[REL_CompromisoEvidencias] WITH CHECK ADD CONSTRAINT [FK_CompromisoEvidenciasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasTipoAlertaId_TiposAlertaTipoAlertaId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    ALTER TABLE [App].[TRS_Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasTipoAlertaId_TiposAlertaTipoAlertaId] FOREIGN KEY ([TipoAlertaId]) REFERENCES [Cfg].[MAE_TiposAlerta]([TipoAlertaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    ALTER TABLE [App].[TRS_Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasRiesgoId_RiesgosRiesgoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    ALTER TABLE [App].[TRS_Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[TRS_Riesgos]([RiesgoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasPlanAccionId_PlanAccionesPlanAccionId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    ALTER TABLE [App].[TRS_Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasPlanAccionId_PlanAccionesPlanAccionId] FOREIGN KEY ([PlanAccionId]) REFERENCES [App].[TRS_PlanAcciones]([PlanAccionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasHitoId_HitosHitoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    ALTER TABLE [App].[TRS_Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[TRS_Hitos]([HitoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AlertasContrasteFuenteId_ContrastesFuenteContrasteFuenteId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    ALTER TABLE [App].[TRS_Alertas] WITH CHECK ADD CONSTRAINT [FK_AlertasContrasteFuenteId_ContrastesFuenteContrasteFuenteId] FOREIGN KEY ([ContrasteFuenteId]) REFERENCES [App].[TRS_ContrastesFuente]([ContrasteFuenteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionesAlertaId_AlertasAlertaId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Notificaciones]'))
    ALTER TABLE [App].[TRS_Notificaciones] WITH CHECK ADD CONSTRAINT [FK_NotificacionesAlertaId_AlertasAlertaId] FOREIGN KEY ([AlertaId]) REFERENCES [App].[TRS_Alertas]([AlertaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Notificaciones]'))
    ALTER TABLE [App].[TRS_Notificaciones] WITH CHECK ADD CONSTRAINT [FK_NotificacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionLecturasNotificacionId_NotificacionesId' AND parent_object_id = OBJECT_ID(N'[App].[REL_NotificacionLecturas]'))
    ALTER TABLE [App].[REL_NotificacionLecturas] WITH CHECK ADD CONSTRAINT [FK_NotificacionLecturasNotificacionId_NotificacionesId] FOREIGN KEY ([NotificacionId]) REFERENCES [App].[TRS_Notificaciones]([NotificacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_NotificacionLecturasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[REL_NotificacionLecturas]'))
    ALTER TABLE [App].[REL_NotificacionLecturas] WITH CHECK ADD CONSTRAINT [FK_NotificacionLecturasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaProyectoGestionId_ProyectoGestionesId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[TRS_GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaPlantillaId_PlantillasDocumentoId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[TRS_GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaPlantillaId_PlantillasDocumentoId] FOREIGN KEY ([PlantillaDocumentoId]) REFERENCES [Cfg].[GEN_PlantillasDocumento]([PlantillaDocumentoId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaTipoExportacionId_TiposExportacionId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[TRS_GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaTipoExportacionId_TiposExportacionId] FOREIGN KEY ([TipoExportacionId]) REFERENCES [Cfg].[MAE_TiposExportacion]([TipoExportacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaFormatoReporteId_FormatosReporteId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[TRS_GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaFormatoReporteId_FormatosReporteId] FOREIGN KEY ([FormatoReporteId]) REFERENCES [Cfg].[MAE_FormatosReporte]([FormatoReporteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_GeneracionesAyudaMemoriaUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    ALTER TABLE [App].[TRS_GeneracionesAyudaMemoria] WITH CHECK ADD CONSTRAINT [FK_GeneracionesAyudaMemoriaUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesTipoExportacionId_TiposExportacionId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    ALTER TABLE [App].[TRS_Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesTipoExportacionId_TiposExportacionId] FOREIGN KEY ([TipoExportacionId]) REFERENCES [Cfg].[MAE_TiposExportacion]([TipoExportacionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesFormatoReporteId_FormatosReporteId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    ALTER TABLE [App].[TRS_Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesFormatoReporteId_FormatosReporteId] FOREIGN KEY ([FormatoReporteId]) REFERENCES [Cfg].[MAE_FormatosReporte]([FormatoReporteId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesUnidadOrganicaId_UnidadesOrganicasId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    ALTER TABLE [App].[TRS_Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[MAE_UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExportacionesUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    ALTER TABLE [App].[TRS_Exportaciones] WITH CHECK ADD CONSTRAINT [FK_ExportacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_EventosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Aud].[AUD_Eventos]'))
    ALTER TABLE [Aud].[AUD_Eventos] WITH CHECK ADD CONSTRAINT [FK_EventosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SesionAuditoriasUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Aud].[AUD_Sesiones]'))
    ALTER TABLE [Aud].[AUD_Sesiones] WITH CHECK ADD CONSTRAINT [FK_SesionAuditoriasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_AccesosDenegadosUsuarioId_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[Aud].[AUD_AccesosDenegados]'))
    ALTER TABLE [Aud].[AUD_AccesosDenegados] WITH CHECK ADD CONSTRAINT [FK_AccesosDenegadosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyeccionesMensuales_ProyectoGestiones' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyeccionesMensuales]'))
    ALTER TABLE [App].[TRS_ProyeccionesMensuales] WITH CHECK ADD CONSTRAINT [FK_ProyeccionesMensuales_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProyeccionMensualSemanas_Proyecciones' AND parent_object_id = OBJECT_ID(N'[App].[TRS_ProyeccionMensualSemanas]'))
    ALTER TABLE [App].[TRS_ProyeccionMensualSemanas] WITH CHECK ADD CONSTRAINT [FK_ProyeccionMensualSemanas_Proyecciones] FOREIGN KEY ([ProyeccionMensualId]) REFERENCES [App].[TRS_ProyeccionesMensuales]([ProyeccionMensualId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CartasFianza_ProyectoGestiones' AND parent_object_id = OBJECT_ID(N'[App].[TRS_CartasFianza]'))
    ALTER TABLE [App].[TRS_CartasFianza] WITH CHECK ADD CONSTRAINT [FK_CartasFianza_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Valorizaciones_ProyectoGestiones' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Valorizaciones]'))
    ALTER TABLE [App].[TRS_Valorizaciones] WITH CHECK ADD CONSTRAINT [FK_Valorizaciones_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[TRS_ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION;
GO

-- Nonclustered Indexes
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Ubigeos_DepartamentoProvincia_NC' AND object_id = OBJECT_ID(N'[Cfg].[MAE_Ubigeos]'))
    CREATE NONCLUSTERED INDEX [IDX_Ubigeos_DepartamentoProvincia_NC] ON [Cfg].[MAE_Ubigeos]([Departamento], [Provincia]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UnidadesOrganicas_TipoUnidadId_NC' AND object_id = OBJECT_ID(N'[Sec].[MAE_UnidadesOrganicas]'))
    CREATE NONCLUSTERED INDEX [IDX_UnidadesOrganicas_TipoUnidadId_NC] ON [Sec].[MAE_UnidadesOrganicas]([TipoUnidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UnidadesOrganicas_UnidadOrganicaIdPadre_NC' AND object_id = OBJECT_ID(N'[Sec].[MAE_UnidadesOrganicas]'))
    CREATE NONCLUSTERED INDEX [IDX_UnidadesOrganicas_UnidadOrganicaIdPadre_NC] ON [Sec].[MAE_UnidadesOrganicas]([UnidadOrganicaIdPadre]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Usuarios_CodigoExterno_U' AND object_id = OBJECT_ID(N'[Sec].[MAE_Usuarios]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_Usuarios_CodigoExterno_U] ON [Sec].[MAE_Usuarios]([CodigoExterno]) WHERE [CodigoExterno] IS NOT NULL WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Usuarios_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[Sec].[MAE_Usuarios]'))
    CREATE NONCLUSTERED INDEX [IDX_Usuarios_UnidadOrganicaId_NC] ON [Sec].[MAE_Usuarios]([UnidadOrganicaId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Roles_PoliticaContrasenaId_NC' AND object_id = OBJECT_ID(N'[Sec].[MAE_Roles]'))
    CREATE NONCLUSTERED INDEX [IDX_Roles_PoliticaContrasenaId_NC] ON [Sec].[MAE_Roles]([PoliticaContrasenaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RolPermisos_PermisoId_NC' AND object_id = OBJECT_ID(N'[Sec].[REL_RolPermisos]'))
    CREATE NONCLUSTERED INDEX [IDX_RolPermisos_PermisoId_NC] ON [Sec].[REL_RolPermisos]([PermisoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UsuarioRoles_RolId_NC' AND object_id = OBJECT_ID(N'[Sec].[REL_UsuarioRoles]'))
    CREATE NONCLUSTERED INDEX [IDX_UsuarioRoles_RolId_NC] ON [Sec].[REL_UsuarioRoles]([RolId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UsuarioUnidades_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[Sec].[REL_UsuarioUnidades]'))
    CREATE NONCLUSTERED INDEX [IDX_UsuarioUnidades_UnidadOrganicaId_NC] ON [Sec].[REL_UsuarioUnidades]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Menus_MenuIdPadre_NC' AND object_id = OBJECT_ID(N'[Sec].[MAE_Menus]'))
    CREATE NONCLUSTERED INDEX [IDX_Menus_MenuIdPadre_NC] ON [Sec].[MAE_Menus]([MenuIdPadre]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Menus_PermisoId_NC' AND object_id = OBJECT_ID(N'[Sec].[MAE_Menus]'))
    CREATE NONCLUSTERED INDEX [IDX_Menus_PermisoId_NC] ON [Sec].[MAE_Menus]([PermisoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Sesiones_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Sec].[TRS_Sesiones]'))
    CREATE NONCLUSTERED INDEX [IDX_Sesiones_UsuarioId_NC] ON [Sec].[TRS_Sesiones]([UsuarioId], [FechaExpiracion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ParametroHistoriales_ParametroId_NC' AND object_id = OBJECT_ID(N'[Cfg].[HST_Parametros]'))
    CREATE NONCLUSTERED INDEX [IDX_ParametroHistoriales_ParametroId_NC] ON [Cfg].[HST_Parametros]([ParametroId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ParametroHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Cfg].[HST_Parametros]'))
    CREATE NONCLUSTERED INDEX [IDX_ParametroHistoriales_UsuarioId_NC] ON [Cfg].[HST_Parametros]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Fuentes_MecanismoFuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[MAE_Fuentes]'))
    CREATE NONCLUSTERED INDEX [IDX_Fuentes_MecanismoFuenteId_NC] ON [Ext].[MAE_Fuentes]([MecanismoFuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SecretoReferencias_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[GEN_SecretoReferencias]'))
    CREATE NONCLUSTERED INDEX [IDX_SecretoReferencias_FuenteId_NC] ON [Ext].[GEN_SecretoReferencias]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TrabajosSincronizacion_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[GEN_TrabajosSincronizacion]'))
    CREATE NONCLUSTERED INDEX [IDX_TrabajosSincronizacion_FuenteId_NC] ON [Ext].[GEN_TrabajosSincronizacion]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_FuenteIdFechaCorte_NC' AND object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_FuenteIdFechaCorte_NC] ON [Ext].[TRS_LotesCarga]([FuenteId], [FechaCorte] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_TrabajoSincronizacionId_NC' AND object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_TrabajoSincronizacionId_NC] ON [Ext].[TRS_LotesCarga]([TrabajoSincronizacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_EstadoLoteId_NC' AND object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_EstadoLoteId_NC] ON [Ext].[TRS_LotesCarga]([EstadoLoteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_LotesCarga_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_LotesCarga_UsuarioId_NC] ON [Ext].[TRS_LotesCarga]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ErroresCarga_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[LOG_ErroresCarga]'))
    CREATE NONCLUSTERED INDEX [IDX_ErroresCarga_LoteCargaId_NC] ON [Ext].[LOG_ErroresCarga]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_EtapaProyectoId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_EtapaProyectoId_NC] ON [Ext].[TMP_SspProyectos]([EtapaProyectoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_ModalidadEjecucionId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_ModalidadEjecucionId_NC] ON [Ext].[TMP_SspProyectos]([ModalidadEjecucionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_EstadoProyectoId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_EstadoProyectoId_NC] ON [Ext].[TMP_SspProyectos]([EstadoProyectoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_UbigeoId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_UbigeoId_NC] ON [Ext].[TMP_SspProyectos]([UbigeoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_FuenteId_NC] ON [Ext].[TMP_SspProyectos]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheSspProyectos_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_LoteCargaId_NC] ON [Ext].[TMP_SspProyectos]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheMefPresupuestos_CuiAnioMes_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_CuiAnioMes_NC] ON [Ext].[TMP_MefPresupuestos]([Cui], [Anio], [Mes]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheMefPresupuestos_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_FuenteId_NC] ON [Ext].[TMP_MefPresupuestos]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheMefPresupuestos_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_LoteCargaId_NC] ON [Ext].[TMP_MefPresupuestos]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheCurvaSOficiales_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_CurvaSOficiales]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheCurvaSOficiales_FuenteId_NC] ON [Ext].[TMP_CurvaSOficiales]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CacheCurvaSOficiales_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_CurvaSOficiales]'))
    CREATE NONCLUSTERED INDEX [IDX_CacheCurvaSOficiales_LoteCargaId_NC] ON [Ext].[TMP_CurvaSOficiales]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_StagingCargas_LoteCargaIdCui_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_Cargas]'))
    CREATE NONCLUSTERED INDEX [IDX_StagingCargas_LoteCargaIdCui_NC] ON [Ext].[TMP_Cargas]([LoteCargaId], [Cui]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_StagingCargas_FuenteId_NC' AND object_id = OBJECT_ID(N'[Ext].[TMP_Cargas]'))
    CREATE NONCLUSTERED INDEX [IDX_StagingCargas_FuenteId_NC] ON [Ext].[TMP_Cargas]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Archivos_EntidadHash_U' AND object_id = OBJECT_ID(N'[App].[TRS_Archivos]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_Archivos_EntidadHash_U] ON [App].[TRS_Archivos]([EntidadTipo], [EntidadId], [HashSha256]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Archivos_TipoEvidenciaId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Archivos]'))
    CREATE NONCLUSTERED INDEX [IDX_Archivos_TipoEvidenciaId_NC] ON [App].[TRS_Archivos]([TipoEvidenciaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Archivos_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Archivos]'))
    CREATE NONCLUSTERED INDEX [IDX_Archivos_UsuarioId_NC] ON [App].[TRS_Archivos]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UnidadOrganicaId_NC] ON [App].[TRS_ProyectoGestiones]([UnidadOrganicaId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UsuarioIdResponsable_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UsuarioIdResponsable_NC] ON [App].[TRS_ProyectoGestiones]([UsuarioIdResponsable]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_FuenteIdPrimaria_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_FuenteIdPrimaria_NC] ON [App].[TRS_ProyectoGestiones]([FuenteIdPrimaria]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_UnidadOrganicaId_U' AND object_id = OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_UnidadOrganicaId_U] ON [Cfg].[GEN_AnticipacionesAlerta]([UnidadOrganicaId]) WHERE [UnidadOrganicaId] IS NOT NULL AND [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_ProyectoGestionId_U' AND object_id = OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_ProyectoGestionId_U] ON [Cfg].[GEN_AnticipacionesAlerta]([ProyectoGestionId]) WHERE [ProyectoGestionId] IS NOT NULL AND [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_ProyectoEstadoFecha_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_ProyectoEstadoFecha_NC] ON [App].[TRS_Hitos]([ProyectoGestionId], [EstadoHito], [FechaProgramada]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_FuenteId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_FuenteId_NC] ON [App].[TRS_Hitos]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_LoteCargaId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_LoteCargaId_NC] ON [App].[TRS_Hitos]([LoteCargaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_HitoReprogramaciones_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_HitoReprogramaciones_HitoId_NC] ON [App].[HST_Hitos]([HitoId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_HitoReprogramaciones_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_HitoReprogramaciones_UsuarioId_NC] ON [App].[HST_Hitos]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientosSemanales_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_ArchivoId_NC] ON [App].[TRS_SeguimientosSemanales]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientosSemanales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_UsuarioId_NC] ON [App].[TRS_SeguimientosSemanales]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientoHitos_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[REL_SeguimientoHitos]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientoHitos_HitoId_NC] ON [App].[REL_SeguimientoHitos]([HitoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RevisionesRiesgo_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_RevisionesRiesgo]'))
    CREATE NONCLUSTERED INDEX [IDX_RevisionesRiesgo_UsuarioId_NC] ON [App].[TRS_RevisionesRiesgo]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_MetaPriorizadaId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_MetaPriorizadaId_NC] ON [App].[TRS_Priorizaciones]([MetaPriorizadaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_ArchivoId_NC] ON [App].[TRS_Priorizaciones]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_UsuarioId_NC] ON [App].[TRS_Priorizaciones]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_ProyectoGestionId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_ProyectoGestionId_NC] ON [App].[HST_Priorizaciones]([ProyectoGestionId], [FechaEvento] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_AccionPriorizacionId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_AccionPriorizacionId_NC] ON [App].[HST_Priorizaciones]([AccionPriorizacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_ArchivoId_NC] ON [App].[HST_Priorizaciones]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PriorizacionHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_UsuarioId_NC] ON [App].[HST_Priorizaciones]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_ProyectoEstado_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_ProyectoEstado_NC] ON [App].[TRS_ContrastesFuente]([ProyectoGestionId], [EstadoConciliacionId], [SuperaUmbral]) INCLUDE ([DiferenciaAbs]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_FuenteIdPrimaria_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_FuenteIdPrimaria_NC] ON [App].[TRS_ContrastesFuente]([FuenteIdPrimaria]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_FuenteIdSecundaria_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_FuenteIdSecundaria_NC] ON [App].[TRS_ContrastesFuente]([FuenteIdSecundaria]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_UsuarioIdConciliador_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_UsuarioIdConciliador_NC] ON [App].[TRS_ContrastesFuente]([UsuarioIdConciliador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_ProyectoEstado_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_ProyectoEstado_NC] ON [App].[TRS_Riesgos]([ProyectoGestionId], [EstadoRiesgoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_NivelValidacion_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_NivelValidacion_NC] ON [App].[TRS_Riesgos]([NivelRiesgoId], [EstadoValidacion]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_HitoId_NC] ON [App].[TRS_Riesgos]([HitoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_ComponenteObraId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_ComponenteObraId_NC] ON [App].[TRS_Riesgos]([ComponenteObraId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_OrigenRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_OrigenRiesgoId_NC] ON [App].[TRS_Riesgos]([OrigenRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EscalaProbabilidadId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EscalaProbabilidadId_NC] ON [App].[TRS_Riesgos]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EscalaImpactoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EscalaImpactoId_NC] ON [App].[TRS_Riesgos]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UmbralRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UmbralRiesgoId_NC] ON [App].[TRS_Riesgos]([UmbralRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EstrategiaRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EstrategiaRiesgoId_NC] ON [App].[TRS_Riesgos]([EstrategiaRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdValidador_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdValidador_NC] ON [App].[TRS_Riesgos]([UsuarioIdValidador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdRechazo_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdRechazo_NC] ON [App].[TRS_Riesgos]([UsuarioIdRechazo]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdRegistrador_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdRegistrador_NC] ON [App].[TRS_Riesgos]([UsuarioIdRegistrador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_UsuarioIdActualizador_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdActualizador_NC] ON [App].[TRS_Riesgos]([UsuarioIdActualizador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoCategorias_CategoriaRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[REL_RiesgoCategorias]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoCategorias_CategoriaRiesgoId_NC] ON [App].[REL_RiesgoCategorias]([CategoriaRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_RiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_RiesgoId_NC] ON [App].[HST_Riesgos]([RiesgoId], [FechaEvento] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_EscalaProbabilidadId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_EscalaProbabilidadId_NC] ON [App].[HST_Riesgos]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_EscalaImpactoId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_EscalaImpactoId_NC] ON [App].[HST_Riesgos]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_UmbralRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_UmbralRiesgoId_NC] ON [App].[HST_Riesgos]([UmbralRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_UsuarioId_NC] ON [App].[HST_Riesgos]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAcciones_RiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_PlanAcciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAcciones_RiesgoId_NC] ON [App].[TRS_PlanAcciones]([RiesgoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAccionEvidencias_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_ArchivoId_NC] ON [App].[REL_PlanAccionEvidencias]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAccionEvidencias_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_UsuarioId_NC] ON [App].[REL_PlanAccionEvidencias]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoSugerencias_Codigo_U' AND object_id = OBJECT_ID(N'[App].[GEN_RiesgoSugerencias]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_Codigo_U] ON [App].[GEN_RiesgoSugerencias]([Codigo]) WHERE [Codigo] IS NOT NULL WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoSugerencias_EscalaProbabilidadId_NC' AND object_id = OBJECT_ID(N'[App].[GEN_RiesgoSugerencias]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_EscalaProbabilidadId_NC] ON [App].[GEN_RiesgoSugerencias]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_RiesgoSugerencias_EscalaImpactoId_NC' AND object_id = OBJECT_ID(N'[App].[GEN_RiesgoSugerencias]'))
    CREATE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_EscalaImpactoId_NC] ON [App].[GEN_RiesgoSugerencias]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_ProyectoEstadoFecha_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_ProyectoEstadoFecha_NC] ON [App].[TRS_Compromisos]([ProyectoGestionId], [EstadoCompromiso], [FechaCompromiso]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_TipoEstadoFecha_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_TipoEstadoFecha_NC] ON [App].[TRS_Compromisos]([TipoCompromiso], [EstadoCompromiso], [FechaCompromiso]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_UsuarioId_NC] ON [App].[TRS_Compromisos]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoHistoriales_CompromisoId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoHistoriales_CompromisoId_NC] ON [App].[HST_Compromisos]([CompromisoId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoHistoriales_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[HST_Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoHistoriales_UsuarioId_NC] ON [App].[HST_Compromisos]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoEvidencias_ArchivoId_NC' AND object_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_ArchivoId_NC] ON [App].[REL_CompromisoEvidencias]([ArchivoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoEvidencias_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_UsuarioId_NC] ON [App].[REL_CompromisoEvidencias]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_SeveridadProyecto_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_SeveridadProyecto_NC] ON [App].[TRS_Alertas]([Severidad], [ProyectoGestionId]) WHERE [Vigente] = 'S' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_TipoAlertaId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_TipoAlertaId_NC] ON [App].[TRS_Alertas]([TipoAlertaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_RiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_RiesgoId_NC] ON [App].[TRS_Alertas]([RiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_PlanAccionId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_PlanAccionId_NC] ON [App].[TRS_Alertas]([PlanAccionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_HitoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_HitoId_NC] ON [App].[TRS_Alertas]([HitoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_ContrasteFuenteId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_ContrasteFuenteId_NC] ON [App].[TRS_Alertas]([ContrasteFuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Notificaciones_UsuarioIdFecha_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Notificaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Notificaciones_UsuarioIdFecha_NC] ON [App].[TRS_Notificaciones]([UsuarioId], [FechaEnvio] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Notificaciones_AlertaId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Notificaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Notificaciones_AlertaId_NC] ON [App].[TRS_Notificaciones]([AlertaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_NotificacionLecturas_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[REL_NotificacionLecturas]'))
    CREATE NONCLUSTERED INDEX [IDX_NotificacionLecturas_UsuarioId_NC] ON [App].[REL_NotificacionLecturas]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_ProyectoGestionId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_ProyectoGestionId_NC] ON [App].[TRS_GeneracionesAyudaMemoria]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_PlantillaDocumentoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_PlantillaDocumentoId_NC] ON [App].[TRS_GeneracionesAyudaMemoria]([PlantillaDocumentoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_TipoExportacionId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_TipoExportacionId_NC] ON [App].[TRS_GeneracionesAyudaMemoria]([TipoExportacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_FormatoReporteId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_FormatoReporteId_NC] ON [App].[TRS_GeneracionesAyudaMemoria]([FormatoReporteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GeneracionesAyudaMemoria_UsuarioId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]'))
    CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_UsuarioId_NC] ON [App].[TRS_GeneracionesAyudaMemoria]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_UsuarioIdFecha_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_UsuarioIdFecha_NC] ON [App].[TRS_Exportaciones]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_TipoExportacionId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_TipoExportacionId_NC] ON [App].[TRS_Exportaciones]([TipoExportacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_FormatoReporteId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_FormatoReporteId_NC] ON [App].[TRS_Exportaciones]([FormatoReporteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Exportaciones_UnidadOrganicaId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Exportaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Exportaciones_UnidadOrganicaId_NC] ON [App].[TRS_Exportaciones]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Eventos_EntidadFecha_NC' AND object_id = OBJECT_ID(N'[Aud].[AUD_Eventos]'))
    CREATE NONCLUSTERED INDEX [IDX_Eventos_EntidadFecha_NC] ON [Aud].[AUD_Eventos]([NombreEntidad], [EntidadId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Eventos_UsuarioIdFecha_NC' AND object_id = OBJECT_ID(N'[Aud].[AUD_Eventos]'))
    CREATE NONCLUSTERED INDEX [IDX_Eventos_UsuarioIdFecha_NC] ON [Aud].[AUD_Eventos]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Eventos_CorrelacionId_NC' AND object_id = OBJECT_ID(N'[Aud].[AUD_Eventos]'))
    CREATE NONCLUSTERED INDEX [IDX_Eventos_CorrelacionId_NC] ON [Aud].[AUD_Eventos]([CorrelacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SesionAuditorias_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Aud].[AUD_Sesiones]'))
    CREATE NONCLUSTERED INDEX [IDX_SesionAuditorias_UsuarioId_NC] ON [Aud].[AUD_Sesiones]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AccesosDenegados_UsuarioId_NC' AND object_id = OBJECT_ID(N'[Aud].[AUD_AccesosDenegados]'))
    CREATE NONCLUSTERED INDEX [IDX_AccesosDenegados_UsuarioId_NC] ON [Aud].[AUD_AccesosDenegados]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CartasFianza_ProyectoVencimiento_NC' AND object_id = OBJECT_ID(N'[App].[TRS_CartasFianza]'))
    CREATE NONCLUSTERED INDEX [IDX_CartasFianza_ProyectoVencimiento_NC] ON [App].[TRS_CartasFianza]([ProyectoGestionId], [FechaVencimiento]) WITH (FILLFACTOR = 80);

-- Indices unicos filtrados (soft-delete)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_ProyectoGestionId_U' AND object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_Priorizaciones_ProyectoGestionId_U] ON [App].[TRS_Priorizaciones]([ProyectoGestionId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionesMensuales_ProyectoMes_U' AND object_id = OBJECT_ID(N'[App].[TRS_ProyeccionesMensuales]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_ProyeccionesMensuales_ProyectoMes_U] ON [App].[TRS_ProyeccionesMensuales]([ProyectoGestionId], [AnioMes]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Valorizaciones_ProyectoNum_U' AND object_id = OBJECT_ID(N'[App].[TRS_Valorizaciones]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_Valorizaciones_ProyectoNum_U] ON [App].[TRS_Valorizaciones]([ProyectoGestionId], [NumeroValorizacion]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionesFinancieras_Periodo_U' AND object_id = OBJECT_ID(N'[App].[TRS_ProyeccionesFinancieras]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_ProyeccionesFinancieras_Periodo_U] ON [App].[TRS_ProyeccionesFinancieras]([ProyectoGestionId], [Anio], [Mes]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientosSemanales_ProyectoFechaCorte_U' AND object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_ProyectoFechaCorte_U] ON [App].[TRS_SeguimientosSemanales]([ProyectoGestionId], [FechaCorte]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_ProyectoCodigo_U' AND object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_Hitos_ProyectoCodigo_U] ON [App].[TRS_Hitos]([ProyectoGestionId], [CodigoHito]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientoHitos_SeguimientoHito_U' AND object_id = OBJECT_ID(N'[App].[REL_SeguimientoHitos]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_SeguimientoHitos_SeguimientoHito_U] ON [App].[REL_SeguimientoHitos]([SeguimientoSemanalId], [HitoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAccionEvidencias_PlanArchivo_U' AND object_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_PlanArchivo_U] ON [App].[REL_PlanAccionEvidencias]([PlanAccionId], [ArchivoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoEvidencias_CompromisoArchivo_U' AND object_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_CompromisoArchivo_U] ON [App].[REL_CompromisoEvidencias]([CompromisoId], [ArchivoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);

-- Indices no filtrados para cobertura de FKs
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionMensualSemanas_ProyeccionMensualId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ProyeccionMensualSemanas]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyeccionMensualSemanas_ProyeccionMensualId_NC] ON [App].[TRS_ProyeccionMensualSemanas]([ProyeccionMensualId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Alertas_ProyectoGestionId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Alertas]'))
    CREATE NONCLUSTERED INDEX [IDX_Alertas_ProyectoGestionId_NC] ON [App].[TRS_Alertas]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ContrastesFuente_EstadoConciliacionId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]'))
    CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_EstadoConciliacionId_NC] ON [App].[TRS_ContrastesFuente]([EstadoConciliacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_EstadoRiesgoId_NC' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_EstadoRiesgoId_NC] ON [App].[TRS_Riesgos]([EstadoRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Usuarios_UnidadOrganicaId_FK' AND object_id = OBJECT_ID(N'[Sec].[MAE_Usuarios]'))
    CREATE NONCLUSTERED INDEX [IDX_Usuarios_UnidadOrganicaId_FK] ON [Sec].[MAE_Usuarios]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_UsuarioRoles_RolId_FK' AND object_id = OBJECT_ID(N'[Sec].[REL_UsuarioRoles]'))
    CREATE NONCLUSTERED INDEX [IDX_UsuarioRoles_RolId_FK] ON [Sec].[REL_UsuarioRoles]([RolId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UnidadOrganicaId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UnidadOrganicaId_FK] ON [App].[TRS_ProyectoGestiones]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyectoGestiones_UsuarioIdResponsable_FK' AND object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UsuarioIdResponsable_FK] ON [App].[TRS_ProyectoGestiones]([UsuarioIdResponsable]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_UnidadOrganicaId_FK' AND object_id = OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]'))
    CREATE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_UnidadOrganicaId_FK] ON [Cfg].[GEN_AnticipacionesAlerta]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_AnticipacionesAlerta_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]'))
    CREATE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_ProyectoGestionId_FK] ON [Cfg].[GEN_AnticipacionesAlerta]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_ProyectoGestionId_FK] ON [App].[TRS_Riesgos]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Riesgos_NivelRiesgoId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Riesgos]'))
    CREATE NONCLUSTERED INDEX [IDX_Riesgos_NivelRiesgoId_FK] ON [App].[TRS_Riesgos]([NivelRiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAcciones_RiesgoId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_PlanAcciones]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAcciones_RiesgoId_FK] ON [App].[TRS_PlanAcciones]([RiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Compromisos_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Compromisos]'))
    CREATE NONCLUSTERED INDEX [IDX_Compromisos_ProyectoGestionId_FK] ON [App].[TRS_Compromisos]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Priorizaciones_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_ProyectoGestionId_FK] ON [App].[TRS_Priorizaciones]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionesMensuales_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_ProyeccionesMensuales]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyeccionesMensuales_ProyectoGestionId_FK] ON [App].[TRS_ProyeccionesMensuales]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Valorizaciones_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Valorizaciones]'))
    CREATE NONCLUSTERED INDEX [IDX_Valorizaciones_ProyectoGestionId_FK] ON [App].[TRS_Valorizaciones]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_ProyeccionesFinancieras_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_ProyeccionesFinancieras]'))
    CREATE NONCLUSTERED INDEX [IDX_ProyeccionesFinancieras_ProyectoGestionId_FK] ON [App].[TRS_ProyeccionesFinancieras]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientosSemanales_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_ProyectoGestionId_FK] ON [App].[TRS_SeguimientosSemanales]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_Hitos_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_Hitos_ProyectoGestionId_FK] ON [App].[TRS_Hitos]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_SeguimientoHitos_SeguimientoSemanalId_FK' AND object_id = OBJECT_ID(N'[App].[REL_SeguimientoHitos]'))
    CREATE NONCLUSTERED INDEX [IDX_SeguimientoHitos_SeguimientoSemanalId_FK] ON [App].[REL_SeguimientoHitos]([SeguimientoSemanalId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_PlanAccionEvidencias_PlanAccionId_FK' AND object_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_PlanAccionId_FK] ON [App].[REL_PlanAccionEvidencias]([PlanAccionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_CompromisoEvidencias_CompromisoId_FK' AND object_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]'))
    CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_CompromisoId_FK] ON [App].[REL_CompromisoEvidencias]([CompromisoId]) WITH (FILLFACTOR = 80);

-- Índices FK adicionales exigidos por LI-OTI.001 §5.19 (100% de FKs indexadas)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TRS_ProyectoGestiones_UsuarioIdValidador_FK' AND object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_TRS_ProyectoGestiones_UsuarioIdValidador_FK] ON [App].[TRS_ProyectoGestiones]([UsuarioIdValidador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TRS_SeguimientosSemanales_UsuarioIdValidador_FK' AND object_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]'))
    CREATE NONCLUSTERED INDEX [IDX_TRS_SeguimientosSemanales_UsuarioIdValidador_FK] ON [App].[TRS_SeguimientosSemanales]([UsuarioIdValidador]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GEN_ReglasAlerta_TipoAlertaId_FK' AND object_id = OBJECT_ID(N'[Cfg].[GEN_ReglasAlerta]'))
    CREATE NONCLUSTERED INDEX [IDX_GEN_ReglasAlerta_TipoAlertaId_FK] ON [Cfg].[GEN_ReglasAlerta]([TipoAlertaId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_REL_RolPermisos_RolId_FK' AND object_id = OBJECT_ID(N'[Sec].[REL_RolPermisos]'))
    CREATE NONCLUSTERED INDEX [IDX_REL_RolPermisos_RolId_FK] ON [Sec].[REL_RolPermisos]([RolId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_REL_UsuarioRoles_UsuarioId_FK' AND object_id = OBJECT_ID(N'[Sec].[REL_UsuarioRoles]'))
    CREATE NONCLUSTERED INDEX [IDX_REL_UsuarioRoles_UsuarioId_FK] ON [Sec].[REL_UsuarioRoles]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_REL_UsuarioUnidades_UsuarioId_FK' AND object_id = OBJECT_ID(N'[Sec].[REL_UsuarioUnidades]'))
    CREATE NONCLUSTERED INDEX [IDX_REL_UsuarioUnidades_UsuarioId_FK] ON [Sec].[REL_UsuarioUnidades]([UsuarioId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_GEN_MapeoCampos_FuenteId_FK' AND object_id = OBJECT_ID(N'[Ext].[GEN_MapeoCampos]'))
    CREATE NONCLUSTERED INDEX [IDX_GEN_MapeoCampos_FuenteId_FK] ON [Ext].[GEN_MapeoCampos]([FuenteId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TRS_ProyectoGestiones_Cui_FK' AND object_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]'))
    CREATE NONCLUSTERED INDEX [IDX_TRS_ProyectoGestiones_Cui_FK] ON [App].[TRS_ProyectoGestiones]([Cui]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TRS_RevisionesRiesgo_ProyectoGestionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_RevisionesRiesgo]'))
    CREATE NONCLUSTERED INDEX [IDX_TRS_RevisionesRiesgo_ProyectoGestionId_FK] ON [App].[TRS_RevisionesRiesgo]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_REL_RiesgoCategorias_RiesgoId_FK' AND object_id = OBJECT_ID(N'[App].[REL_RiesgoCategorias]'))
    CREATE NONCLUSTERED INDEX [IDX_REL_RiesgoCategorias_RiesgoId_FK] ON [App].[REL_RiesgoCategorias]([RiesgoId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_REL_NotificacionLecturas_NotificacionId_FK' AND object_id = OBJECT_ID(N'[App].[REL_NotificacionLecturas]'))
    CREATE NONCLUSTERED INDEX [IDX_REL_NotificacionLecturas_NotificacionId_FK] ON [App].[REL_NotificacionLecturas]([NotificacionId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TRS_HitosUsuarioRegistroId_MAE_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    ALTER TABLE [App].[TRS_Hitos] WITH CHECK ADD CONSTRAINT [FK_TRS_HitosUsuarioRegistroId_MAE_UsuariosUsuarioId] FOREIGN KEY ([UsuarioRegistroId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TRS_HitosUsuarioValidacionId_MAE_UsuariosUsuarioId' AND parent_object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    ALTER TABLE [App].[TRS_Hitos] WITH CHECK ADD CONSTRAINT [FK_TRS_HitosUsuarioValidacionId_MAE_UsuariosUsuarioId] FOREIGN KEY ([UsuarioValidacionId]) REFERENCES [Sec].[MAE_Usuarios]([UsuarioId]) ON DELETE NO ACTION;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TRS_Hitos_UsuarioRegistroId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_TRS_Hitos_UsuarioRegistroId_FK] ON [App].[TRS_Hitos]([UsuarioRegistroId]) WITH (FILLFACTOR = 80);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IDX_TRS_Hitos_UsuarioValidacionId_FK' AND object_id = OBJECT_ID(N'[App].[TRS_Hitos]'))
    CREATE NONCLUSTERED INDEX [IDX_TRS_Hitos_UsuarioValidacionId_FK] ON [App].[TRS_Hitos]([UsuarioValidacionId]) WITH (FILLFACTOR = 80);
GO

/* ============================================================================
   Objeto:       [App].[vw_ProyectoConsolidado]
   Descripción:  Vista canónica que integra la gestión propia del PNSR con los
                 temporales sincronizados de SSP y MEF sin duplicar columnas.
   Parámetros:   Ninguno (vista de consulta).
   Retorno:      Conjunto consolidado de proyectos activos por CUI.
   Autor creación:      Equipo SIGEPIR — PNSR / MVCS
   Fecha creación:      2026-11-15
   Autor modificación:  Equipo SIGEPIR — PNSR / MVCS
   Fecha modificación:  2026-12-22
   Versión:             2.0 (Estandarización RD N.° 001-2023-VIVIENDA/OGEI)
   Cambios importantes: Actualización de referencias a tablas con prefijos
                        MAE_, TRS_, TMP_ conforme a LI-OTI.001 y LI-OTI.002.
   ============================================================================ */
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
FROM [App].[TRS_ProyectoGestiones] AS pg
INNER JOIN [Ext].[TMP_SspProyectos] AS csp
    ON csp.[Cui] = pg.[Cui]
INNER JOIN [Sec].[MAE_UnidadesOrganicas] AS uo
    ON uo.[UnidadOrganicaId] = pg.[UnidadOrganicaId]
INNER JOIN [Cfg].[MAE_EtapasProyecto] AS ep
    ON ep.[EtapaProyectoId] = csp.[EtapaProyectoId]
INNER JOIN [Cfg].[MAE_ModalidadesEjecucion] AS me
    ON me.[ModalidadEjecucionId] = csp.[ModalidadEjecucionId]
INNER JOIN [Cfg].[MAE_EstadosProyecto] AS es
    ON es.[EstadoProyectoId] = csp.[EstadoProyectoId]
LEFT JOIN [Cfg].[MAE_Ubigeos] AS ub
    ON ub.[UbigeoId] = csp.[UbigeoId] AND ub.[Eliminado] = 'N'
LEFT JOIN [App].[TRS_Priorizaciones] AS pr
    ON pr.[ProyectoGestionId] = pg.[ProyectoGestionId] AND pr.[Eliminado] = 'N' AND pr.[Activo] = 'S'
LEFT JOIN [Cfg].[MAE_MetasPriorizadas] AS mp
    ON mp.[MetaPriorizadaId] = pr.[MetaPriorizadaId]
OUTER APPLY (
    SELECT TOP (1)
        m.[Anio], m.[Pia], m.[Pim], m.[Certificado], m.[Comprometido], m.[Devengado], m.[Girado], m.[EstadoSsi]
    FROM [Ext].[TMP_MefPresupuestos] AS m
    WHERE m.[Cui] = pg.[Cui] AND m.[Mes] = 0
    ORDER BY m.[Anio] DESC, m.[FechaCorte] DESC
) AS cmp
WHERE pg.[Eliminado] = 'N' AND pg.[Activo] = 'S';
GO

-- Extended Properties
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[vw_ProyectoConsolidado]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Vista canonica que une gestion propia PNSR con caches SSP y MEF sin duplicar columnas.', N'SCHEMA', N'App', N'VIEW', N'vw_ProyectoConsolidado';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Gestion propia PNSR enlazada por CUI unico; no duplica datos maestros de SSP/MEF/SEACE.', N'SCHEMA', N'App', N'TABLE', N'TRS_ProyectoGestiones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Cache de solo lectura sincronizado desde SSP por CUI; nunca editable desde UI.', N'SCHEMA', N'Ext', N'TABLE', N'TMP_SspProyectos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Cache de ejecucion presupuestal publica MEF (D2) o carga CSV controlada.', N'SCHEMA', N'Ext', N'TABLE', N'TMP_MefPresupuestos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Contraste auditable de avance fisico SSP vs segunda fuente (D3).', N'SCHEMA', N'App', N'TABLE', N'TRS_ContrastesFuente';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Archivos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Metadatos e integridad SHA-256 de archivos en Drive detras de IFileStorage (D7).', N'SCHEMA', N'App', N'TABLE', N'TRS_Archivos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Aud].[AUD_Eventos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Auditoria inmutable append-only de cambios en negocio, configuracion y seguridad (D6).', N'SCHEMA', N'Aud', N'TABLE', N'AUD_Eventos';
GO

/* 5. Comentarios descriptivos (MS_Description) en el 100% de las 85 tablas */
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[MAE_UnidadesOrganicas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Unidades organicas y subunidades del PNSR.', N'SCHEMA', N'Sec', N'TABLE', N'MAE_UnidadesOrganicas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[MAE_Usuarios]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Cuentas de usuarios institucionales y perfil operativo.', N'SCHEMA', N'Sec', N'TABLE', N'MAE_Usuarios';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[GEN_PoliticasContrasena]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Politicas de complejidad, vigencia y bloqueo de contrasenas.', N'SCHEMA', N'Sec', N'TABLE', N'GEN_PoliticasContrasena';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[MAE_Roles]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Catalogo maestro de roles funcionales del sistema.', N'SCHEMA', N'Sec', N'TABLE', N'MAE_Roles';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[MAE_Permisos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Catalogo maestro de permisos atomicos por modulo.', N'SCHEMA', N'Sec', N'TABLE', N'MAE_Permisos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[REL_RolPermisos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Matriz de asignacion entre roles y permisos.', N'SCHEMA', N'Sec', N'TABLE', N'REL_RolPermisos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[REL_UsuarioRoles]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Asignacion de roles activos por usuario.', N'SCHEMA', N'Sec', N'TABLE', N'REL_UsuarioRoles';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[REL_UsuarioUnidades]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Alcance de unidades organicas asignadas por usuario.', N'SCHEMA', N'Sec', N'TABLE', N'REL_UsuarioUnidades';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[MAE_Menus]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Estructura jerarquica de navegacion y rutas del sistema.', N'SCHEMA', N'Sec', N'TABLE', N'MAE_Menus';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Sec].[TRS_Sesiones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Sesiones JWT activas y tokens de refresco por usuario.', N'SCHEMA', N'Sec', N'TABLE', N'TRS_Sesiones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_TiposUnidad]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Tipos de unidad organica del PNSR.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_TiposUnidad';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_Ubigeos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Catalogo oficial INEI de departamentos, provincias y distritos.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_Ubigeos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EtapasProyecto]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Etapas del ciclo de inversion del proyecto.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EtapasProyecto';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_ModalidadesEjecucion]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Modalidades de ejecucion de inversiones.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_ModalidadesEjecucion';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EstadosProyecto]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Estados oficiales de obra y proyecto (SSP).', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EstadosProyecto';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_MetasPriorizadas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Metas institucionales y compromisos ante el VMCS.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_MetasPriorizadas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_CategoriasRiesgo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Categorias de clasificacion de riesgos de proyectos.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_CategoriasRiesgo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EscalasProbabilidad]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Escala 1 a 5 de probabilidad de ocurrencia de riesgos.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EscalasProbabilidad';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EscalasImpacto]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Escala 1 a 5 de impacto de riesgos.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EscalasImpacto';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_NivelesRiesgo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Niveles de severidad de riesgo (Baja, Moderada, Alta, Critico).', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_NivelesRiesgo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EstadosRiesgo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Estados del ciclo de vida de un riesgo.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EstadosRiesgo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EstrategiasRiesgo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Estrategias de respuesta frente a riesgos.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EstrategiasRiesgo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_ComponentesObra]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Componentes tecnicos de obra de saneamiento rural.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_ComponentesObra';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_OrigenesRiesgo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Origen de identificacion del riesgo (UT, UPP, sistema).', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_OrigenesRiesgo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_TiposAlerta]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Catalogo oficial de alertas A01 a A21.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_TiposAlerta';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_TiposEvidencia]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Tipos de documentos de evidencia adjuntables.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_TiposEvidencia';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_FormatosReporte]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Formatos de exportacion permitidos (PDF, XLSX, DOCX, CSV).', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_FormatosReporte';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_TiposExportacion]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Tipos de reportes exportables con trazabilidad PNSR.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_TiposExportacion';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_MecanismosFuente]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Mecanismos tecnicos de ingesta de fuentes externas.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_MecanismosFuente';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EstadosLote]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Estados de ejecucion de lotes de sincronizacion.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EstadosLote';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_EstadosConciliacion]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Estados de conciliacion de contrastes entre fuentes.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_EstadosConciliacion';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[MAE_AccionesPriorizacion]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Tipos de accion sobre la priorizacion VMCS.', N'SCHEMA', N'Cfg', N'TABLE', N'MAE_AccionesPriorizacion';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[GEN_Parametros]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Parametros globales configurables por la UPP y TI.', N'SCHEMA', N'Cfg', N'TABLE', N'GEN_Parametros';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[GEN_UmbralesRiesgo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Cortes numericos vigentes para nivel de riesgo.', N'SCHEMA', N'Cfg', N'TABLE', N'GEN_UmbralesRiesgo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[GEN_ReglasAlerta]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Reglas y umbrales activos de evaluacion de alertas.', N'SCHEMA', N'Cfg', N'TABLE', N'GEN_ReglasAlerta';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[GEN_PlantillasDocumento]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Plantillas de generacion de ayuda memoria y reportes.', N'SCHEMA', N'Cfg', N'TABLE', N'GEN_PlantillasDocumento';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[HST_Parametros]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Historial auditable de cambios de parametros UPP.', N'SCHEMA', N'Cfg', N'TABLE', N'HST_Parametros';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Dias de anticipacion de alertas por unidad organica.', N'SCHEMA', N'Cfg', N'TABLE', N'GEN_AnticipacionesAlerta';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Cfg].[GEN_CalendarioCortes]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Calendario semanal de cortes de seguimiento.', N'SCHEMA', N'Cfg', N'TABLE', N'GEN_CalendarioCortes';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[MAE_Fuentes]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Catalogo maestro de fuentes oficiales de datos (SSP, SIAF, SSI, VMCS, OECE, SIGA).', N'SCHEMA', N'Ext', N'TABLE', N'MAE_Fuentes';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[GEN_SecretoReferencias]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Referencias logicas de secretos externos (sin almacenar claves en claro).', N'SCHEMA', N'Ext', N'TABLE', N'GEN_SecretoReferencias';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[GEN_MapeoCampos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Mapeo declarativo de campos origen a columnas destino.', N'SCHEMA', N'Ext', N'TABLE', N'GEN_MapeoCampos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[GEN_TrabajosSincronizacion]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Programacion de trabajos automaticos de sincronizacion.', N'SCHEMA', N'Ext', N'TABLE', N'GEN_TrabajosSincronizacion';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TRS_LotesCarga]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Registro de ejecuciones y resultados de lotes de sincronizacion.', N'SCHEMA', N'Ext', N'TABLE', N'TRS_LotesCarga';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[LOG_ErroresCarga]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Detalle de errores ocurridos durante cargas externas.', N'SCHEMA', N'Ext', N'TABLE', N'LOG_ErroresCarga';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TMP_SspProyectos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Temporal sincronizado de cartera de proyectos desde API SSP-MVCS.', N'SCHEMA', N'Ext', N'TABLE', N'TMP_SspProyectos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Temporal sincronizado de ejecucion presupuestal SIAF/SSI por CUI y mes.', N'SCHEMA', N'Ext', N'TABLE', N'TMP_MefPresupuestos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TMP_CurvaSOficiales]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Temporal sincronizado de puntos de Curva S fisica y financiera.', N'SCHEMA', N'Ext', N'TABLE', N'TMP_CurvaSOficiales';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TMP_Cargas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Area temporal de recepcion cruda de cargas externas.', N'SCHEMA', N'Ext', N'TABLE', N'TMP_Cargas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Ext].[TMP_SspMonitoreo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Snapshot temporal comprimido GZip de la API de monitoreo SSP.', N'SCHEMA', N'Ext', N'TABLE', N'TMP_SspMonitoreo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Archivos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Metadatos e integridad SHA-256 de archivos en Google Drive.', N'SCHEMA', N'App', N'TABLE', N'TRS_Archivos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_ProyectoGestiones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Gestion operativa PNSR por CUI, responsables y validadores.', N'SCHEMA', N'App', N'TABLE', N'TRS_ProyectoGestiones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_ProyeccionesFinancieras]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Proyecciones financieras anuales/mensuales por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_ProyeccionesFinancieras';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Hitos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Hitos programados, validacion v27 y fechas reales por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_Hitos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[HST_Hitos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Historial auditable de reprogramaciones de hitos.', N'SCHEMA', N'App', N'TABLE', N'HST_Hitos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Registros semanales de avance fisico, detalle y validacion.', N'SCHEMA', N'App', N'TABLE', N'TRS_SeguimientosSemanales';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[REL_SeguimientoHitos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Hitos marcados como cumplidos dentro de cada seguimiento semanal.', N'SCHEMA', N'App', N'TABLE', N'REL_SeguimientoHitos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_RevisionesRiesgo]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Confirmacion semanal de revision de riesgos por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_RevisionesRiesgo';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Priorizaciones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Compromisos ante el VMCS y contingencias activas por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_Priorizaciones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[HST_Priorizaciones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Historial de cambios de compromisos VMCS con motivo.', N'SCHEMA', N'App', N'TABLE', N'HST_Priorizaciones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_ContrastesFuente]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Contrastes de calidad de datos entre fuentes oficiales.', N'SCHEMA', N'App', N'TABLE', N'TRS_ContrastesFuente';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Riesgos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Matriz de riesgos identificados, evaluacion 5x5 y tratamiento.', N'SCHEMA', N'App', N'TABLE', N'TRS_Riesgos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[REL_RiesgoCategorias]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Asignacion multiple de categorias por riesgo.', N'SCHEMA', N'App', N'TABLE', N'REL_RiesgoCategorias';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[HST_Riesgos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Historial de cambios de estado y evaluacion de riesgos.', N'SCHEMA', N'App', N'TABLE', N'HST_Riesgos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_PlanAcciones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Acciones de mitigacion o contingencia de cada riesgo.', N'SCHEMA', N'App', N'TABLE', N'TRS_PlanAcciones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Evidencias documentales vinculadas a acciones de plan.', N'SCHEMA', N'App', N'TABLE', N'REL_PlanAccionEvidencias';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[GEN_RiesgoSugerencias]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Catalogo de riesgos sugeridos segun etapa y zona.', N'SCHEMA', N'App', N'TABLE', N'GEN_RiesgoSugerencias';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Compromisos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Acuerdos y compromisos operativos por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_Compromisos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[HST_Compromisos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Historial de seguimiento y cambios de compromisos.', N'SCHEMA', N'App', N'TABLE', N'HST_Compromisos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[REL_CompromisoEvidencias]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Evidencias documentales vinculadas a compromisos.', N'SCHEMA', N'App', N'TABLE', N'REL_CompromisoEvidencias';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Alertas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Alertas activas A01 a A21 evaluadas por el motor del servidor.', N'SCHEMA', N'App', N'TABLE', N'TRS_Alertas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Notificaciones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Notificaciones en bandeja y despachos por correo institucional.', N'SCHEMA', N'App', N'TABLE', N'TRS_Notificaciones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[REL_NotificacionLecturas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Registro de lectura de notificaciones por usuario.', N'SCHEMA', N'App', N'TABLE', N'REL_NotificacionLecturas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Registro de ayudas memoria generadas por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_GeneracionesAyudaMemoria';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Exportaciones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Bitacora de exportaciones PDF/Excel con codigo PNSR y SHA-256.', N'SCHEMA', N'App', N'TABLE', N'TRS_Exportaciones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_CortesCerrados]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Cortes semanales cerrados inmutables.', N'SCHEMA', N'App', N'TABLE', N'TRS_CortesCerrados';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_ProyeccionesMensuales]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Proyecciones mensuales de avance financiero por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_ProyeccionesMensuales';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_ProyeccionMensualSemanas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Desagregacion semanal de cada proyeccion mensual.', N'SCHEMA', N'App', N'TABLE', N'TRS_ProyeccionMensualSemanas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_CartasFianza]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Control de vigencia y renovacion de cartas fianza.', N'SCHEMA', N'App', N'TABLE', N'TRS_CartasFianza';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_Valorizaciones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Seguimiento de valorizaciones de obra por proyecto.', N'SCHEMA', N'App', N'TABLE', N'TRS_Valorizaciones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_DestrabeFichas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Fichas de obras paralizadas, causales, hitos y destrabe VMCS.', N'SCHEMA', N'App', N'TABLE', N'TRS_DestrabeFichas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[App].[TRS_DestrabeCargas]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Historial de cargas de la Matriz Excel VMCS.', N'SCHEMA', N'App', N'TABLE', N'TRS_DestrabeCargas';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Aud].[AUD_Eventos]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Bitacora inmutable append-only de auditoria funcional y tecnica.', N'SCHEMA', N'Aud', N'TABLE', N'AUD_Eventos';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Aud].[AUD_Sesiones]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Auditoria de inicios, cierres y renovaciones de sesion.', N'SCHEMA', N'Aud', N'TABLE', N'AUD_Sesiones';
IF NOT EXISTS (SELECT 1 FROM sys.extended_properties WHERE name = N'MS_Description' AND major_id = OBJECT_ID(N'[Aud].[AUD_AccesosDenegados]') AND minor_id = 0)
    EXEC sys.sp_addextendedproperty N'MS_Description', N'Registro de intentos de acceso denegados (401/403).', N'SCHEMA', N'Aud', N'TABLE', N'AUD_AccesosDenegados';
GO
