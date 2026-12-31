-- 06_Seeds_Iniciales.sql | BD_SIGEPIR
USE [BD_SIGEPIR];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

BEGIN TRY
BEGIN TRANSACTION;

-- 1. TABLAS MAESTRAS NORMALIZADAS ([Cfg].*) — MAYUSCULA SIN ACENTOS (LI-OTI.001)

MERGE [Cfg].[MAE_TiposUnidad] AS tgt
USING (VALUES
    ('OPERATIVA',     N'UNIDAD OPERATIVA'),
    ('PLANIFICACION', N'UNIDAD DE PLANIFICACION Y PRESUPUESTO'),
    ('DIRECCION',     N'DIRECCION EJECUTIVA'),
    ('SUBUNIDAD',     N'SUBUNIDAD ORGANICA')
) AS src([Codigo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion]) VALUES (src.[Codigo],src.[Descripcion]);

MERGE [Cfg].[MAE_EtapasProyecto] AS tgt
USING (VALUES
    ('FICHA_TECNICA',      N'FICHA TECNICA',      10),
    ('EXPEDIENTE_TECNICO', N'EXPEDIENTE TECNICO', 20),
    ('EJECUCION_OBRA',     N'EJECUCION DE OBRA',  30),
    ('DESTRABE',           N'DESTRABE',           40),
    ('CIERRE',             N'CIERRE',             50)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_ModalidadesEjecucion] AS tgt
USING (VALUES
    ('CONTRATA',         N'CONTRATA',               10),
    ('NUCLEO_EJECUTOR',  N'NUCLEO EJECUTOR',        20),
    ('ADMIN_DIRECTA',    N'ADMINISTRACION DIRECTA', 30),
    ('TRANSFERENCIA_GL', N'TRANSFERENCIA GL',       40)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_EstadosProyecto] AS tgt
USING (VALUES
    ('EN_EJECUCION',   N'EN EJECUCION',   10),
    ('EN_ELABORACION', N'EN ELABORACION', 20),
    ('SUSPENDIDA',     N'SUSPENDIDA',     30),
    ('PARALIZADA',     N'PARALIZADA',     40)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_MetasPriorizadas] AS tgt
USING (VALUES
    ('CULMINAR_OBRA',     N'CULMINAR LA OBRA',                     10),
    ('APROBAR_ET',        N'APROBAR EL EXPEDIENTE TECNICO',        20),
    ('APROBAR_FT',        N'APROBAR LA FICHA TECNICA',             30),
    ('CONVOCAR_DESTRABE', N'CONVOCAR EL SALDO DE OBRA (DESTRABE)', 40),
    ('INICIAR_OBRA',      N'INICIAR LA OBRA',                      50)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_CategoriasRiesgo] AS tgt
USING (VALUES
    ('DISENO',             N'DISENO',                   10),
    ('CLIMATOLOGICOS',     N'CLIMATOLOGICOS',           20),
    ('SOCIALES',           N'SOCIALES',                 30),
    ('LEGALES_CONTRAT',    N'LEGALES Y CONTRACTUALES',  40),
    ('CONSTRUCTIVOS',      N'CONSTRUCTIVOS',            50),
    ('LOGISTICOS',         N'LOGISTICOS',               60),
    ('ARQUEOLOGICOS',      N'ARQUEOLOGICOS',            70),
    ('PERMISOS_LICENCIAS', N'PERMISOS Y LICENCIAS',     80),
    ('FINANCIEROS',        N'FINANCIEROS',              90),
    ('GESTION_ORG',        N'GESTION Y ORGANIZACION',  100),
    ('INTERFERENCIAS',     N'INTERFERENCIAS',          110),
    ('POLITICO',           N'POLITICO',                120),
    ('ECONOMICO',          N'ECONOMICO',               130),
    ('AMBIENTAL',          N'AMBIENTAL',               140)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

UPDATE [Cfg].[MAE_CategoriasRiesgo]
SET [Descripcion] = N'DISENO'
WHERE [Codigo] = 'DISENO' AND [Descripcion] <> N'DISENO';

MERGE [Cfg].[MAE_EscalasProbabilidad] AS tgt
USING (VALUES
    ('MUY_ALTA', N'Muy Alta', 0.900, 0.900, 1),
    ('ALTA',     N'Alta',     0.700, 0.700, 2),
    ('MODERADA', N'Moderada', 0.500, 0.500, 3),
    ('BAJA',     N'Baja',     0.300, 0.300, 4),
    ('MUY_BAJA', N'Muy Baja', 0.100, 0.100, 5)
) AS src([Codigo],[Etiqueta],[ValorNumerico],[ValorOeceBase],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Etiqueta],[ValorNumerico],[ValorOeceBase],[OrdenVisual])
    VALUES (src.[Codigo],src.[Etiqueta],src.[ValorNumerico],src.[ValorOeceBase],src.[OrdenVisual]);

MERGE [Cfg].[MAE_EscalasImpacto] AS tgt
USING (VALUES
    ('MUY_BAJO', N'Muy Bajo', 0.050, 0.050, 1),
    ('BAJO',     N'Bajo',     0.100, 0.100, 2),
    ('MODERADO', N'Moderado', 0.200, 0.200, 3),
    ('ALTO',     N'Alto',     0.400, 0.400, 4),
    ('MUY_ALTO', N'Muy Alto', 0.800, 0.800, 5)
) AS src([Codigo],[Etiqueta],[ValorNumerico],[ValorOeceBase],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Etiqueta],[ValorNumerico],[ValorOeceBase],[OrdenVisual])
    VALUES (src.[Codigo],src.[Etiqueta],src.[ValorNumerico],src.[ValorOeceBase],src.[OrdenVisual]);

MERGE [Cfg].[MAE_NivelesRiesgo] AS tgt
USING (VALUES
    ('CRITICO',  N'CRITICO',  10),
    ('ALTA',     N'ALTA',     20),
    ('MODERADA', N'MODERADA', 30),
    ('BAJA',     N'BAJA',     40)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_EstadosRiesgo] AS tgt
USING (VALUES
    ('PROPUESTO',      N'PROPUESTO',      10),
    ('IDENTIFICADO',   N'IDENTIFICADO',   20),
    ('EN_TRATAMIENTO', N'EN TRATAMIENTO', 30),
    ('MATERIALIZADO',  N'MATERIALIZADO',  40),
    ('CERRADO',        N'CERRADO',        50),
    ('RECHAZADO',      N'RECHAZADO',      60)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_EstrategiasRiesgo] AS tgt
USING (VALUES
    ('MITIGAR',    N'MITIGAR',    10),
    ('EVITAR',     N'EVITAR',     20),
    ('TRANSFERIR', N'TRANSFERIR', 30),
    ('ACEPTAR',    N'ACEPTAR',    40)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_ComponentesObra] AS tgt
USING (VALUES
    ('GENERAL',          N'GENERAL',               10),
    ('CAPTACION',        N'CAPTACION',             20),
    ('LINEA_CONDUCCION', N'LINEA DE CONDUCCION',   30),
    ('RESERVORIO',       N'RESERVORIO',            40),
    ('REDES_DIST',       N'REDES DE DISTRIBUCION', 50),
    ('UBS_ALCANT',       N'UBS / ALCANTARILLADO',  60),
    ('PTAR',             N'PTAR',                  70)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_OrigenesRiesgo] AS tgt
USING (VALUES
    ('SEGUIMIENTO_SEMANAL', N'SEGUIMIENTO SEMANAL',           10),
    ('MATRIZ_ET',           N'MATRIZ DEL EXPEDIENTE TECNICO', 20),
    ('VISITA_MONITOREO',    N'VISITA DE MONITOREO',           30),
    ('NOTIFICADO_UPP',      N'NOTIFICADO POR LA UPP',         40)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_TiposEvidencia] AS tgt
USING (VALUES
    ('INFORME_SEMANAL',      N'INFORME SEMANAL',          10),
    ('ACTA',                 N'ACTA',                     20),
    ('OFICIO',               N'OFICIO',                   30),
    ('FOTO_CAMPO',           N'FOTOGRAFIA DE CAMPO',      40),
    ('HOJA_TRAMITE',         N'HOJA DE TRAMITE (HT)',     50),
    ('SUSTENTO_PRIORIZACION',N'SUSTENTO DE PRIORIZACION', 60),
    ('OTRO',                 N'OTRO DOCUMENTO',           70)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_FormatosReporte] AS tgt
