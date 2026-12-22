-- 07_Seeds_Operativas_Demo.sql | BD_SIGEPIR | SOLO DESARROLLO
USE [BD_SIGEPIR];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

IF ISNULL(CAST(SESSION_CONTEXT(N'ALLOW_DEMO') AS NVARCHAR(1)), N'N') <> N'S'
BEGIN
    RAISERROR(N'Script demo bloqueado. Ejecute EXEC sp_set_session_context N''ALLOW_DEMO'', N''S''; antes de correrlo.', 16, 1);
    SET NOEXEC ON;
END;
GO

BEGIN TRANSACTION;

-- 0. USUARIOS DEMO (Clave dev: Pnsr#2026Ok!)
MERGE [Sec].[MAE_Usuarios] AS tgt
USING (
    SELECT v.[CodigoExterno], v.[Correo], v.[NombreCompleto], v.[Cargo], uo.[UnidadOrganicaId], v.[Subunidad], v.[EsValidador], v.[OcultoSelector]
    FROM (VALUES
        ('ana',   N'atorres@vivienda.gob.pe',     N'Ana Torres',          N'Especialista de seguimiento', 'UTP',            N'Sub Unidad de Ejecución de Proyectos', 'N', 'N'),
        ('luis',  N'lquispe@vivienda.gob.pe',     N'Luis Quispe',         N'Coordinador',                 'UTP',            N'Sub Unidad de Estudios',               'S', 'N'),
        ('marco', N'mhuaman@vivienda.gob.pe',     N'Marco Huamán',        N'Especialista técnico',        'PIASAR',         N'UGP PIASAR',                           'N', 'N'),
        ('jorge', N'jsalas@vivienda.gob.pe',      N'Jorge Salas',         N'Coordinador',                 'PIASAR',         N'UGP PIASAR',                           'S', 'N'),
        ('rosa',  N'rvilchez@vivienda.gob.pe',    N'Rosa Vílchez',        N'Coordinadora',                'AMAZONIA_RURAL', N'UGP Amazonía Rural',                   'S', 'N'),
        ('carla', N'cmendoza@vivienda.gob.pe',    N'Carla Mendoza',       N'Analista de seguimiento',     'UPP',            N'Sub Unidad de Seguimiento y Evaluación','N', 'N'),
        ('de',    N'de@vivienda.gob.pe',          N'Dirección Ejecutiva', N'Despacho',                    'DE',             N'Dirección Ejecutiva',                  'N', 'N')
    ) AS v([CodigoExterno],[Correo],[NombreCompleto],[Cargo],[UoCod],[Subunidad],[EsValidador],[OcultoSelector])
    INNER JOIN [Sec].[MAE_UnidadesOrganicas] AS uo ON uo.[Codigo] = v.[UoCod]
) AS src
ON tgt.[Correo] = src.[Correo]
WHEN NOT MATCHED THEN
    INSERT ([CodigoExterno],[Correo],[NombreCompleto],[Cargo],[UnidadOrganicaId],[Subunidad],[EsValidador],[OcultoSelector])
    VALUES (src.[CodigoExterno],src.[Correo],src.[NombreCompleto],src.[Cargo],src.[UnidadOrganicaId],src.[Subunidad],src.[EsValidador],src.[OcultoSelector]);

MERGE [Sec].[REL_UsuarioRoles] AS tgt
USING (
    SELECT u.[UsuarioId], r.[RolId]
    FROM (VALUES
        ('ana','REGISTRADOR'), ('marco','REGISTRADOR'),
        ('luis','COORDINADOR_VALIDADOR'), ('jorge','COORDINADOR_VALIDADOR'), ('rosa','COORDINADOR_VALIDADOR'),
        ('carla','ANALISTA_UPP'), ('de','DIRECCION_EJECUTIVA')
    ) AS v([UCod],[RCod])
    INNER JOIN [Sec].[MAE_Usuarios] AS u ON u.[CodigoExterno] = v.[UCod]
    INNER JOIN [Sec].[MAE_Roles] AS r ON r.[Codigo] = v.[RCod]
) AS src
ON tgt.[UsuarioId] = src.[UsuarioId] AND tgt.[RolId] = src.[RolId]
WHEN NOT MATCHED THEN
    INSERT ([UsuarioId],[RolId]) VALUES (src.[UsuarioId],src.[RolId]);

MERGE [Sec].[REL_UsuarioUnidades] AS tgt
USING (
    SELECT u.[UsuarioId], u.[UnidadOrganicaId],
           CASE WHEN r.[Codigo] IN ('ANALISTA_UPP','DIRECCION_EJECUTIVA','ADMINISTRADOR') THEN 'TODO' ELSE 'UNIDAD' END AS [Alcance],
           u.[EsValidador] AS [PuedeValidar]
    FROM [Sec].[MAE_Usuarios] AS u
    INNER JOIN [Sec].[REL_UsuarioRoles] AS ur ON ur.[UsuarioId] = u.[UsuarioId]
    INNER JOIN [Sec].[MAE_Roles] AS r ON r.[RolId] = ur.[RolId]
) AS src
ON tgt.[UsuarioId] = src.[UsuarioId] AND tgt.[UnidadOrganicaId] = src.[UnidadOrganicaId]
WHEN NOT MATCHED THEN
    INSERT ([UsuarioId],[UnidadOrganicaId],[Alcance],[PuedeValidar])
    VALUES (src.[UsuarioId],src.[UnidadOrganicaId],src.[Alcance],src.[PuedeValidar]);

UPDATE [Sec].[MAE_Usuarios]
SET [HashContrasena] = 'PBKDF2$100000$jKLkCjAPpRbISyhAOjr0Og==$o3Qffr36VxyERYOw0hqp6/Qs+aMfdtyw4muxJXL8NHM='
WHERE [HashContrasena] IS NULL OR [HashContrasena] = '';

-- 1. UBIGEOS INEI
MERGE [Cfg].[MAE_Ubigeos] AS tgt
USING (VALUES
    ('021001', N'ANCASH',   N'HUARI',        N'HUARI',   N'SIERRA'),
    ('080105', N'CUSCO',    N'CUSCO',        N'POROY',   N'SIERRA'),
    ('160101', N'LORETO',   N'MAYNAS',       N'IQUITOS', N'SELVA'),
    ('010401', N'AMAZONAS', N'CONDORCANQUI', N'NIEVA',   N'SELVA')
) AS src([CodigoUbigeo],[Departamento],[Provincia],[Distrito],[ZonaGeografica])
ON tgt.[CodigoUbigeo] = src.[CodigoUbigeo]
WHEN NOT MATCHED THEN
    INSERT ([CodigoUbigeo],[Departamento],[Provincia],[Distrito],[ZonaGeografica])
    VALUES (src.[CodigoUbigeo],src.[Departamento],src.[Provincia],src.[Distrito],src.[ZonaGeografica]);

-- 2. LOTES DE CARGA INICIALES (SSP y SSI_MEF)
DECLARE @FuenteSspId BIGINT = (SELECT [FuenteId] FROM [Ext].[MAE_Fuentes] WHERE [Codigo] = 'SSP');
DECLARE @FuenteMefId BIGINT = (SELECT [FuenteId] FROM [Ext].[MAE_Fuentes] WHERE [Codigo] = 'SSI_MEF');
DECLARE @EstadoExitosoId BIGINT = (SELECT [EstadoLoteId] FROM [Cfg].[MAE_EstadosLote] WHERE [Codigo] = 'EXITOSO');
DECLARE @AdminId BIGINT = (SELECT [UsuarioId] FROM [Sec].[MAE_Usuarios] WHERE [CodigoExterno] = 'admin');

DECLARE @LoteSspId BIGINT = (SELECT TOP (1) [LoteCargaId] FROM [Ext].[TRS_LotesCarga] WHERE [FuenteId] = @FuenteSspId AND [FechaCorte] = '2026-11-17');
IF @LoteSspId IS NULL
BEGIN
    INSERT INTO [Ext].[TRS_LotesCarga] ([FuenteId],[TipoEjecucion],[FechaCorte],[FechaFin],[EstadoLoteId],[RegistrosLeidos],[RegistrosAplicados],[RegistrosError],[UsuarioId],[Detalle])
    VALUES (@FuenteSspId, 'MANUAL', '2026-11-17', SYSDATETIMEOFFSET(), @EstadoExitosoId, 4, 4, 0, @AdminId, N'Carga inicial seed operativa SSP');
    SET @LoteSspId = SCOPE_IDENTITY();
END

DECLARE @LoteMefId BIGINT = (SELECT TOP (1) [LoteCargaId] FROM [Ext].[TRS_LotesCarga] WHERE [FuenteId] = @FuenteMefId AND [FechaCorte] = '2026-11-17');
IF @LoteMefId IS NULL
BEGIN
    INSERT INTO [Ext].[TRS_LotesCarga] ([FuenteId],[TipoEjecucion],[FechaCorte],[FechaFin],[EstadoLoteId],[RegistrosLeidos],[RegistrosAplicados],[RegistrosError],[UsuarioId],[Detalle])
    VALUES (@FuenteMefId, 'ARCHIVO', '2026-11-17', SYSDATETIMEOFFSET(), @EstadoExitosoId, 4, 4, 0, @AdminId, N'Carga inicial seed operativa MEF');
    SET @LoteMefId = SCOPE_IDENTITY();
END

-- 3. CACHE OFICIAL SSP ([Ext].[TMP_SspProyectos])
DECLARE @EtapaEjecId BIGINT = (SELECT [EtapaProyectoId] FROM [Cfg].[MAE_EtapasProyecto] WHERE [Codigo] = 'EJECUCION_OBRA');
DECLARE @ModContrataId BIGINT = (SELECT [ModalidadEjecucionId] FROM [Cfg].[MAE_ModalidadesEjecucion] WHERE [Codigo] = 'CONTRATA');
DECLARE @ModNucleoId BIGINT = (SELECT [ModalidadEjecucionId] FROM [Cfg].[MAE_ModalidadesEjecucion] WHERE [Codigo] = 'NUCLEO_EJECUTOR');
DECLARE @EstEjecId BIGINT = (SELECT [EstadoProyectoId] FROM [Cfg].[MAE_EstadosProyecto] WHERE [Codigo] = 'EN_EJECUCION');
DECLARE @EstParalId BIGINT = (SELECT [EstadoProyectoId] FROM [Cfg].[MAE_EstadosProyecto] WHERE [Codigo] = 'PARALIZADA');

MERGE [Ext].[TMP_SspProyectos] AS tgt
USING (
    SELECT v.[Cui], v.[NombreOficial], v.[UnidadSspCodigo], v.[EtapaId], v.[ModId], v.[EstId], u.[UbigeoId],
           v.[Beneficiarios], v.[Conexiones], v.[CostoInversion], v.[DeficitEstimado],
           v.[AvanceFisicoReal], v.[AvanceFisicoProg], v.[RitmoSemanal], v.[FechaTerminoVigente], v.[ContratoJson],
           CONVERT(CHAR(64), HASHBYTES('SHA2_256', v.[Cui] + N'|2026-11-17'), 2) AS [HashRegistro]
    FROM (VALUES
        ('9100101', N'Mejoramiento del servicio de agua potable y saneamiento rural en la localidad de Huaylla Alta', 'UTP', @EtapaEjecId, @ModContrataId, @EstEjecId, '021001', 1420, 355, 6850000.00, 380000.00, 68.50, 74.00, 2.100, CAST('2026-12-20' AS DATE), N'{"ejecutor":"Consorcio Huaylla","supervisor":"Supervisión Andina SAC","montoContratado":5920000}'),
        ('9100102', N'Creación del sistema de saneamiento rural integral en Santa Rosa de Pampa',                   'UTP', @EtapaEjecId, @ModNucleoId,   @EstEjecId, '080105',  980, 245, 4120000.00,      0.00, 84.00, 82.00, 2.800, CAST('2026-12-15' AS DATE), N'{"ejecutor":"Núcleo Ejecutor Santa Rosa de Pampa","supervisor":"Inspector PNSR","montoContratado":3800000}'),
        ('9100107', N'Ampliación del servicio de agua potable y UBS en la comunidad nativa La Palma',                 'PIASAR', @EtapaEjecId, @ModNucleoId, @EstEjecId, '160101', 1150, 280, 5340000.00,      0.00, 52.00, 66.00, 1.500, CAST('2026-12-28' AS DATE), N'{"ejecutor":"Núcleo Ejecutor La Palma","supervisor":"Inspector PNSR","montoContratado":4900000}'),
        ('9100111', N'Mejoramiento del sistema de agua potable y disposición sanitaria de excretas en Nazareth',      'AMAZONIA_RURAL', @EtapaEjecId, @ModContrataId, @EstParalId, '010401', 1680, 410, 8900000.00, 640000.00, 38.00, 61.00, 0.000, CAST('2027-03-30' AS DATE), N'{"ejecutor":"Consorcio Nazareth","supervisor":"Supervisión Amazónica SAC","montoContratado":8100000}')
    ) AS v([Cui],[NombreOficial],[UnidadSspCodigo],[EtapaId],[ModId],[EstId],[UbCod],[Beneficiarios],[Conexiones],[CostoInversion],[DeficitEstimado],[AvanceFisicoReal],[AvanceFisicoProg],[RitmoSemanal],[FechaTerminoVigente],[ContratoJson])
    INNER JOIN [Cfg].[MAE_Ubigeos] AS u ON u.[CodigoUbigeo] = v.[UbCod]
) AS src
ON tgt.[Cui] = src.[Cui]
WHEN NOT MATCHED THEN
    INSERT ([Cui],[NombreOficial],[UnidadSspCodigo],[EtapaProyectoId],[ModalidadEjecucionId],[EstadoProyectoId],[UbigeoId],[Beneficiarios],[Conexiones],[CostoInversion],[DeficitEstimado],[AvanceFisicoReal],[AvanceFisicoProg],[RitmoSemanal],[FechaTerminoVigente],[ContratoJson],[FuenteId],[FechaCorte],[LoteCargaId],[HashRegistro])
    VALUES (src.[Cui],src.[NombreOficial],src.[UnidadSspCodigo],src.[EtapaId],src.[ModId],src.[EstId],src.[UbigeoId],src.[Beneficiarios],src.[Conexiones],src.[CostoInversion],src.[DeficitEstimado],src.[AvanceFisicoReal],src.[AvanceFisicoProg],src.[RitmoSemanal],src.[FechaTerminoVigente],src.[ContratoJson],@FuenteSspId,'2026-11-17',@LoteSspId,src.[HashRegistro]);

-- 4. CACHE OFICIAL MEF ([Ext].[TMP_MefPresupuestos])
MERGE [Ext].[TMP_MefPresupuestos] AS tgt
USING (VALUES
    ('9100101', 2026, 0, 2800000.00, 3150000.00, 2950000.00, 2740000.00, 2210000.00, 2180000.00, N'ACTIVO'),
    ('9100102', 2026, 0, 1950000.00, 2100000.00, 2050000.00, 1980000.00, 1790000.00, 1750000.00, N'ACTIVO'),
    ('9100107', 2026, 0, 2400000.00, 2650000.00, 2300000.00, 2120000.00, 1520000.00, 1490000.00, N'ACTIVO'),
    ('9100111', 2026, 0, 3200000.00, 3600000.00, 2400000.00, 2100000.00, 1280000.00, 1250000.00, N'ACTIVO')
) AS src([Cui],[Anio],[Mes],[Pia],[Pim],[Certificado],[Comprometido],[Devengado],[Girado],[EstadoSsi])
ON tgt.[Cui] = src.[Cui] AND tgt.[Anio] = src.[Anio] AND tgt.[Mes] = src.[Mes] AND tgt.[FuenteId] = @FuenteMefId
WHEN NOT MATCHED THEN
    INSERT ([Cui],[Anio],[Mes],[Pia],[Pim],[Certificado],[Comprometido],[Devengado],[Girado],[EstadoSsi],[FuenteId],[FechaCorte],[LoteCargaId],[HashRegistro])
    VALUES (src.[Cui],src.[Anio],src.[Mes],src.[Pia],src.[Pim],src.[Certificado],src.[Comprometido],src.[Devengado],src.[Girado],src.[EstadoSsi],@FuenteMefId,'2026-11-17',@LoteMefId,CONVERT(CHAR(64), HASHBYTES('SHA2_256', src.[Cui] + N'|MEF|2026'), 2));

-- 5. CURVA S OFICIAL ([Ext].[TMP_CurvaSOficiales])
MERGE [Ext].[TMP_CurvaSOficiales] AS tgt
USING (VALUES
    ('9100101', CAST('2026-09-01' AS DATE), 45.00, 41.00, 39.50),
    ('9100101', CAST('2026-10-01' AS DATE), 60.00, 55.20, 53.00),
    ('9100101', CAST('2026-11-17' AS DATE), 74.00, 68.50, 65.80),
    ('9100102', CAST('2026-09-01' AS DATE), 55.00, 56.00, 54.00),
    ('9100102', CAST('2026-10-01' AS DATE), 70.00, 71.50, 69.00),
    ('9100102', CAST('2026-11-17' AS DATE), 82.00, 84.00, 85.20)
) AS src([Cui],[FechaPunto],[ProgramadoPct],[FisicoPct],[FinancieroPct])
ON tgt.[Cui] = src.[Cui] AND tgt.[FechaPunto] = src.[FechaPunto] AND tgt.[FuenteId] = @FuenteSspId
WHEN NOT MATCHED THEN
    INSERT ([Cui],[FechaPunto],[ProgramadoPct],[FisicoPct],[FinancieroPct],[FuenteId],[FechaCorte],[LoteCargaId],[HashRegistro])
    VALUES (src.[Cui],src.[FechaPunto],src.[ProgramadoPct],src.[FisicoPct],src.[FinancieroPct],@FuenteSspId,'2026-11-17',@LoteSspId,CONVERT(CHAR(64), HASHBYTES('SHA2_256', src.[Cui] + N'|' + CONVERT(VARCHAR(10), src.[FechaPunto], 23)), 2));

-- 6. GESTION PROPIA PNSR ([App].[TRS_ProyectoGestiones])
MERGE [App].[TRS_ProyectoGestiones] AS tgt
USING (
    SELECT v.[Cui], v.[NombreCorto], uo.[UnidadOrganicaId], v.[TipoCartera], v.[CulminaAnioVigente], v.[EsMultianualSiguiente], u.[UsuarioId] AS [UsuarioIdResponsable]
    FROM (VALUES
        ('9100101', N'Huaylla Alta',       'UTP',            'DIRECTA',            N'Sí',   'N', 'ana'),
        ('9100102', N'Santa Rosa de Pampa','UTP',            'DIRECTA',            N'Sí',   'N', 'ana'),
        ('9100107', N'La Palma',           'PIASAR',         'DIRECTA',            N'Duda', 'N', 'marco'),
        ('9100111', N'Nazareth',           'AMAZONIA_RURAL', 'CONVENIO_MUNICIPAL', N'No',   'S', 'rosa')
    ) AS v([Cui],[NombreCorto],[UoCod],[TipoCartera],[CulminaAnioVigente],[EsMultianualSiguiente],[RespCod])
    INNER JOIN [Sec].[MAE_UnidadesOrganicas] AS uo ON uo.[Codigo] = v.[UoCod]
    INNER JOIN [Sec].[MAE_Usuarios] AS u ON u.[CodigoExterno] = v.[RespCod]
) AS src
ON tgt.[Cui] = src.[Cui]
WHEN NOT MATCHED THEN
    INSERT ([Cui],[NombreCorto],[UnidadOrganicaId],[TipoCartera],[CulminaAnioVigente],[EsMultianualSiguiente],[UsuarioIdResponsable],[FuenteIdPrimaria])
    VALUES (src.[Cui],src.[NombreCorto],src.[UnidadOrganicaId],src.[TipoCartera],src.[CulminaAnioVigente],src.[EsMultianualSiguiente],src.[UsuarioIdResponsable],@FuenteSspId);

-- 7. HITOS ([App].[TRS_Hitos])
MERGE [App].[TRS_Hitos] AS tgt
USING (
    SELECT pg.[ProyectoGestionId], v.[CodigoHito], v.[TipoHito], v.[Descripcion], v.[FechaProgramada], v.[FechaReal], v.[EstadoHito]
    FROM (VALUES
        ('9100101', 'H-101-1', 'T', N'Culminación de captación y línea de conducción', CAST('2026-10-30' AS DATE), CAST('2026-10-28' AS DATE), N'Cumplido'),
        ('9100101', 'H-101-2', 'T', N'Instalación de redes de distribución y UBS',     CAST('2026-11-25' AS DATE), NULL,                      N'Pendiente'),
        ('9100101', 'H-101-3', 'P', N'Valorización N.° 08 devengada',                  CAST('2026-11-10' AS DATE), NULL,                      N'Pendiente'),
        ('9100102', 'H-102-1', 'T', N'Prueba hidráulica de reservorio',                CAST('2026-11-22' AS DATE), NULL,                      N'Pendiente'),
        ('9100107', 'H-107-1', 'T', N'Entrega de materiales en puerto fluvial',        CAST('2026-11-05' AS DATE), NULL,                      N'Pendiente'),
        ('9100111', 'H-111-1', 'T', N'Suscripción de acta de reinicio de obra',        CAST('2026-11-20' AS DATE), NULL,                      N'Pendiente')
    ) AS v([Cui],[CodigoHito],[TipoHito],[Descripcion],[FechaProgramada],[FechaReal],[EstadoHito])
    INNER JOIN [App].[TRS_ProyectoGestiones] AS pg ON pg.[Cui] = v.[Cui]
) AS src
ON tgt.[ProyectoGestionId] = src.[ProyectoGestionId] AND tgt.[CodigoHito] = src.[CodigoHito]
WHEN NOT MATCHED THEN
    INSERT ([ProyectoGestionId],[CodigoHito],[TipoHito],[Descripcion],[FechaProgramada],[FechaReal],[EstadoHito],[OrigenExterno],[FuenteId],[FechaCorte],[LoteCargaId])
    VALUES (src.[ProyectoGestionId],src.[CodigoHito],src.[TipoHito],src.[Descripcion],src.[FechaProgramada],src.[FechaReal],src.[EstadoHito],'S',@FuenteSspId,'2026-11-17',@LoteSspId);

-- 8. PRIORIZACIONES ([App].[TRS_Priorizaciones] y [App].[HST_Priorizaciones])
DECLARE @UppId BIGINT = (SELECT [UsuarioId] FROM [Sec].[MAE_Usuarios] WHERE [CodigoExterno] = 'carla');
DECLARE @MetaCulminarId BIGINT = (SELECT [MetaPriorizadaId] FROM [Cfg].[MAE_MetasPriorizadas] WHERE [Codigo] = 'CULMINAR_OBRA');
DECLARE @AccIncId BIGINT = (SELECT [AccionPriorizacionId] FROM [Cfg].[MAE_AccionesPriorizacion] WHERE [Codigo] = 'INCLUSION');

MERGE [App].[TRS_Priorizaciones] AS tgt
USING (
    SELECT pg.[ProyectoGestionId], N'Priorizado' AS [TipoPriorizacion], @MetaCulminarId AS [MetaPriorizadaId], v.[FechaMeta], v.[Sustento]
    FROM (VALUES
        ('9100101', CAST('2026-12-20' AS DATE), N'Priorizado en sesión de Dirección Ejecutiva N.° 12-2026'),
        ('9100107', CAST('2026-12-28' AS DATE), N'Priorizado por seguimiento estratégico Q4')
    ) AS v([Cui],[FechaMeta],[Sustento])
    INNER JOIN [App].[TRS_ProyectoGestiones] AS pg ON pg.[Cui] = v.[Cui]
) AS src
ON tgt.[ProyectoGestionId] = src.[ProyectoGestionId]
WHEN NOT MATCHED THEN
    INSERT ([ProyectoGestionId],[TipoPriorizacion],[MetaPriorizadaId],[FechaMeta],[Sustento],[FechaInicioVigencia],[UsuarioId])
    VALUES (src.[ProyectoGestionId],src.[TipoPriorizacion],src.[MetaPriorizadaId],src.[FechaMeta],src.[Sustento],'2026-10-01',@UppId);

INSERT INTO [App].[HST_Priorizaciones] ([ProyectoGestionId],[FechaEvento],[AccionPriorizacionId],[ValorAnterior],[ValorNuevo],[Motivo],[UsuarioId])
SELECT p.[ProyectoGestionId], '2026-10-01', @AccIncId, NULL, N'CULMINAR LA OBRA', p.[Sustento], @UppId
FROM [App].[TRS_Priorizaciones] AS p
WHERE NOT EXISTS (SELECT 1 FROM [App].[HST_Priorizaciones] AS h WHERE h.[ProyectoGestionId] = p.[ProyectoGestionId]);

-- 9. RIESGOS OECE Y PLANES DE ACCION ([App].[TRS_Riesgos], [App].[REL_RiesgoCategorias], [App].[TRS_PlanAcciones])
DECLARE @AnaId BIGINT = (SELECT [UsuarioId] FROM [Sec].[MAE_Usuarios] WHERE [CodigoExterno] = 'ana');
DECLARE @LuisId BIGINT = (SELECT [UsuarioId] FROM [Sec].[MAE_Usuarios] WHERE [CodigoExterno] = 'luis');
DECLARE @RosaId BIGINT = (SELECT [UsuarioId] FROM [Sec].[MAE_Usuarios] WHERE [CodigoExterno] = 'rosa');
DECLARE @UmbralId BIGINT = (SELECT TOP (1) [UmbralRiesgoId] FROM [Cfg].[GEN_UmbralesRiesgo] WHERE [Codigo] = 'OECE_VIGENTE');
DECLARE @CompGeneralId BIGINT = (SELECT [ComponenteObraId] FROM [Cfg].[MAE_ComponentesObra] WHERE [Codigo] = 'GENERAL');
DECLARE @CompRedesId BIGINT = (SELECT [ComponenteObraId] FROM [Cfg].[MAE_ComponentesObra] WHERE [Codigo] = 'REDES_DIST');
DECLARE @OrigSegId BIGINT = (SELECT [OrigenRiesgoId] FROM [Cfg].[MAE_OrigenesRiesgo] WHERE [Codigo] = 'SEGUIMIENTO_SEMANAL');
DECLARE @ProbAltaId BIGINT = (SELECT [EscalaProbabilidadId] FROM [Cfg].[MAE_EscalasProbabilidad] WHERE [Codigo] = 'ALTA');
DECLARE @ProbMuyAltaId BIGINT = (SELECT [EscalaProbabilidadId] FROM [Cfg].[MAE_EscalasProbabilidad] WHERE [Codigo] = 'MUY_ALTA');
DECLARE @ImpAltoId BIGINT = (SELECT [EscalaImpactoId] FROM [Cfg].[MAE_EscalasImpacto] WHERE [Codigo] = 'ALTO');
DECLARE @ImpMuyAltoId BIGINT = (SELECT [EscalaImpactoId] FROM [Cfg].[MAE_EscalasImpacto] WHERE [Codigo] = 'MUY_ALTO');
DECLARE @NivAltaId BIGINT = (SELECT [NivelRiesgoId] FROM [Cfg].[MAE_NivelesRiesgo] WHERE [Codigo] = 'ALTA');
DECLARE @NivCritId BIGINT = (SELECT [NivelRiesgoId] FROM [Cfg].[MAE_NivelesRiesgo] WHERE [Codigo] = 'CRITICO');
DECLARE @EstTratId BIGINT = (SELECT [EstadoRiesgoId] FROM [Cfg].[MAE_EstadosRiesgo] WHERE [Codigo] = 'EN_TRATAMIENTO');
DECLARE @EstratMitId BIGINT = (SELECT [EstrategiaRiesgoId] FROM [Cfg].[MAE_EstrategiasRiesgo] WHERE [Codigo] = 'MITIGAR');

IF NOT EXISTS (SELECT 1 FROM [App].[TRS_Riesgos] WHERE [Codigo] = 'R-0001')
BEGIN
    DECLARE @Pg101 BIGINT = (SELECT [ProyectoGestionId] FROM [App].[TRS_ProyectoGestiones] WHERE [Cui] = '9100101');
    INSERT INTO [App].[TRS_Riesgos] ([Codigo],[ProyectoGestionId],[ComponenteObraId],[OrigenRiesgoId],[Mitigable],[Causa],[Evento],[Consecuencia],[EscalaProbabilidadId],[EscalaImpactoId],[PuntajeCalculado],[UmbralRiesgoId],[NivelRiesgoId],[EstadoRiesgoId],[EstrategiaRiesgoId],[ResponsableTexto],[FechaLimite],[EstadoValidacion],[UsuarioIdValidador],[FechaValidacion],[FechaRegistro],[UsuarioIdRegistrador])
    VALUES ('R-0001', @Pg101, @CompRedesId, @OrigSegId, 'S', N'Lluvias intensas tempranas en zona altoandina', N'Retraso en excavación de zanjas de redes de distribución', N'Desfase de 18 días en cronograma de culminación 2026', @ProbAltaId, @ImpAltoId, 0.280, @UmbralId, @NivAltaId, @EstTratId, @EstratMitId, N'Consorcio Huaylla / Residente', '2026-11-30', N'Validado', @LuisId, '2026-11-12', '2026-11-10', @AnaId);

    DECLARE @R1 BIGINT = SCOPE_IDENTITY();
    INSERT INTO [App].[REL_RiesgoCategorias] ([RiesgoId],[CategoriaRiesgoId])
    SELECT @R1, [CategoriaRiesgoId] FROM [Cfg].[MAE_CategoriasRiesgo] WHERE [Codigo] = 'CLIMATOLOGICOS';

    INSERT INTO [App].[TRS_PlanAcciones] ([RiesgoId],[OrdenVisual],[Descripcion],[ResponsableTexto],[FechaCompromiso],[AvancePct],[EstadoAccion])
    VALUES (@R1, 1, N'Habilitar dos frentes adicionales de excavación y bombas de drenaje', N'Residente de Obra', '2026-11-22', 60, N'En curso');
END

IF NOT EXISTS (SELECT 1 FROM [App].[TRS_Riesgos] WHERE [Codigo] = 'R-0002')
BEGIN
    DECLARE @Pg111 BIGINT = (SELECT [ProyectoGestionId] FROM [App].[TRS_ProyectoGestiones] WHERE [Cui] = '9100111');
    INSERT INTO [App].[TRS_Riesgos] ([Codigo],[ProyectoGestionId],[ComponenteObraId],[OrigenRiesgoId],[Mitigable],[Causa],[Evento],[Consecuencia],[EscalaProbabilidadId],[EscalaImpactoId],[PuntajeCalculado],[UmbralRiesgoId],[NivelRiesgoId],[EstadoRiesgoId],[EstrategiaRiesgoId],[ResponsableTexto],[FechaLimite],[EstadoValidacion],[UsuarioIdValidador],[FechaValidacion],[FechaRegistro],[UsuarioIdRegistrador])
    VALUES ('R-0002', @Pg111, @CompGeneralId, @OrigSegId, 'N', N'Controversia arbitral pendiente con contratista anterior', N'Paralización prolongada sin disponibilidad de saldo de obra', N'Imposibilidad de reiniciar la obra en el ejercicio 2026', @ProbMuyAltaId, @ImpMuyAltoId, 0.720, @UmbralId, @NivCritId, @EstTratId, @EstratMitId, N'UGP Amazonía Rural / OAJ', '2026-11-28', N'Validado', @RosaId, '2026-11-08', '2026-11-05', @RosaId);

    DECLARE @R2 BIGINT = SCOPE_IDENTITY();
    INSERT INTO [App].[REL_RiesgoCategorias] ([RiesgoId],[CategoriaRiesgoId])
    SELECT @R2, [CategoriaRiesgoId] FROM [Cfg].[MAE_CategoriasRiesgo] WHERE [Codigo] = 'LEGALES_CONTRAT';

    INSERT INTO [App].[TRS_PlanAcciones] ([RiesgoId],[OrdenVisual],[Descripcion],[ResponsableTexto],[FechaCompromiso],[AvancePct],[EstadoAccion])
    VALUES (@R2, 1, N'Emitir informe técnico-legal para resolución y expediente de saldo', N'Coordinación Legal UGP-AR', '2026-11-15', 40, N'En curso');
END

-- 10. COMPROMISOS ([App].[TRS_Compromisos] y [App].[HST_Compromisos])
IF NOT EXISTS (SELECT 1 FROM [App].[TRS_Compromisos] WHERE [Codigo] = 'C-0001')
BEGIN
    DECLARE @Pg101C BIGINT = (SELECT [ProyectoGestionId] FROM [App].[TRS_ProyectoGestiones] WHERE [Cui] = '9100101');
    INSERT INTO [App].[TRS_Compromisos] ([Codigo],[ProyectoGestionId],[TipoCompromiso],[Problema],[Decision],[ResponsableTexto],[FechaCompromiso],[EstadoCompromiso],[FechaRegistro],[UsuarioId])
    VALUES ('C-0001', @Pg101C, N'Compromiso', N'Déficit de S/ 380,000 para cierre de valorizaciones Q4', N'UPP gestionará nota modificatoria presupuestal antes del 25/11', N'Sub Unidad de Presupuesto UPP', '2026-11-25', N'En curso', '2026-11-12', @UppId);
    DECLARE @C1 BIGINT = SCOPE_IDENTITY();
    INSERT INTO [App].[HST_Compromisos] ([CompromisoId],[EstadoAnterior],[EstadoNuevo],[Comentario],[UsuarioId])
    VALUES (@C1, NULL, N'En curso', N'Compromiso acordado en comité de seguimiento semanal', @UppId);
END

IF NOT EXISTS (SELECT 1 FROM [App].[TRS_Compromisos] WHERE [Codigo] = 'C-0002')
BEGIN
    DECLARE @Pg107C BIGINT = (SELECT [ProyectoGestionId] FROM [App].[TRS_ProyectoGestiones] WHERE [Cui] = '9100107');
    IF @Pg107C IS NOT NULL
    BEGIN
        INSERT INTO [App].[TRS_Compromisos] ([Codigo],[ProyectoGestionId],[TipoCompromiso],[Problema],[Decision],[ResponsableTexto],[FechaCompromiso],[EstadoCompromiso],[FechaRegistro],[UsuarioId])
        VALUES ('C-0002', @Pg107C, N'Contingencia', N'Riesgo de retraso en entrega de obra por lluvias', N'Activar plan de contingencia y seguimiento quincenal de meta Q4', N'Coordinación Técnica UTP', '2026-12-28', N'Pendiente', '2026-11-12', @UppId);
        DECLARE @C2 BIGINT = SCOPE_IDENTITY();
        INSERT INTO [App].[HST_Compromisos] ([CompromisoId],[EstadoAnterior],[EstadoNuevo],[Comentario],[UsuarioId])
        VALUES (@C2, NULL, N'Pendiente', N'Incorporado como compromiso de contingencia del periodo', @UppId);
    END
END

COMMIT TRANSACTION;
GO
SET NOEXEC OFF;
GO
