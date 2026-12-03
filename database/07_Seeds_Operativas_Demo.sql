/*******************************************************************************
* MVCS - PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR)
* OFICINA DE TECNOLOGIAS DE LA INFORMACION (OTI) / OGEI
* NOMBRE: 03-semillas-operativas-demo.sql (Base de Datos: BD_SSCPI)
* OBJETIVO: Carga idempotente de datos operativos iniciales (Ubigeos, lotes,
*           caches SSP/MEF/Curva S, ProyectoGestiones, Hitos, Priorizaciones,
*           Riesgos OECE, Planes de Accion y Compromisos) para entorno local.
* DESCRIPCION: Ejecutar DESPUES de 01-modelo-datos.sql y 02-semillas-iniciales.sql.
*******************************************************************************/

USE [BD_SSCPI];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

-- 1. UBIGEOS INEI
MERGE [Cfg].[Ubigeos] AS tgt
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
DECLARE @FuenteSspId BIGINT = (SELECT [FuenteId] FROM [Ext].[Fuentes] WHERE [Codigo] = 'SSP');
DECLARE @FuenteMefId BIGINT = (SELECT [FuenteId] FROM [Ext].[Fuentes] WHERE [Codigo] = 'SSI_MEF');
DECLARE @EstadoExitosoId BIGINT = (SELECT [EstadoLoteId] FROM [Cfg].[EstadosLote] WHERE [Codigo] = 'EXITOSO');
DECLARE @AdminId BIGINT = (SELECT [UsuarioId] FROM [Sec].[Usuarios] WHERE [CodigoExterno] = 'admin');

DECLARE @LoteSspId BIGINT = (SELECT TOP (1) [LoteCargaId] FROM [Ext].[LotesCarga] WHERE [FuenteId] = @FuenteSspId AND [FechaCorte] = '2026-11-17');
IF @LoteSspId IS NULL
BEGIN
    INSERT INTO [Ext].[LotesCarga] ([FuenteId],[TipoEjecucion],[FechaCorte],[FechaFin],[EstadoLoteId],[RegistrosLeidos],[RegistrosAplicados],[RegistrosError],[UsuarioId],[Detalle])
    VALUES (@FuenteSspId, 'MANUAL', '2026-11-17', SYSDATETIMEOFFSET(), @EstadoExitosoId, 4, 4, 0, @AdminId, N'Carga inicial seed operativa SSP');
    SET @LoteSspId = SCOPE_IDENTITY();
END

DECLARE @LoteMefId BIGINT = (SELECT TOP (1) [LoteCargaId] FROM [Ext].[LotesCarga] WHERE [FuenteId] = @FuenteMefId AND [FechaCorte] = '2026-11-17');
IF @LoteMefId IS NULL
BEGIN
    INSERT INTO [Ext].[LotesCarga] ([FuenteId],[TipoEjecucion],[FechaCorte],[FechaFin],[EstadoLoteId],[RegistrosLeidos],[RegistrosAplicados],[RegistrosError],[UsuarioId],[Detalle])
    VALUES (@FuenteMefId, 'ARCHIVO', '2026-11-17', SYSDATETIMEOFFSET(), @EstadoExitosoId, 4, 4, 0, @AdminId, N'Carga inicial seed operativa MEF');
    SET @LoteMefId = SCOPE_IDENTITY();
END

-- 3. CACHE OFICIAL SSP ([Ext].[CacheSspProyectos])
DECLARE @EtapaEjecId BIGINT = (SELECT [EtapaProyectoId] FROM [Cfg].[EtapasProyecto] WHERE [Codigo] = 'EJECUCION_OBRA');
DECLARE @ModContrataId BIGINT = (SELECT [ModalidadEjecucionId] FROM [Cfg].[ModalidadesEjecucion] WHERE [Codigo] = 'CONTRATA');
DECLARE @ModNucleoId BIGINT = (SELECT [ModalidadEjecucionId] FROM [Cfg].[ModalidadesEjecucion] WHERE [Codigo] = 'NUCLEO_EJECUTOR');
DECLARE @EstEjecId BIGINT = (SELECT [EstadoProyectoId] FROM [Cfg].[EstadosProyecto] WHERE [Codigo] = 'EN_EJECUCION');
DECLARE @EstParalId BIGINT = (SELECT [EstadoProyectoId] FROM [Cfg].[EstadosProyecto] WHERE [Codigo] = 'PARALIZADA');