USING (VALUES
    ('PDF',           N'PDF',                 10),
    ('DOCX_BORRADOR', N'WORD (BORRADOR)',     20),
    ('XLSX',          N'EXCEL (.XLSX)',       30),
    ('TSV',           N'PORTAPAPELES (TSV)',  40),
    ('CSV',           N'CSV',                 50)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_TiposExportacion] AS tgt
USING (VALUES
    ('AME', N'AYUDA MEMORIA EJECUTIVA',    10),
    ('AMR', N'AYUDA MEMORIA DE RIESGOS',   20),
    ('CAR', N'REPORTE SEMANAL DE CARTERA', 30),
    ('MRZ', N'MATRIZ DE RIESGOS',          40),
    ('MIR', N'CIFRAS PARA EL MIRA',        50)
) AS src([Codigo],[Descripcion],[OrdenVisual])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[OrdenVisual]) VALUES (src.[Codigo],src.[Descripcion],src.[OrdenVisual]);

MERGE [Cfg].[MAE_MecanismosFuente] AS tgt
USING (VALUES
    ('API_REST',            N'API REST INSTITUCIONAL'),
    ('DATOS_ABIERTOS_CKAN', N'DATOS ABIERTOS CKAN'),
    ('ARCHIVO_PERIODICO',   N'ARCHIVO PERIODICO CONTROLADO'),
    ('PIDE',                N'PLATAFORMA DE INTEROPERABILIDAD PIDE'),
    ('CAPTURA_PROPIA',      N'CAPTURA PROPIA EN SISTEMA')
) AS src([Codigo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion]) VALUES (src.[Codigo],src.[Descripcion]);

MERGE [Cfg].[MAE_EstadosLote] AS tgt
USING (VALUES
    ('EN_PROCESO', N'EN PROCESO'),
    ('EXITOSO',    N'EXITOSO'),
    ('PARCIAL',    N'PARCIAL CON OBSERVACIONES'),
    ('FALLIDO',    N'FALLIDO')
) AS src([Codigo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion]) VALUES (src.[Codigo],src.[Descripcion]);

MERGE [Cfg].[MAE_EstadosConciliacion] AS tgt
USING (VALUES
    ('SIN_DISCREPANCIA', N'SIN DISCREPANCIA'),
    ('PENDIENTE',        N'PENDIENTE DE CONCILIACION'),
    ('ACEPTADA',         N'DISCREPANCIA ACEPTADA CON SUSTENTO'),
    ('CORREGIDA',        N'DISCREPANCIA CORREGIDA')
) AS src([Codigo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion]) VALUES (src.[Codigo],src.[Descripcion]);

MERGE [Cfg].[MAE_AccionesPriorizacion] AS tgt
USING (VALUES
    ('INCLUSION',   N'INCLUSION'),
    ('RETIRO',      N'RETIRO'),
    ('CAMBIO_TIPO', N'CAMBIO DE TIPO'),
    ('CAMBIO_META', N'CAMBIO DE META')
) AS src([Codigo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion]) VALUES (src.[Codigo],src.[Descripcion]);

MERGE [Cfg].[MAE_TiposAlerta] AS tgt
USING (VALUES
    ('A01', N'Hito vencido',                               N'Hito no cumplido con fecha programada anterior al corte',                     N'Crítica', 'S'),
    ('A02', N'Hito por vencer',                            N'Hito no cumplido dentro del plazo de anticipacion configurado',             N'Alta',    'S'),
    ('A04', N'Podria no culminar y no tiene riesgos',      N'Proyecto con culminacion No/Duda (no multianual) sin riesgos activos',      N'Crítica', 'S'),
    ('A05', N'Riesgo alto sin plan de accion',             N'Riesgo activo de nivel base ALTA sin acciones de respuesta',                N'Crítica', 'S'),
    ('A06', N'Accion vencida',                             N'Accion de riesgo activo no atendida con fecha compromiso vencida',          N'Alta',    'S'),
    ('A07', N'Accion por vencer',                          N'Accion no atendida dentro del plazo de anticipacion configurado',           N'Media',   'S'),
    ('A08', N'Sin revision semanal de riesgos',            N'Proyecto sin revision semanal de riesgos dentro de los ultimos 7 dias',     N'Media',   'S'),
    ('A09', N'La proyeccion no llega a la meta',           N'Proyecto declara Si culmina en el anio pero proyeccion fisica < 99.5%',     N'Alta',    'S'),
    ('A15', N'Riesgo critico (no mitigable)',              N'Riesgo activo de nivel base ALTA marcado como no mitigable',                N'Crítica', 'S'),
    ('A16', N'Notificacion de la UPP sin respuesta',       N'Riesgo Propuesto por UPP con mas de 3 dias sin aceptar ni rechazar',        N'Alta',    'S'),
    ('A17', N'Riesgo por validar',                         N'Riesgo activo en estado Por validar con mas de 3 dias sin revision',        N'Media',   'S'),
    ('A18', N'Discrepancia de avance fisico entre fuentes',N'Diferencia entre avance oficial SSP y segunda fuente supera umbral (D3)',   N'Alta',    'S')
) AS src([Codigo],[Titulo],[Descripcion],[SeveridadDefecto],[ImplementadaFront])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Titulo],[Descripcion],[SeveridadDefecto],[ImplementadaFront])
    VALUES (src.[Codigo],src.[Titulo],src.[Descripcion],src.[SeveridadDefecto],src.[ImplementadaFront]);

MERGE [Cfg].[GEN_ReglasAlerta] AS tgt
USING (
    SELECT ta.[TipoAlertaId], ta.[SeveridadDefecto] AS [Severidad],
           ta.[Titulo] AS [PlantillaTexto], ta.[Descripcion] AS [PlantillaSituacion]
    FROM [Cfg].[MAE_TiposAlerta] AS ta
) AS src
ON tgt.[TipoAlertaId] = src.[TipoAlertaId]
WHEN NOT MATCHED THEN
    INSERT ([TipoAlertaId],[Severidad],[Habilitada],[ParametrosJson],[PlantillaTexto],[PlantillaSituacion])
    VALUES (src.[TipoAlertaId],src.[Severidad],'S',N'{}',src.[PlantillaTexto],src.[PlantillaSituacion]);

-- 2. SEGURIDAD, UNIDADES ORGANICAS, RBAC, MENUS Y USUARIOS ([Sec].*)

MERGE [Sec].[MAE_UnidadesOrganicas] AS tgt
USING (
    SELECT v.[Codigo], v.[Nombre], v.[Sigla], tu.[TipoUnidadId], v.[EsUnidadConsulta]
    FROM (VALUES
        ('DE',            N'Dirección Ejecutiva',                          N'DE',             'DIRECCION',     'S'),
        ('UPP',           N'Unidad de Planeamiento y Presupuesto',         N'UPP',            'PLANIFICACION', 'N'),
        ('UTP',           N'Unidad Técnica de Proyectos',                  N'UTP',            'OPERATIVA',     'N'),
        ('PIASAR',        N'Programa Integral de Agua y Saneamiento Rural',N'PIASAR',         'OPERATIVA',     'N'),
        ('AMAZONIA_RURAL',N'Programa Amazonía Rural',                      N'AMAZONÍA RURAL', 'OPERATIVA',     'N')
    ) AS v([Codigo],[Nombre],[Sigla],[TipoCod],[EsUnidadConsulta])
    INNER JOIN [Cfg].[MAE_TiposUnidad] AS tu ON tu.[Codigo] = v.[TipoCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Nombre],[Sigla],[TipoUnidadId],[EsUnidadConsulta])
    VALUES (src.[Codigo],src.[Nombre],src.[Sigla],src.[TipoUnidadId],src.[EsUnidadConsulta]);

UPDATE uo
SET [UnidadOrganicaIdPadre] = de.[UnidadOrganicaId]
FROM [Sec].[MAE_UnidadesOrganicas] AS uo
CROSS JOIN (SELECT [UnidadOrganicaId] FROM [Sec].[MAE_UnidadesOrganicas] WHERE [Codigo] = 'DE') AS de
WHERE uo.[Codigo] IN ('UPP','UTP','PIASAR','AMAZONIA_RURAL') AND uo.[UnidadOrganicaIdPadre] IS NULL;

MERGE [Sec].[MAE_UnidadesOrganicas] AS tgt
USING (
    SELECT v.[Codigo], v.[Nombre], v.[Sigla], tu.[TipoUnidadId], p.[UnidadOrganicaId] AS [UnidadOrganicaIdPadre]
    FROM (VALUES
        ('UTP_EJEC',  N'Sub Unidad de Ejecución de Proyectos',   N'SUEP',       'UTP'),
        ('UTP_EST',   N'Sub Unidad de Estudios',                 N'SUE',        'UTP'),
        ('PIASAR_UGP',N'UGP PIASAR',                             N'UGP-PIASAR', 'PIASAR'),
        ('AR_UGP',    N'UGP Amazonía Rural',                     N'UGP-AR',     'AMAZONIA_RURAL'),
        ('UPP_SE',    N'Sub Unidad de Seguimiento y Evaluación', N'SUSE',       'UPP')
    ) AS v([Codigo],[Nombre],[Sigla],[PadreCod])
    INNER JOIN [Cfg].[MAE_TiposUnidad] AS tu ON tu.[Codigo] = 'SUBUNIDAD'
    INNER JOIN [Sec].[MAE_UnidadesOrganicas] AS p ON p.[Codigo] = v.[PadreCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Nombre],[Sigla],[TipoUnidadId],[UnidadOrganicaIdPadre],[EsUnidadConsulta])
    VALUES (src.[Codigo],src.[Nombre],src.[Sigla],src.[TipoUnidadId],src.[UnidadOrganicaIdPadre],'N');

MERGE [Sec].[GEN_PoliticasContrasena] AS tgt
USING (VALUES
    ('ESTANDAR',      N'POLITICA ESTANDAR DE CONTRASENAS PNSR',       10, 'S', 'S', 'S', 90, 5, 15),
    ('ADMINISTRADOR', N'POLITICA REFORZADA PARA ADMINISTRADORES TI',  12, 'S', 'S', 'S', 60, 3, 30)
) AS src([Codigo],[Descripcion],[LongitudMinima],[RequiereMayuscula],[RequiereNumero],[RequiereSimbolo],[CaducidadDias],[MaxIntentosFallidos],[BloqueoMinutos])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Descripcion],[LongitudMinima],[RequiereMayuscula],[RequiereNumero],[RequiereSimbolo],[CaducidadDias],[MaxIntentosFallidos],[BloqueoMinutos])
    VALUES (src.[Codigo],src.[Descripcion],src.[LongitudMinima],src.[RequiereMayuscula],src.[RequiereNumero],src.[RequiereSimbolo],src.[CaducidadDias],src.[MaxIntentosFallidos],src.[BloqueoMinutos]);