MERGE [Ext].[CacheSspProyectos] AS tgt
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
    INNER JOIN [Cfg].[Ubigeos] AS u ON u.[CodigoUbigeo] = v.[UbCod]
) AS src
ON tgt.[Cui] = src.[Cui]
WHEN NOT MATCHED THEN
    INSERT ([Cui],[NombreOficial],[UnidadSspCodigo],[EtapaProyectoId],[ModalidadEjecucionId],[EstadoProyectoId],[UbigeoId],[Beneficiarios],[Conexiones],[CostoInversion],[DeficitEstimado],[AvanceFisicoReal],[AvanceFisicoProg],[RitmoSemanal],[FechaTerminoVigente],[ContratoJson],[FuenteId],[FechaCorte],[LoteCargaId],[HashRegistro])
    VALUES (src.[Cui],src.[NombreOficial],src.[UnidadSspCodigo],src.[EtapaId],src.[ModId],src.[EstId],src.[UbigeoId],src.[Beneficiarios],src.[Conexiones],src.[CostoInversion],src.[DeficitEstimado],src.[AvanceFisicoReal],src.[AvanceFisicoProg],src.[RitmoSemanal],src.[FechaTerminoVigente],src.[ContratoJson],@FuenteSspId,'2026-11-17',@LoteSspId,src.[HashRegistro]);

-- 4. CACHE OFICIAL MEF ([Ext].[CacheMefPresupuestos])
MERGE [Ext].[CacheMefPresupuestos] AS tgt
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

-- 5. CURVA S OFICIAL ([Ext].[CacheCurvaSOficiales])
MERGE [Ext].[CacheCurvaSOficiales] AS tgt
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

-- 6. GESTION PROPIA PNSR ([App].[ProyectoGestiones])
MERGE [App].[ProyectoGestiones] AS tgt
USING (
    SELECT v.[Cui], v.[NombreCorto], uo.[UnidadOrganicaId], v.[TipoCartera], v.[CulminaAnioVigente], v.[EsMultianualSiguiente], u.[UsuarioId] AS [UsuarioIdResponsable]
    FROM (VALUES
        ('9100101', N'Huaylla Alta',       'UTP',            'DIRECTA',            N'Sí',   'N', 'ana'),
        ('9100102', N'Santa Rosa de Pampa','UTP',            'DIRECTA',            N'Sí',   'N', 'ana'),
        ('9100107', N'La Palma',           'PIASAR',         'DIRECTA',            N'Duda', 'N', 'marco'),
        ('9100111', N'Nazareth',           'AMAZONIA_RURAL', 'CONVENIO_MUNICIPAL', N'No',   'S', 'rosa')
    ) AS v([Cui],[NombreCorto],[UoCod],[TipoCartera],[CulminaAnioVigente],[EsMultianualSiguiente],[RespCod])
    INNER JOIN [Sec].[UnidadesOrganicas] AS uo ON uo.[Codigo] = v.[UoCod]
    INNER JOIN [Sec].[Usuarios] AS u ON u.[CodigoExterno] = v.[RespCod]
) AS src
ON tgt.[Cui] = src.[Cui]
WHEN NOT MATCHED THEN
    INSERT ([Cui],[NombreCorto],[UnidadOrganicaId],[TipoCartera],[CulminaAnioVigente],[EsMultianualSiguiente],[UsuarioIdResponsable],[FuenteIdPrimaria])
    VALUES (src.[Cui],src.[NombreCorto],src.[UnidadOrganicaId],src.[TipoCartera],src.[CulminaAnioVigente],src.[EsMultianualSiguiente],src.[UsuarioIdResponsable],@FuenteSspId);