MERGE [Sec].[MAE_Roles] AS tgt
USING (
    SELECT v.[Codigo], v.[CodigoFront], v.[Nombre], v.[Descripcion], v.[AlcanceDefecto], pc.[PoliticaContrasenaId]
    FROM (VALUES
        ('REGISTRADOR',          'reg',   N'Especialista de Seguimiento (Registrador)', N'Registra seguimiento semanal, hitos y riesgos de su unidad operativa',        'UNIDAD', 'ESTANDAR'),
        ('COORDINADOR_VALIDADOR','reg',   N'Coordinador Validador de Unidad',           N'Valida u observa riesgos de su UO, concilia avances y exporta borrador Word', 'UNIDAD', 'ESTANDAR'),
        ('ANALISTA_UPP',         'upp',   N'Analista UPP',                              N'Seguimiento transversal, cartera priorizada, notificaciones UPP, MIRA y parámetros','TODO', 'ESTANDAR'),
        ('DIRECCION_EJECUTIVA',  'dir',   N'Dirección Ejecutiva',                       N'Consulta ejecutiva, compromisos de dirección, cartera priorizada y MIRA',     'TODO',   'ESTANDAR'),
        ('ADMINISTRADOR',        'admin', N'Administrador del Sistema',                 N'Gestión de usuarios, roles, permisos, menús, sincronización y auditoría',     'TODO',   'ADMINISTRADOR')
    ) AS v([Codigo],[CodigoFront],[Nombre],[Descripcion],[AlcanceDefecto],[PolCod])
    INNER JOIN [Sec].[GEN_PoliticasContrasena] AS pc ON pc.[Codigo] = v.[PolCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[CodigoFront],[Nombre],[Descripcion],[AlcanceDefecto],[PoliticaContrasenaId])
    VALUES (src.[Codigo],src.[CodigoFront],src.[Nombre],src.[Descripcion],src.[AlcanceDefecto],src.[PoliticaContrasenaId]);

MERGE [Sec].[MAE_Permisos] AS tgt
USING (VALUES
    ('dashboard.ver',                 'dashboard',   N'Ver tablero de inicio y KPIs ejecutivos'),
    ('proyectos.ver',                 'proyectos',   N'Ver listado y ficha 360 de proyectos'),
    ('proyectos.asignar_responsable', 'proyectos',   N'Asignar especialista responsable a un proyecto'),
    ('seguimiento.ver',               'seguimiento', N'Ver bandeja y detalle de registro semanal'),
    ('seguimiento.registrar',         'seguimiento', N'Registrar avance semanal, detalle y cumplimiento de hitos'),
    ('contraste.conciliar',           'proyectos',   N'Conciliar discrepancias de avance físico entre fuentes (D3)'),
    ('priorizados.ver',               'priorizados', N'Ver cartera priorizada e historial'),
    ('priorizados.gestionar',         'priorizados', N'Incluir, cambiar o retirar proyectos de la cartera priorizada'),
    ('riesgos.ver',                   'riesgos',     N'Ver listado, matriz 5x5 y ficha de riesgos'),
    ('riesgos.crear_editar',          'riesgos',     N'Crear y editar riesgos, acciones y evidencias de su UO'),
    ('riesgos.notificar_upp',         'riesgos',     N'Notificar riesgos propuestos desde UPP hacia una UO'),
    ('riesgos.aceptar_rechazar',      'riesgos',     N'Aceptar o rechazar riesgos propuestos por UPP'),
    ('riesgos.validar',               'riesgos',     N'Validar o devolver con observación riesgos de su UO'),
    ('riesgos.revisar_semanal',       'riesgos',     N'Confirmar revisión semanal de riesgos sin cambios'),
    ('alertas.ver',                   'alertas',     N'Ver alertas tempranas y campana de notificaciones'),
    ('compromisos.ver',               'compromisos', N'Ver listado y detalle de compromisos'),
    ('compromisos.crear',             'compromisos', N'Crear nuevos compromisos de dirección o UPP'),
    ('compromisos.editar',            'compromisos', N'Editar compromisos y adjuntar evidencia de cumplimiento'),
    ('reportes.ver',                  'reportes',    N'Ver pantalla de reportes y bitácora de exportaciones'),
    ('reportes.exportar_oficial',     'reportes',    N'Exportar Ayuda Memoria PDF y reportes Excel/TSV de cartera y riesgos'),
    ('reportes.exportar_borrador_word','reportes',   N'Exportar Ayuda Memoria editable en formato Word borrador'),
    ('reportes.exportar_mira',        'reportes',    N'Exportar reporte de Cifras para el MIRA'),
    ('reportes.verificar',            'reportes',    N'Verificar autenticidad de códigos de exportación'),
    ('parametros.ver',                'parametros',  N'Acceder a la pantalla de parámetros del sistema'),
    ('parametros.editar',             'parametros',  N'Modificar escalas P/I, umbrales, anticipaciones y categorías'),
    ('archivos.subir',                'archivos',    N'Subir archivos de evidencia hacia Drive (D7)'),
    ('archivos.descargar',            'archivos',    N'Descargar evidencias almacenadas en Drive'),
    ('sincronizacion.ver',            'integracion', N'Consultar estado y lotes de sincronización externa'),
    ('sincronizacion.ejecutar',       'integracion', N'Disparar sincronización manual o carga controlada de CSV'),
    ('auditoria.ver',                 'auditoria',   N'Consultar historial de eventos de auditoría y accesos'),
    ('admin.usuarios_roles',          'seguridad',   N'Administrar usuarios, roles, permisos y menús')
) AS src([Codigo],[Modulo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Modulo],[Descripcion]) VALUES (src.[Codigo],src.[Modulo],src.[Descripcion]);

MERGE [Sec].[REL_RolPermisos] AS tgt
USING (
    SELECT r.[RolId], p.[PermisoId]
    FROM (VALUES
        ('REGISTRADOR','dashboard.ver'),('REGISTRADOR','proyectos.ver'),('REGISTRADOR','seguimiento.ver'),
        ('REGISTRADOR','seguimiento.registrar'),('REGISTRADOR','priorizados.ver'),('REGISTRADOR','riesgos.ver'),
        ('REGISTRADOR','riesgos.crear_editar'),('REGISTRADOR','riesgos.aceptar_rechazar'),('REGISTRADOR','riesgos.revisar_semanal'),
        ('REGISTRADOR','alertas.ver'),('REGISTRADOR','compromisos.ver'),('REGISTRADOR','compromisos.editar'),
        ('REGISTRADOR','reportes.ver'),('REGISTRADOR','reportes.exportar_oficial'),('REGISTRADOR','reportes.verificar'),
        ('REGISTRADOR','archivos.subir'),('REGISTRADOR','archivos.descargar'),

        ('COORDINADOR_VALIDADOR','dashboard.ver'),('COORDINADOR_VALIDADOR','proyectos.ver'),('COORDINADOR_VALIDADOR','proyectos.asignar_responsable'),
        ('COORDINADOR_VALIDADOR','seguimiento.ver'),('COORDINADOR_VALIDADOR','seguimiento.registrar'),('COORDINADOR_VALIDADOR','contraste.conciliar'),
        ('COORDINADOR_VALIDADOR','priorizados.ver'),('COORDINADOR_VALIDADOR','riesgos.ver'),('COORDINADOR_VALIDADOR','riesgos.crear_editar'),
        ('COORDINADOR_VALIDADOR','riesgos.aceptar_rechazar'),('COORDINADOR_VALIDADOR','riesgos.validar'),('COORDINADOR_VALIDADOR','riesgos.revisar_semanal'),
        ('COORDINADOR_VALIDADOR','alertas.ver'),('COORDINADOR_VALIDADOR','compromisos.ver'),('COORDINADOR_VALIDADOR','compromisos.editar'),
        ('COORDINADOR_VALIDADOR','reportes.ver'),('COORDINADOR_VALIDADOR','reportes.exportar_oficial'),('COORDINADOR_VALIDADOR','reportes.exportar_borrador_word'),
        ('COORDINADOR_VALIDADOR','reportes.verificar'),('COORDINADOR_VALIDADOR','archivos.subir'),('COORDINADOR_VALIDADOR','archivos.descargar'),

        ('ANALISTA_UPP','dashboard.ver'),('ANALISTA_UPP','proyectos.ver'),('ANALISTA_UPP','proyectos.asignar_responsable'),
        ('ANALISTA_UPP','seguimiento.ver'),('ANALISTA_UPP','contraste.conciliar'),('ANALISTA_UPP','priorizados.ver'),
        ('ANALISTA_UPP','priorizados.gestionar'),('ANALISTA_UPP','riesgos.ver'),('ANALISTA_UPP','riesgos.notificar_upp'),
        ('ANALISTA_UPP','alertas.ver'),('ANALISTA_UPP','compromisos.ver'),('ANALISTA_UPP','compromisos.crear'),
        ('ANALISTA_UPP','compromisos.editar'),('ANALISTA_UPP','reportes.ver'),('ANALISTA_UPP','reportes.exportar_oficial'),
        ('ANALISTA_UPP','reportes.exportar_borrador_word'),('ANALISTA_UPP','reportes.exportar_mira'),('ANALISTA_UPP','reportes.verificar'),
        ('ANALISTA_UPP','parametros.ver'),('ANALISTA_UPP','parametros.editar'),('ANALISTA_UPP','archivos.subir'),
        ('ANALISTA_UPP','archivos.descargar'),('ANALISTA_UPP','sincronizacion.ver'),('ANALISTA_UPP','sincronizacion.ejecutar'),
        ('ANALISTA_UPP','auditoria.ver'),

        ('DIRECCION_EJECUTIVA','dashboard.ver'),('DIRECCION_EJECUTIVA','proyectos.ver'),('DIRECCION_EJECUTIVA','seguimiento.ver'),
        ('DIRECCION_EJECUTIVA','priorizados.ver'),('DIRECCION_EJECUTIVA','priorizados.gestionar'),('DIRECCION_EJECUTIVA','riesgos.ver'),
        ('DIRECCION_EJECUTIVA','alertas.ver'),('DIRECCION_EJECUTIVA','compromisos.ver'),('DIRECCION_EJECUTIVA','compromisos.crear'),
        ('DIRECCION_EJECUTIVA','compromisos.editar'),('DIRECCION_EJECUTIVA','reportes.ver'),('DIRECCION_EJECUTIVA','reportes.exportar_oficial'),
        ('DIRECCION_EJECUTIVA','reportes.exportar_mira'),('DIRECCION_EJECUTIVA','reportes.verificar'),('DIRECCION_EJECUTIVA','archivos.descargar'),

        ('ADMINISTRADOR','dashboard.ver'),('ADMINISTRADOR','proyectos.ver'),('ADMINISTRADOR','proyectos.asignar_responsable'),
        ('ADMINISTRADOR','seguimiento.ver'),('ADMINISTRADOR','seguimiento.registrar'),('ADMINISTRADOR','priorizados.ver'),
        ('ADMINISTRADOR','priorizados.gestionar'),('ADMINISTRADOR','riesgos.ver'),('ADMINISTRADOR','riesgos.crear_editar'),
        ('ADMINISTRADOR','riesgos.aceptar_rechazar'),('ADMINISTRADOR','riesgos.validar'),('ADMINISTRADOR','riesgos.revisar_semanal'),
        ('ADMINISTRADOR','alertas.ver'),('ADMINISTRADOR','compromisos.ver'),('ADMINISTRADOR','compromisos.crear'),
        ('ADMINISTRADOR','compromisos.editar'),('ADMINISTRADOR','reportes.ver'),
        ('ADMINISTRADOR','reportes.exportar_oficial'),('ADMINISTRADOR','reportes.verificar'),('ADMINISTRADOR','parametros.ver'),
        ('ADMINISTRADOR','parametros.editar'),('ADMINISTRADOR','archivos.subir'),('ADMINISTRADOR','archivos.descargar'),
        ('ADMINISTRADOR','sincronizacion.ver'),('ADMINISTRADOR','sincronizacion.ejecutar'),('ADMINISTRADOR','auditoria.ver'),
        ('ADMINISTRADOR','admin.usuarios_roles')
    ) AS v([RolCod],[PermCod])
    INNER JOIN [Sec].[MAE_Roles] AS r ON r.[Codigo] = v.[RolCod]
    INNER JOIN [Sec].[MAE_Permisos] AS p ON p.[Codigo] = v.[PermCod]
) AS src
ON tgt.[RolId] = src.[RolId] AND tgt.[PermisoId] = src.[PermisoId]
WHEN NOT MATCHED THEN
    INSERT ([RolId],[PermisoId]) VALUES (src.[RolId],src.[PermisoId]);

MERGE [Sec].[MAE_Menus] AS tgt
USING (
    SELECT v.[Codigo], v.[Seccion], v.[Etiqueta], v.[Ruta], v.[Icono], v.[ClaseIcono], v.[TipoBadge], p.[PermisoId], v.[OrdenVisual]
    FROM (VALUES
        ('menu_inicio',      N'SEGUIMIENTO', N'Inicio',             '/seguimiento/dashboard',      'home',            NULL,                 NULL,      'dashboard.ver',   10),
        ('menu_proyectos',   N'SEGUIMIENTO', N'Proyectos',          '/seguimiento/cartera',        'drop',            NULL,                 NULL,      'proyectos.ver',   20),
        ('menu_seguimiento', N'SEGUIMIENTO', N'Registro semanal',   '/seguimiento/avance-semanal', 'check-square',    NULL,                 'seg',     'seguimiento.ver', 30),
        ('menu_priorizados', N'SEGUIMIENTO', N'Compromisos ante el VMCS', '/seguimiento/vmcs', 'star', 'text-risk-mid-text', NULL, 'priorizados.ver', 40),
        ('menu_riesgos',     N'GESTIÓN',     N'Riesgos',            '/seguimiento/riesgos',        'alert-triangle',  NULL,                 NULL,      'riesgos.ver',     50),
        ('menu_alertas',     N'GESTIÓN',     N'Alertas',            '/seguimiento/alertas',        'bell',            NULL,                 'alertas', 'alertas.ver',     60),
        ('menu_compromisos', N'GESTIÓN',     N'Compromisos',        '/seguimiento/compromisos',    'clipboard-check', NULL,                 NULL,      'compromisos.ver', 70),
        ('menu_reportes',    N'INFORMACIÓN', N'Reportes',           '/seguimiento/reportes',       'file-text',       NULL,                 NULL,      'reportes.ver',    80),
        ('menu_parametros',  N'INFORMACIÓN', N'Parámetros',         '/seguimiento/parametros',     'sliders',         NULL,                 NULL,      'parametros.ver',  90)
    ) AS v([Codigo],[Seccion],[Etiqueta],[Ruta],[Icono],[ClaseIcono],[TipoBadge],[PermCod],[OrdenVisual])
    INNER JOIN [Sec].[MAE_Permisos] AS p ON p.[Codigo] = v.[PermCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Seccion],[Etiqueta],[Ruta],[Icono],[ClaseIcono],[TipoBadge],[PermisoId],[OrdenVisual],[VisibleDefecto])
    VALUES (src.[Codigo],src.[Seccion],src.[Etiqueta],src.[Ruta],src.[Icono],src.[ClaseIcono],src.[TipoBadge],src.[PermisoId],src.[OrdenVisual],'S');

MERGE [Sec].[MAE_Usuarios] AS tgt
USING (
    SELECT v.[CodigoExterno], v.[Correo], v.[NombreCompleto], v.[Cargo], uo.[UnidadOrganicaId], v.[Subunidad], v.[EsValidador], v.[OcultoSelector]
    FROM (VALUES
        ('admin', N'admin.sigepir@vivienda.gob.pe', N'Administrador TI', N'Administrador del Sistema', 'UPP', N'Oficina de Tecnologías de Información', 'N', 'S')
    ) AS v([CodigoExterno],[Correo],[NombreCompleto],[Cargo],[UoCod],[Subunidad],[EsValidador],[OcultoSelector])
    INNER JOIN [Sec].[MAE_UnidadesOrganicas] AS uo ON uo.[Codigo] = v.[UoCod]
) AS src
ON tgt.[Correo] = src.[Correo]
WHEN NOT MATCHED THEN
    INSERT ([CodigoExterno],[Correo],[NombreCompleto],[Cargo],[UnidadOrganicaId],[Subunidad],[EsValidador],[OcultoSelector],[HashContrasena])
    VALUES (src.[CodigoExterno],src.[Correo],src.[NombreCompleto],src.[Cargo],src.[UnidadOrganicaId],src.[Subunidad],src.[EsValidador],src.[OcultoSelector],NULL);

MERGE [Sec].[REL_UsuarioRoles] AS tgt
USING (
    SELECT u.[UsuarioId], r.[RolId]
    FROM [Sec].[MAE_Usuarios] AS u
    INNER JOIN [Sec].[MAE_Roles] AS r ON r.[Codigo] = 'ADMINISTRADOR'
    WHERE u.[Correo] = N'admin.sigepir@vivienda.gob.pe'
) AS src
ON tgt.[UsuarioId] = src.[UsuarioId] AND tgt.[RolId] = src.[RolId]
WHEN NOT MATCHED THEN
    INSERT ([UsuarioId],[RolId]) VALUES (src.[UsuarioId],src.[RolId]);

MERGE [Sec].[REL_UsuarioUnidades] AS tgt
USING (
    SELECT u.[UsuarioId], u.[UnidadOrganicaId], 'TODO' AS [Alcance], 'N' AS [PuedeValidar]
    FROM [Sec].[MAE_Usuarios] AS u
    WHERE u.[Correo] = N'admin.sigepir@vivienda.gob.pe'
) AS src
ON tgt.[UsuarioId] = src.[UsuarioId] AND tgt.[UnidadOrganicaId] = src.[UnidadOrganicaId]
WHEN NOT MATCHED THEN
    INSERT ([UsuarioId],[UnidadOrganicaId],[Alcance],[PuedeValidar])
    VALUES (src.[UsuarioId],src.[UnidadOrganicaId],src.[Alcance],src.[PuedeValidar]);

-- 3. UMBRALES OECE, ANTICIPACIONES, PARAMETROS Y FUENTES ([Cfg].*, [Ext].*)

MERGE [Cfg].[GEN_UmbralesRiesgo] AS tgt
USING (VALUES ('OECE_VIGENTE', 0.050, 0.180)) AS src([Codigo],[CorteBajaMax],[CorteAltaMin])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[CorteBajaMax],[CorteAltaMin]) VALUES (src.[Codigo],src.[CorteBajaMax],src.[CorteAltaMin]);

MERGE [Cfg].[GEN_AnticipacionesAlerta] AS tgt
USING (
    SELECT uo.[UnidadOrganicaId], v.[DiasHito], v.[DiasAccion]
    FROM (VALUES
        ('UTP',            15,  5),
        ('PIASAR',         15,  5),
        ('AMAZONIA_RURAL', 30, 15)
    ) AS v([UoCod],[DiasHito],[DiasAccion])
    INNER JOIN [Sec].[MAE_UnidadesOrganicas] AS uo ON uo.[Codigo] = v.[UoCod]
) AS src
ON tgt.[UnidadOrganicaId] = src.[UnidadOrganicaId] AND tgt.[ProyectoGestionId] IS NULL AND tgt.[Eliminado] = 'N'
WHEN NOT MATCHED THEN
    INSERT ([UnidadOrganicaId],[DiasHito],[DiasAccion]) VALUES (src.[UnidadOrganicaId],src.[DiasHito],src.[DiasAccion]);

MERGE [Cfg].[GEN_Parametros] AS tgt
USING (VALUES
    ('sistema.fecha_corte',                            CONVERT(NVARCHAR(10), CAST(SYSDATETIMEOFFSET() AS DATE), 23), 'DATE',    'GLOBAL', N'Fecha de corte efectiva del sistema (actualizada por ultimo lote exitoso)'),
    ('sistema.anio_fiscal_vigente',                    CAST(YEAR(SYSDATETIMEOFFSET()) AS NVARCHAR(10)),              'INTEGER', 'GLOBAL', N'Anio fiscal vigente para proyecciones al 31/12'),
    ('institucion.ministerio',                         N'Ministerio de Vivienda, Construcción y Saneamiento',        'STRING',  'GLOBAL', N'Nombre oficial del ministerio'),
    ('institucion.programa',                           N'Programa Nacional de Saneamiento Rural',                    'STRING',  'GLOBAL', N'Nombre oficial del programa'),
    ('institucion.direccion',                          N'Av. República de Panamá 3650, San Isidro · Lima, Perú',     'STRING',  'GLOBAL', N'Direccion institucional para pie de pagina'),
    ('institucion.telefono',                           N'(01) 211-7930',                                             'STRING',  'GLOBAL', N'Central telefonica institucional'),
    ('proyeccion.umbral_llega_fisico_pct',             N'99.5',                                                      'DECIMAL', 'MODULO', N'Porcentaje minimo proyectado al 31/12 para considerar que llega a meta'),
    ('proyeccion.umbral_atraso_pp',                    N'10.0',                                                      'DECIMAL', 'MODULO', N'Desviacion en puntos porcentuales para clasificar proyecto atrasado'),
    ('proyeccion.meta_ejecucion_pct',                  N'90.0',                                                      'DECIMAL', 'MODULO', N'Meta anual de ejecucion presupuestal (%)'),
    ('proyeccion.alerta_ejecucion_pct',                N'80.0',                                                      'DECIMAL', 'MODULO', N'Umbral minimo de ejecucion proyectada antes de alerta roja (%)'),
    ('dashboard.semaforo_uo_ejecucion_verde_pct',      N'70.0',                                                      'DECIMAL', 'MODULO', N'Umbral verde en barra de ejecucion por unidad operativa (%)'),
    ('curva_s.semaforo_ok_min',                        N'1.0',                                                       'DECIMAL', 'MODULO', N'Umbral verde para indices CPI y SPI'),
    ('curva_s.semaforo_mid_min',                       N'0.9',                                                       'DECIMAL', 'MODULO', N'Umbral ambar para indices CPI y SPI'),
    ('alerta.a02.dias_severidad_alta',                 N'5',                                                         'INTEGER', 'MODULO', N'Dias o menos para elevar alerta A02 de Media a Alta'),
    ('alerta.anticipacion_fallback_dias',              N'15',                                                        'INTEGER', 'MODULO', N'Anticipacion por defecto si una UO no tiene configuracion'),
    ('alerta.a08.dias_sin_revision',                   N'7',                                                         'INTEGER', 'MODULO', N'Dias maximos sin revision semanal de riesgos (A08)'),
    ('alerta.a16.dias_sin_respuesta_upp',              N'3',                                                         'INTEGER', 'MODULO', N'Dias maximos sin responder notificacion UPP (A16)'),
    ('alerta.a17.dias_por_validar',                    N'3',                                                         'INTEGER', 'MODULO', N'Dias maximos de riesgo en estado Por validar (A17)'),
    ('seguimiento.dias_al_dia',                        N'7',                                                         'INTEGER', 'MODULO', N'Ventana en dias para considerar el seguimiento semanal al dia'),
    ('contrato.dias_alerta_vencimiento',               N'30',                                                        'INTEGER', 'MODULO', N'Dias previos para badge de vencimiento contractual'),
    ('contrato.dias_alerta_carta_fianza',              N'30',                                                        'INTEGER', 'MODULO', N'Dias previos para badge de vencimiento de carta fianza'),
    ('contraste.avance_fisico.umbral_discrepancia_pp', N'5.0',                                                       'DECIMAL', 'MODULO', N'Diferencia en pp entre SSP y segunda fuente que dispara alerta A18 (D3)'),
    ('ayuda_memoria.kri_desviacion_pp',                N'5.0',                                                       'DECIMAL', 'MODULO', N'Desviacion fisica para alerta KRI en Ayuda Memoria de Riesgos'),
    ('ayuda_memoria.escalamiento_accion_dias',         N'5',                                                         'INTEGER', 'MODULO', N'Dias vencidos de accion para escalar a Direccion Ejecutiva'),
    ('ayuda_memoria.revision_moderado_dias',           N'14',                                                        'INTEGER', 'MODULO', N'Frecuencia sugerida de revision para riesgos moderados (dias)'),
    ('ayuda_memoria.revision_bajo_dias',               N'30',                                                        'INTEGER', 'MODULO', N'Frecuencia sugerida de revision para riesgos bajos (dias)'),
    ('archivos.tamano_max_mb',                         N'5',                                                         'INTEGER', 'GLOBAL', N'Tamano maximo permitido por archivo de evidencia (MB) - D7'),
    ('archivos.mime_permitidos',                       N'["application/pdf","image/jpeg","image/png","application/vnd.openxmlformats-officedocument.wordprocessingml.document","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"]', 'JSON', 'GLOBAL', N'Lista blanca de tipos MIME permitidos para evidencias (D7)'),
    ('auditoria.retencion_anios',                      N'5',                                                         'INTEGER', 'GLOBAL', N'Plazo de retencion en linea para auditoria y exportaciones (anios) - D6'),
    ('evidencias.retencion_anios',                     N'7',                                                         'INTEGER', 'GLOBAL', N'Plazo de retencion para evidencias documentales (anios) - D6/D7'),
    ('parametros.opciones_dias_anticipacion',          N'[5, 15, 30]',                                               'JSON',    'MODULO', N'Opciones de dias en selector de anticipacion de alertas')
) AS src([Clave],[Valor],[TipoValor],[Ambito],[Descripcion])
ON tgt.[Clave] = src.[Clave]
WHEN NOT MATCHED THEN
    INSERT ([Clave],[Valor],[TipoValor],[Ambito],[Descripcion])
    VALUES (src.[Clave],src.[Valor],src.[TipoValor],src.[Ambito],src.[Descripcion]);