-- 7. HITOS ([App].[Hitos])
MERGE [App].[Hitos] AS tgt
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
    INNER JOIN [App].[ProyectoGestiones] AS pg ON pg.[Cui] = v.[Cui]
) AS src
ON tgt.[ProyectoGestionId] = src.[ProyectoGestionId] AND tgt.[CodigoHito] = src.[CodigoHito]
WHEN NOT MATCHED THEN
    INSERT ([ProyectoGestionId],[CodigoHito],[TipoHito],[Descripcion],[FechaProgramada],[FechaReal],[EstadoHito],[OrigenExterno],[FuenteId],[FechaCorte],[LoteCargaId])
    VALUES (src.[ProyectoGestionId],src.[CodigoHito],src.[TipoHito],src.[Descripcion],src.[FechaProgramada],src.[FechaReal],src.[EstadoHito],'S',@FuenteSspId,'2026-11-17',@LoteSspId);

-- 8. PRIORIZACIONES ([App].[Priorizaciones] y [App].[PriorizacionHistoriales])
DECLARE @UppId BIGINT = (SELECT [UsuarioId] FROM [Sec].[Usuarios] WHERE [CodigoExterno] = 'carla');
DECLARE @MetaCulminarId BIGINT = (SELECT [MetaPriorizadaId] FROM [Cfg].[MetasPriorizadas] WHERE [Codigo] = 'CULMINAR_OBRA');
DECLARE @AccIncId BIGINT = (SELECT [AccionPriorizacionId] FROM [Cfg].[AccionesPriorizacion] WHERE [Codigo] = 'INCLUSION');

MERGE [App].[Priorizaciones] AS tgt
USING (
    SELECT pg.[ProyectoGestionId], v.[TipoPriorizacion], @MetaCulminarId AS [MetaPriorizadaId], v.[FechaMeta], v.[Sustento]
    FROM (VALUES
        ('9100101', N'Compromiso',   CAST('2026-12-20' AS DATE), N'Priorizado en sesión de Dirección Ejecutiva N.° 12-2026'),
        ('9100107', N'Contingencia', CAST('2026-12-28' AS DATE), N'Incorporado como contingencia de ejecución presupuestal Q4')
    ) AS v([Cui],[TipoPriorizacion],[FechaMeta],[Sustento])
    INNER JOIN [App].[ProyectoGestiones] AS pg ON pg.[Cui] = v.[Cui]
) AS src
ON tgt.[ProyectoGestionId] = src.[ProyectoGestionId]
WHEN NOT MATCHED THEN
    INSERT ([ProyectoGestionId],[TipoPriorizacion],[MetaPriorizadaId],[FechaMeta],[Sustento],[FechaInicioVigencia],[UsuarioId])
    VALUES (src.[ProyectoGestionId],src.[TipoPriorizacion],src.[MetaPriorizadaId],src.[FechaMeta],src.[Sustento],'2026-10-01',@UppId);

INSERT INTO [App].[PriorizacionHistoriales] ([ProyectoGestionId],[FechaEvento],[AccionPriorizacionId],[ValorAnterior],[ValorNuevo],[Motivo],[UsuarioId])
SELECT p.[ProyectoGestionId], '2026-10-01', @AccIncId, NULL, p.[TipoPriorizacion] + N' - CULMINAR LA OBRA', p.[Sustento], @UppId
FROM [App].[Priorizaciones] AS p
WHERE NOT EXISTS (SELECT 1 FROM [App].[PriorizacionHistoriales] AS h WHERE h.[ProyectoGestionId] = p.[ProyectoGestionId]);