MERGE [Ext].[MAE_Fuentes] AS tgt
USING (
    SELECT v.[Codigo], v.[Nombre], v.[EntidadEmisora], mf.[MecanismoFuenteId], v.[UrlReferencia], v.[PrioridadGeneral]
    FROM (VALUES
        ('SSP',          N'Sistema de Seguimiento de Proyectos',      N'MVCS / PNSR',            'API_REST',            'https://monitoreo.vivienda.gob.pe/api/v1',          1),
        ('SSI_MEF',      N'Sistema de Seguimiento de Inversiones MEF',N'Ministerio de Economía', 'API_REST',            'https://ofi5.mef.gob.pe/invierteWS/',               2),
        ('INVIERTE_PE',  N'Banco de Inversiones / Formato 12-B (MEF)',N'Ministerio de Economía', 'API_REST',            'https://ofi5.mef.gob.pe/invierteWS/Ssi/',           3),
        ('SEACE_OECE',   N'Portal de Contrataciones Abiertas (OCDS)', N'OECE',                   'API_REST',            'https://contratacionesabiertas.oece.gob.pe/api/v1', 4),
        ('PNSR_CAPTURA', N'Captura Semanal y Gestión Propia SIGEPIR', N'PNSR',                   'CAPTURA_PROPIA',      NULL,                                                5),
        ('SIAF_OGEI',    N'SIAF — Vistas SQL OGEI (UE 1443)',         N'OGEI / MVCS',            'API_REST',            'sql://ogei/vw_SIGEPIR_SIAF_Presupuesto',            6),
        ('SIGA_OGEI',    N'SIGA — Vistas SQL OGEI (UE 1443)',         N'OGEI / MVCS',            'API_REST',            'sql://ogei/vw_SIGEPIR_SIGA_ContratosProcesos',      7)
    ) AS v([Codigo],[Nombre],[EntidadEmisora],[MecCod],[UrlReferencia],[PrioridadGeneral])
    INNER JOIN [Cfg].[MAE_MecanismosFuente] AS mf ON mf.[Codigo] = v.[MecCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN MATCHED AND ISNULL(tgt.[UrlReferencia], N'') <> ISNULL(src.[UrlReferencia], N'') THEN
    UPDATE SET [UrlReferencia] = src.[UrlReferencia], [MecanismoFuenteId] = src.[MecanismoFuenteId]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Nombre],[EntidadEmisora],[MecanismoFuenteId],[UrlReferencia],[PrioridadGeneral])
    VALUES (src.[Codigo],src.[Nombre],src.[EntidadEmisora],src.[MecanismoFuenteId],src.[UrlReferencia],src.[PrioridadGeneral]);


-- 4. PLANTILLAS VIGENTES DE AYUDA MEMORIA ([Cfg].[GEN_PlantillasDocumento])
MERGE [Cfg].[GEN_PlantillasDocumento] AS tgt
USING (VALUES
    ('AME', N'Plantilla Ayuda Memoria Ejecutiva PNSR',   1, N'{"secciones":["resumen","avance","presupuesto","hitos","riesgos"]}', 'S'),
    ('AMR', N'Plantilla Ayuda Memoria de Riesgos PNSR',  1, N'{"secciones":["resumen","matriz","riesgos_criticos","plan_accion"]}', 'S')
) AS src([Codigo],[Nombre],[VersionDocumento],[EstructuraJson],[EsVigente])
ON tgt.[Codigo] = src.[Codigo] AND tgt.[VersionDocumento] = src.[VersionDocumento]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Nombre],[VersionDocumento],[EstructuraJson],[EsVigente])
    VALUES (src.[Codigo],src.[Nombre],src.[VersionDocumento],src.[EstructuraJson],src.[EsVigente]);