-- 9. RIESGOS OECE Y PLANES DE ACCION ([App].[Riesgos], [App].[RiesgoCategorias], [App].[PlanAcciones])
DECLARE @AnaId BIGINT = (SELECT [UsuarioId] FROM [Sec].[Usuarios] WHERE [CodigoExterno] = 'ana');
DECLARE @LuisId BIGINT = (SELECT [UsuarioId] FROM [Sec].[Usuarios] WHERE [CodigoExterno] = 'luis');
DECLARE @RosaId BIGINT = (SELECT [UsuarioId] FROM [Sec].[Usuarios] WHERE [CodigoExterno] = 'rosa');
DECLARE @UmbralId BIGINT = (SELECT TOP (1) [UmbralRiesgoId] FROM [Cfg].[UmbralesRiesgo] WHERE [Codigo] = 'OECE_VIGENTE');
DECLARE @CompGeneralId BIGINT = (SELECT [ComponenteObraId] FROM [Cfg].[ComponentesObra] WHERE [Codigo] = 'GENERAL');
DECLARE @CompRedesId BIGINT = (SELECT [ComponenteObraId] FROM [Cfg].[ComponentesObra] WHERE [Codigo] = 'REDES_DIST');
DECLARE @OrigSegId BIGINT = (SELECT [OrigenRiesgoId] FROM [Cfg].[OrigenesRiesgo] WHERE [Codigo] = 'SEGUIMIENTO_SEMANAL');
DECLARE @ProbAltaId BIGINT = (SELECT [EscalaProbabilidadId] FROM [Cfg].[EscalasProbabilidad] WHERE [Codigo] = 'ALTA');
DECLARE @ProbMuyAltaId BIGINT = (SELECT [EscalaProbabilidadId] FROM [Cfg].[EscalasProbabilidad] WHERE [Codigo] = 'MUY_ALTA');
DECLARE @ImpAltoId BIGINT = (SELECT [EscalaImpactoId] FROM [Cfg].[EscalasImpacto] WHERE [Codigo] = 'ALTO');
DECLARE @ImpMuyAltoId BIGINT = (SELECT [EscalaImpactoId] FROM [Cfg].[EscalasImpacto] WHERE [Codigo] = 'MUY_ALTO');
DECLARE @NivAltaId BIGINT = (SELECT [NivelRiesgoId] FROM [Cfg].[NivelesRiesgo] WHERE [Codigo] = 'ALTA');
DECLARE @NivCritId BIGINT = (SELECT [NivelRiesgoId] FROM [Cfg].[NivelesRiesgo] WHERE [Codigo] = 'CRITICO');
DECLARE @EstTratId BIGINT = (SELECT [EstadoRiesgoId] FROM [Cfg].[EstadosRiesgo] WHERE [Codigo] = 'EN_TRATAMIENTO');
DECLARE @EstratMitId BIGINT = (SELECT [EstrategiaRiesgoId] FROM [Cfg].[EstrategiasRiesgo] WHERE [Codigo] = 'MITIGAR');

IF NOT EXISTS (SELECT 1 FROM [App].[Riesgos] WHERE [Codigo] = 'R-0001')
BEGIN
    DECLARE @Pg101 BIGINT = (SELECT [ProyectoGestionId] FROM [App].[ProyectoGestiones] WHERE [Cui] = '9100101');
    INSERT INTO [App].[Riesgos] ([Codigo],[ProyectoGestionId],[ComponenteObraId],[OrigenRiesgoId],[Mitigable],[Causa],[Evento],[Consecuencia],[EscalaProbabilidadId],[EscalaImpactoId],[PuntajeCalculado],[UmbralRiesgoId],[NivelRiesgoId],[EstadoRiesgoId],[EstrategiaRiesgoId],[ResponsableTexto],[FechaLimite],[EstadoValidacion],[UsuarioIdValidador],[FechaValidacion],[FechaRegistro],[UsuarioIdRegistrador])
    VALUES ('R-0001', @Pg101, @CompRedesId, @OrigSegId, 'S', N'Lluvias intensas tempranas en zona altoandina', N'Retraso en excavación de zanjas de redes de distribución', N'Desfase de 18 días en cronograma de culminación 2026', @ProbAltaId, @ImpAltoId, 0.280, @UmbralId, @NivAltaId, @EstTratId, @EstratMitId, N'Consorcio Huaylla / Residente', '2026-11-30', N'Validado', @LuisId, '2026-11-12', '2026-11-10', @AnaId);

    DECLARE @R1 BIGINT = SCOPE_IDENTITY();
    INSERT INTO [App].[RiesgoCategorias] ([RiesgoId],[CategoriaRiesgoId])
    SELECT @R1, [CategoriaRiesgoId] FROM [Cfg].[CategoriasRiesgo] WHERE [Codigo] = 'CLIMATOLOGICOS';

    INSERT INTO [App].[PlanAcciones] ([RiesgoId],[OrdenVisual],[Descripcion],[ResponsableTexto],[FechaCompromiso],[AvancePct],[EstadoAccion])
    VALUES (@R1, 1, N'Habilitar dos frentes adicionales de excavación y bombas de drenaje', N'Residente de Obra', '2026-11-22', 60, N'En curso');