-- 5. ROLES V12, PERMISOS ADMIN/CORTES, MENU ADMIN Y CALENDARIO DE CORTES
MERGE [Sec].[MAE_Roles] AS tgt
USING (
    SELECT v.[Codigo], v.[CodigoFront], v.[Nombre], v.[Descripcion], v.[AlcanceDefecto], pc.[PoliticaContrasenaId]
    FROM (VALUES
        ('JEFE_UNIDAD', 'jefe', N'JEFE DE UNIDAD',   N'Supervisa alertas, atrasos, planes de accion y reportes de su unidad operativa', 'UNIDAD', 'ESTANDAR'),
        ('CONSULTA',    'con',  N'USUARIO CONSULTA', N'Acceso de solo lectura a los proyectos de su alcance sin descargas',               'TODO',   'ESTANDAR')
    ) AS v([Codigo],[CodigoFront],[Nombre],[Descripcion],[AlcanceDefecto],[PolCod])
    INNER JOIN [Sec].[GEN_PoliticasContrasena] AS pc ON pc.[Codigo] = v.[PolCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[CodigoFront],[Nombre],[Descripcion],[AlcanceDefecto],[PoliticaContrasenaId])
    VALUES (src.[Codigo],src.[CodigoFront],src.[Nombre],src.[Descripcion],src.[AlcanceDefecto],src.[PoliticaContrasenaId]);

MERGE [Sec].[MAE_Permisos] AS tgt
USING (VALUES
    ('admin.usuarios.ver',           N'ADMIN',       N'Ver bandeja de usuarios y perfiles'),
    ('admin.usuarios.gestionar',     N'ADMIN',       N'Crear, editar, delegar unidades y desactivar usuarios'),
    ('admin.auditoria.ver',          N'ADMIN',       N'Consultar y exportar bitacora de auditoria'),
    ('cortes.configurar',            N'PARAMETROS',  N'Configurar calendario de cortes semanales y mensuales'),
    ('proyeccion.mensual.registrar', N'SEGUIMIENTO', N'Registrar proyeccion mensual de avance fisico y devengado'),
    ('cartas_fianza.editar',         N'SEGUIMIENTO', N'Actualizar fechas de vencimiento de cartas fianza')
) AS src([Codigo],[Modulo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Modulo],[Descripcion]) VALUES (src.[Codigo],src.[Modulo],src.[Descripcion]);

MERGE [Sec].[REL_RolPermisos] AS tgt
USING (
    SELECT r.[RolId], p.[PermisoId]
    FROM (VALUES
        ('ADMINISTRADOR',         'admin.usuarios.ver'),
        ('ADMINISTRADOR',         'admin.usuarios.gestionar'),
        ('ADMINISTRADOR',         'admin.auditoria.ver'),
        ('ADMINISTRADOR',         'cortes.configurar'),
        ('ADMINISTRADOR',         'reportes.exportar_borrador_word'),
        ('ANALISTA_UPP',          'admin.usuarios.ver'),
        ('ANALISTA_UPP',          'admin.auditoria.ver'),
        ('ANALISTA_UPP',          'cortes.configurar'),
        ('REGISTRADOR',           'proyeccion.mensual.registrar'),
        ('REGISTRADOR',           'cartas_fianza.editar'),
        ('COORDINADOR_VALIDADOR', 'proyeccion.mensual.registrar'),
        ('COORDINADOR_VALIDADOR', 'cartas_fianza.editar')
    ) AS v([RCod],[PCod])
    INNER JOIN [Sec].[MAE_Roles] AS r ON r.[Codigo] = v.[RCod]
    INNER JOIN [Sec].[MAE_Permisos] AS p ON p.[Codigo] = v.[PCod]
) AS src
ON tgt.[RolId] = src.[RolId] AND tgt.[PermisoId] = src.[PermisoId]
WHEN NOT MATCHED THEN
    INSERT ([RolId],[PermisoId]) VALUES (src.[RolId],src.[PermisoId]);

MERGE [Sec].[MAE_Menus] AS tgt
USING (
    SELECT v.[Codigo], v.[Seccion], v.[Etiqueta], v.[Ruta], v.[Icono], p.[PermisoId], v.[OrdenVisual]
    FROM (VALUES
        ('menu_admin', N'ADMINISTRACIÓN', N'Administración', '/seguimiento/admin', 'people', 'admin.usuarios.ver', 100)
    ) AS v([Codigo],[Seccion],[Etiqueta],[Ruta],[Icono],[PermCod],[OrdenVisual])
    INNER JOIN [Sec].[MAE_Permisos] AS p ON p.[Codigo] = v.[PermCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Seccion],[Etiqueta],[Ruta],[Icono],[PermisoId],[OrdenVisual],[VisibleDefecto])
    VALUES (src.[Codigo],src.[Seccion],src.[Etiqueta],src.[Ruta],src.[Icono],src.[PermisoId],src.[OrdenVisual],'S');

MERGE [Cfg].[GEN_Parametros] AS tgt
USING (VALUES
    ('proyeccion.umbral_obra_atrasada_pct', N'80.0', 'DECIMAL', 'MODULO', N'Porcentaje minimo de avance real respecto al programado (D.S. 009-2025-EF art. 207.1)')
) AS src([Clave],[Valor],[TipoValor],[Ambito],[Descripcion])
ON tgt.[Clave] = src.[Clave]
WHEN NOT MATCHED THEN
    INSERT ([Clave],[Valor],[TipoValor],[Ambito],[Descripcion])
    VALUES (src.[Clave],src.[Valor],src.[TipoValor],src.[Ambito],src.[Descripcion]);

IF OBJECT_ID(N'[Cfg].[GEN_CalendarioCortes]', N'U') IS NOT NULL
BEGIN
    MERGE [Cfg].[GEN_CalendarioCortes] AS tgt
    USING (VALUES ('CALENDARIO_VIGENTE', 3, '08:00', 4, '18:00', 2, '18:00', N'["2026-12-08","2026-12-09","2026-12-25","2027-01-01"]'))
        AS src([Codigo],[DiaAperturaSemanal],[HoraAperturaSemanal],[DiaCierreSemanal],[HoraCierreSemanal],[DiasAntesCierreMes],[HoraCierreMensual],[FeriadosJson])
    ON tgt.[Codigo] = src.[Codigo]
    WHEN NOT MATCHED THEN
        INSERT ([Codigo],[DiaAperturaSemanal],[HoraAperturaSemanal],[DiaCierreSemanal],[HoraCierreSemanal],[DiasAntesCierreMes],[HoraCierreMensual],[FeriadosJson])
        VALUES (src.[Codigo],src.[DiaAperturaSemanal],src.[HoraAperturaSemanal],src.[DiaCierreSemanal],src.[HoraCierreSemanal],src.[DiasAntesCierreMes],src.[HoraCierreMensual],src.[FeriadosJson]);
END;

-- 6. RBAC, MENUS Y PARAMETROS SIGEPIR v25 (CONSOLIDADOS PARA MIGRACION DESDE CERO)
MERGE [Sec].[MAE_Permisos] AS tgt
USING (VALUES
    ('seguimiento.validar',   N'SEGUIMIENTO', N'Validar u observar el registro semanal de avance'),
    ('equipo.ver',            N'EQUIPO',      N'Ver bandeja de equipo y asignaciones de proyectos'),
    ('equipo.asignar',        N'EQUIPO',      N'Asignar responsables, validadores y subunidades a proyectos'),
    ('equipo.cambiar_perfil', N'EQUIPO',      N'Cambiar perfil operativo (coordinador/validador/subunidad) en equipo'),
    ('destrabe.ver',          N'DESTRABE',    N'Ver bandeja y ficha de obras paralizadas / destrabe'),
    ('destrabe.gestionar',    N'DESTRABE',    N'Crear, editar, retirar fichas de destrabe y cargar Excel VMCS')
) AS src([Codigo],[Modulo],[Descripcion])
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Modulo],[Descripcion]) VALUES (src.[Codigo],src.[Modulo],src.[Descripcion]);

MERGE [Sec].[REL_RolPermisos] AS tgt
USING (
    SELECT r.[RolId], p.[PermisoId]
    FROM (VALUES
        ('ADMINISTRADOR',         'seguimiento.validar'),
        ('ADMINISTRADOR',         'equipo.ver'),
        ('ADMINISTRADOR',         'equipo.asignar'),
        ('ADMINISTRADOR',         'equipo.cambiar_perfil'),
        ('ADMINISTRADOR',         'destrabe.ver'),
        ('ADMINISTRADOR',         'destrabe.gestionar'),
        ('ANALISTA_UPP',          'seguimiento.validar'),
        ('ANALISTA_UPP',          'equipo.ver'),
        ('ANALISTA_UPP',          'destrabe.ver'),
        ('ANALISTA_UPP',          'destrabe.gestionar'),
        ('DIRECCION_EJECUTIVA',   'equipo.ver'),
        ('DIRECCION_EJECUTIVA',   'destrabe.ver'),
        ('JEFE_UNIDAD',           'dashboard.ver'),
        ('JEFE_UNIDAD',           'proyectos.ver'),
        ('JEFE_UNIDAD',           'proyectos.asignar_responsable'),
        ('JEFE_UNIDAD',           'seguimiento.ver'),
        ('JEFE_UNIDAD',           'seguimiento.validar'),
        ('JEFE_UNIDAD',           'priorizados.ver'),
        ('JEFE_UNIDAD',           'riesgos.ver'),
        ('JEFE_UNIDAD',           'riesgos.crear_editar'),
        ('JEFE_UNIDAD',           'riesgos.validar'),
        ('JEFE_UNIDAD',           'riesgos.revisar_semanal'),
        ('JEFE_UNIDAD',           'alertas.ver'),
        ('JEFE_UNIDAD',           'compromisos.ver'),
        ('JEFE_UNIDAD',           'compromisos.crear'),
        ('JEFE_UNIDAD',           'compromisos.editar'),
        ('JEFE_UNIDAD',           'reportes.ver'),
        ('JEFE_UNIDAD',           'reportes.exportar_oficial'),
        ('JEFE_UNIDAD',           'reportes.exportar_borrador_word'),
        ('JEFE_UNIDAD',           'archivos.subir'),
        ('JEFE_UNIDAD',           'archivos.descargar'),
        ('JEFE_UNIDAD',           'equipo.ver'),
        ('JEFE_UNIDAD',           'equipo.asignar'),
        ('JEFE_UNIDAD',           'equipo.cambiar_perfil'),
        ('JEFE_UNIDAD',           'destrabe.ver'),
        ('JEFE_UNIDAD',           'destrabe.gestionar'),
        ('COORDINADOR_VALIDADOR', 'seguimiento.validar'),
        ('COORDINADOR_VALIDADOR', 'equipo.ver'),
        ('COORDINADOR_VALIDADOR', 'equipo.asignar'),
        ('COORDINADOR_VALIDADOR', 'destrabe.ver'),
        ('COORDINADOR_VALIDADOR', 'destrabe.gestionar'),
        ('REGISTRADOR',           'destrabe.ver'),
        ('CONSULTA',              'dashboard.ver'),
        ('CONSULTA',              'proyectos.ver'),
        ('CONSULTA',              'seguimiento.ver'),
        ('CONSULTA',              'priorizados.ver'),
        ('CONSULTA',              'riesgos.ver'),
        ('CONSULTA',              'alertas.ver'),
        ('CONSULTA',              'compromisos.ver'),
        ('CONSULTA',              'reportes.ver'),
        ('CONSULTA',              'destrabe.ver')
    ) AS v([RCod],[PCod])
    INNER JOIN [Sec].[MAE_Roles] AS r ON r.[Codigo] = v.[RCod]
    INNER JOIN [Sec].[MAE_Permisos] AS p ON p.[Codigo] = v.[PCod]
) AS src
ON tgt.[RolId] = src.[RolId] AND tgt.[PermisoId] = src.[PermisoId]
WHEN NOT MATCHED THEN
    INSERT ([RolId],[PermisoId]) VALUES (src.[RolId],src.[PermisoId]);

MERGE [Sec].[MAE_Menus] AS tgt
USING (
    SELECT v.[Codigo], v.[Seccion], v.[Etiqueta], v.[Ruta], v.[Icono], v.[TipoBadge], p.[PermisoId], v.[OrdenVisual]
    FROM (VALUES
        ('MNU_VALIDAR',  N'SEGUIMIENTO', N'Validar avance',    '/seguimiento/validar',  'shield-check', 'validar', 'seguimiento.validar', 35),
        ('MNU_EQUIPO',   N'GESTIÓN',     N'Equipo',            '/seguimiento/equipo',   'people',       'equipo',  'equipo.ver',          45),
        ('MNU_DESTRABE', N'GESTIÓN',     N'Obras paralizadas', '/seguimiento/destrabe', 'pause-circle', NULL,      'destrabe.ver',        55)
    ) AS v([Codigo],[Seccion],[Etiqueta],[Ruta],[Icono],[TipoBadge],[PermCod],[OrdenVisual])
    INNER JOIN [Sec].[MAE_Permisos] AS p ON p.[Codigo] = v.[PermCod]
) AS src
ON tgt.[Codigo] = src.[Codigo]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Seccion],[Etiqueta],[Ruta],[Icono],[TipoBadge],[PermisoId],[OrdenVisual],[VisibleDefecto])
    VALUES (src.[Codigo],src.[Seccion],src.[Etiqueta],src.[Ruta],src.[Icono],src.[TipoBadge],src.[PermisoId],src.[OrdenVisual],'S');

MERGE [Cfg].[GEN_Parametros] AS tgt
USING (VALUES
    ('seguimiento.desfase_fis_fin_pct',  N'15.0', 'DECIMAL', 'MODULO', N'Umbral porcentual de desfase entre avance fisico y financiero (pp)'),
    ('presupuesto.meta_reprogramada',    N'0',    'DECIMAL', 'GLOBAL', N'Meta reprogramada de ejecucion presupuestal anual definida por la UPP (S/).'),
    ('fuentes.umbral_ambar_dias',        N'7',    'INTEGER', 'GLOBAL', N'Dias de antiguedad para pintar en ambar las fuentes semanales/diarias (SSP, SIAF, SSI, Matriz VMCS).'),
    ('fuentes.umbral_rojo_dias',         N'15',   'INTEGER', 'GLOBAL', N'Dias de antiguedad para pintar en rojo las fuentes semanales/diarias.'),
    ('fuentes.oece_umbral_ambar_dias',   N'35',   'INTEGER', 'GLOBAL', N'Dias de antiguedad para pintar en ambar el paquete mensual OECE / SEACE.'),
    ('fuentes.oece_umbral_rojo_dias',    N'50',   'INTEGER', 'GLOBAL', N'Dias de antiguedad para pintar en rojo el paquete mensual OECE / SEACE.'),
    ('calendario.feriados_peru_json',    N'["2026-01-01","2026-04-02","2026-04-03","2026-05-01","2026-06-07","2026-06-29","2026-07-23","2026-07-28","2026-07-29","2026-08-06","2026-08-30","2026-10-08","2026-11-01","2026-12-08","2026-12-09","2026-12-25"]', 'JSON', 'GLOBAL', N'Feriados nacionales oficiales del Peru; si un viernes de cierre es feriado, el corte cierra el dia habil anterior.')
) AS src([Clave],[Valor],[TipoValor],[Ambito],[Descripcion])
ON tgt.[Clave] = src.[Clave]
WHEN NOT MATCHED THEN
    INSERT ([Clave],[Valor],[TipoValor],[Ambito],[Descripcion])
    VALUES (src.[Clave],src.[Valor],src.[TipoValor],src.[Ambito],src.[Descripcion]);

-- Catálogo completo de alertas V1 (v27.2: A10, A18, A19, A20, A21)
MERGE [Cfg].[MAE_TiposAlerta] AS tgt
USING (VALUES
    ('A10', N'Obra atrasada',             N'Avance fisico real por debajo del umbral programado (atrPct, por defecto 80 %) o subestado Atrasada en SSP.', N'Alta'),
    ('A18', N'Carta fianza por vencer',   N'Carta fianza proxima a vencer dentro de los siguientes 30 dias calendario.',                                N'Alta'),
    ('A19', N'Carta fianza vencida',      N'Carta fianza con fecha de vencimiento anterior a la fecha de corte.',                                       N'Crítica'),
    ('A20', N'Desfase fisico-financiero', N'Brecha entre avance fisico y avance financiero superior al umbral dfPct (por defecto 15 puntos).',          N'Alta'),
    ('A21', N'En peligro de paralizarse', N'Obra marcada en peligro de paralizacion o paralizada sin actualizacion reciente en Destrabe / Matriz VMCS.',N'Crítica')
) AS src([Codigo],[Titulo],[Descripcion],[SeveridadDefecto])
ON tgt.[Codigo] = src.[Codigo]
WHEN MATCHED AND src.[Codigo] = 'A18' AND tgt.[Titulo] LIKE N'%contraste%' THEN
    UPDATE SET [Titulo] = src.[Titulo], [Descripcion] = src.[Descripcion]
WHEN NOT MATCHED THEN
    INSERT ([Codigo],[Titulo],[Descripcion],[SeveridadDefecto],[ImplementadaFront])
    VALUES (src.[Codigo],src.[Titulo],src.[Descripcion],src.[SeveridadDefecto],'S');

MERGE [Cfg].[GEN_ReglasAlerta] AS tgt
USING (
    SELECT ta.[TipoAlertaId], ta.[SeveridadDefecto] AS [Severidad],
           ta.[Titulo] AS [PlantillaTexto], LEFT(ta.[Descripcion], 250) AS [PlantillaSituacion]
    FROM [Cfg].[MAE_TiposAlerta] AS ta
    WHERE ta.[Codigo] IN ('A10', 'A18', 'A19', 'A20', 'A21')
) AS src
ON tgt.[TipoAlertaId] = src.[TipoAlertaId]
WHEN NOT MATCHED THEN
    INSERT ([TipoAlertaId],[Severidad],[Habilitada],[ParametrosJson],[PlantillaTexto],[PlantillaSituacion])
    VALUES (src.[TipoAlertaId],src.[Severidad],'S',N'{}',src.[PlantillaTexto],src.[PlantillaSituacion]);

COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