END

IF NOT EXISTS (SELECT 1 FROM [App].[Riesgos] WHERE [Codigo] = 'R-0002')
BEGIN
    DECLARE @Pg111 BIGINT = (SELECT [ProyectoGestionId] FROM [App].[ProyectoGestiones] WHERE [Cui] = '9100111');
    INSERT INTO [App].[Riesgos] ([Codigo],[ProyectoGestionId],[ComponenteObraId],[OrigenRiesgoId],[Mitigable],[Causa],[Evento],[Consecuencia],[EscalaProbabilidadId],[EscalaImpactoId],[PuntajeCalculado],[UmbralRiesgoId],[NivelRiesgoId],[EstadoRiesgoId],[EstrategiaRiesgoId],[ResponsableTexto],[FechaLimite],[EstadoValidacion],[UsuarioIdValidador],[FechaValidacion],[FechaRegistro],[UsuarioIdRegistrador])
    VALUES ('R-0002', @Pg111, @CompGeneralId, @OrigSegId, 'N', N'Controversia arbitral pendiente con contratista anterior', N'Paralización prolongada sin disponibilidad de saldo de obra', N'Imposibilidad de reiniciar la obra en el ejercicio 2026', @ProbMuyAltaId, @ImpMuyAltoId, 0.720, @UmbralId, @NivCritId, @EstTratId, @EstratMitId, N'UGP Amazonía Rural / OAJ', '2026-11-28', N'Validado', @RosaId, '2026-11-08', '2026-11-05', @RosaId);

    DECLARE @R2 BIGINT = SCOPE_IDENTITY();
    INSERT INTO [App].[RiesgoCategorias] ([RiesgoId],[CategoriaRiesgoId])
    SELECT @R2, [CategoriaRiesgoId] FROM [Cfg].[CategoriasRiesgo] WHERE [Codigo] = 'LEGALES_CONTRAT';

    INSERT INTO [App].[PlanAcciones] ([RiesgoId],[OrdenVisual],[Descripcion],[ResponsableTexto],[FechaCompromiso],[AvancePct],[EstadoAccion])
    VALUES (@R2, 1, N'Emitir informe técnico-legal para resolución y expediente de saldo', N'Coordinación Legal UGP-AR', '2026-11-15', 40, N'En curso');
END

-- 10. COMPROMISOS ([App].[Compromisos] y [App].[CompromisoHistoriales])
IF NOT EXISTS (SELECT 1 FROM [App].[Compromisos] WHERE [Codigo] = 'C-0001')
BEGIN
    DECLARE @Pg101C BIGINT = (SELECT [ProyectoGestionId] FROM [App].[ProyectoGestiones] WHERE [Cui] = '9100101');
    INSERT INTO [App].[Compromisos] ([Codigo],[ProyectoGestionId],[Problema],[Decision],[ResponsableTexto],[FechaCompromiso],[EstadoCompromiso],[FechaRegistro],[UsuarioId])
    VALUES ('C-0001', @Pg101C, N'Déficit de S/ 380,000 para cierre de valorizaciones Q4', N'UPP gestionará nota modificatoria presupuestal antes del 25/11', N'Sub Unidad de Presupuesto UPP', '2026-11-25', N'En curso', '2026-11-12', @UppId);
    DECLARE @C1 BIGINT = SCOPE_IDENTITY();
    INSERT INTO [App].[CompromisoHistoriales] ([CompromisoId],[EstadoAnterior],[EstadoNuevo],[Comentario],[UsuarioId])
    VALUES (@C1, NULL, N'En curso', N'Compromiso acordado en comité de seguimiento semanal', @UppId);
END

COMMIT TRANSACTION;
GO
