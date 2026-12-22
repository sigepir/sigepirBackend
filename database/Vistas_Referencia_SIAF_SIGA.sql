/* ============================================================================
   Script:       Vistas_Referencia_SIAF_SIGA.sql
   Descripción:  Vistas de solo lectura en servidores OGEI (SIAF y SIGA_1443)
                 para consumo controlado desde SIGEPIR (PNSR — MVCS).
   Parámetros:   Ninguno (vistas de consulta por CUI y año fiscal).
   Retorno:      1) vw_SIGEPIR_SIAF_Presupuesto (anual)
                 2) vw_SIGEPIR_SIAF_DevengadoMensual (mensual 01..12)
                 3) vw_SIGEPIR_SIGA_ContratosProcesos (contratos y órdenes)
   Autor creación:      Equipo SIGEPIR — PNSR / MVCS
   Fecha creación:      2026-12-16
   Autor modificación:  Equipo SIGEPIR — PNSR / MVCS
   Fecha modificación:  2026-12-22
   Versión:             2.1 (Validada contra esquema real SIGA_1443 y LI-OTI.002)
   Cambios importantes: Separación en Bloque 1 (SIAF) y Bloque 2 (SIGA_1443);
                        corrección de NRO_CONTRATO, dbo.META, SIG_ORDEN_PRESUPUESTO,
                        VALOR_SOLES y TRY_CAST en MES.
   ============================================================================ */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ============================================================================
   BLOQUE 1 — EJECUTAR EN LA BASE DE DATOS SIAF (OGEI)
   Nota: Si en su BD SIAF las columnas provienen de DBF (10 caracteres),
         reemplazar PRESUPUESTO -> PRESUPUEST, MODIFICACION -> MODIFICACI,
         MONTO_CERTIFICADO -> MONTO_CERT, MONTO_COMPROMETIDO_ANUAL -> MONTO_COMP.
   ============================================================================ */

/* ----------------------------------------------------------------------------
   1. PRESUPUESTO ANUAL SIAF POR CUI
   ---------------------------------------------------------------------------- */
CREATE OR ALTER VIEW [dbo].[vw_SIGEPIR_SIAF_Presupuesto]
AS
SELECT
    CAST(LTRIM(RTRIM(m.ACT_PROY)) AS VARCHAR(20))                                                AS Cui,
    CAST(g.ANO_EJE AS SMALLINT)                                                                  AS AnioEje,
    CAST(SUM(ISNULL(g.PRESUPUESTO, 0)) AS DECIMAL(18,2))                                         AS Pia,
    CAST(SUM(ISNULL(g.PRESUPUESTO, 0) + ISNULL(g.MODIFICACION, 0)) AS DECIMAL(18,2))             AS Pim,
    CAST(SUM(ISNULL(g.MONTO_CERTIFICADO, 0)) AS DECIMAL(18,2))                                   AS Certificado,
    CAST(SUM(CASE WHEN ISNULL(g.MONTO_COMPROMETIDO_ANUAL, 0) > 0
                  THEN g.MONTO_COMPROMETIDO_ANUAL
                  ELSE ISNULL(g.COMPROMISO, 0) END) AS DECIMAL(18,2))                            AS CompromisoAnual,
    CAST(SUM(ISNULL(g.DEVENGADO, 0)) AS DECIMAL(18,2))                                           AS Devengado,
    CAST(SUM(ISNULL(g.GIRADO, 0)) AS DECIMAL(18,2))                                              AS Girado,
    CAST(GETDATE() AS DATE)                                                                      AS FechaCorte
FROM dbo.GASTO g
INNER JOIN dbo.META m
    ON m.ANO_EJE  = g.ANO_EJE
   AND m.SEC_EJEC = g.SEC_EJEC
   AND m.SEC_FUNC = g.SEC_FUNC
WHERE LTRIM(RTRIM(CAST(g.SEC_EJEC AS VARCHAR(10)))) IN ('001443', '1443')
  AND LEN(LTRIM(RTRIM(m.ACT_PROY))) = 7
  AND LTRIM(RTRIM(m.ACT_PROY)) LIKE '2%'
GROUP BY LTRIM(RTRIM(m.ACT_PROY)), g.ANO_EJE;
GO

/* ----------------------------------------------------------------------------
   2. DEVENGADO Y GIRADO MENSUAL SIAF POR CUI (MES 01..12 — Curva S Financiera)
   ---------------------------------------------------------------------------- */
CREATE OR ALTER VIEW [dbo].[vw_SIGEPIR_SIAF_DevengadoMensual]
AS
SELECT
    CAST(LTRIM(RTRIM(m.ACT_PROY)) AS VARCHAR(20))             AS Cui,
    CAST(ga.ANO_EJE AS SMALLINT)                              AS AnioEje,
    TRY_CAST(ga.MES AS SMALLINT)                              AS MesEje,
    CAST(SUM(ISNULL(ga.DEVENGADO, 0)) AS DECIMAL(18,2))       AS DevengadoMes,
    CAST(SUM(ISNULL(ga.GIRADO, 0)) AS DECIMAL(18,2))          AS GiradoMes
FROM dbo.GASTO_ACUMULADO ga
INNER JOIN dbo.META m
    ON m.ANO_EJE  = ga.ANO_EJE
   AND m.SEC_EJEC = ga.SEC_EJEC
   AND m.SEC_FUNC = ga.SEC_FUNC
WHERE LTRIM(RTRIM(CAST(ga.SEC_EJEC AS VARCHAR(10)))) IN ('001443', '1443')
  AND LEN(LTRIM(RTRIM(m.ACT_PROY))) = 7
  AND LTRIM(RTRIM(m.ACT_PROY)) LIKE '2%'
  AND TRY_CAST(ga.MES AS SMALLINT) BETWEEN 1 AND 12
GROUP BY LTRIM(RTRIM(m.ACT_PROY)), ga.ANO_EJE, TRY_CAST(ga.MES AS SMALLINT);
GO

/* ============================================================================
   BLOQUE 2 — EJECUTAR EN LA BASE DE DATOS SIGA (SIGA_1443)
   3. CONTRATOS Y ÓRDENES SIGA-MEF POR CUI (validado contra esquema real SIGA_1443)
   ============================================================================ */
CREATE OR ALTER VIEW [dbo].[vw_SIGEPIR_SIGA_ContratosProcesos]
AS
-- A) Contratos SIGA vinculados a metas de proyectos de inversión (CUI)
SELECT DISTINCT
    CAST(LTRIM(RTRIM(m.act_proy)) AS VARCHAR(20))                                                AS Cui,
    CAST(c.ANO_EJE AS SMALLINT)                                                                  AS AnioEje,
    CAST('CONTRATO' AS VARCHAR(40))                                                              AS TipoDocumento,
    CAST(COALESCE(
            NULLIF(LTRIM(RTRIM(c.NRO_DOCUMENTO)), ''),
            CAST(c.NRO_CONTRATO AS VARCHAR(60))
         ) AS VARCHAR(60))                                                                       AS NumeroContratoOrden,
    CAST(COALESCE(
            NULLIF(LTRIM(RTRIM(c.NRO_PROCESO_RELACIONADO)), ''),
            NULLIF(LTRIM(RTRIM(c.SIGLAS)), ''),
            NULLIF(LTRIM(RTRIM(c.ID_PROCESO)), ''),
            CAST(c.NRO_PROCESO AS VARCHAR(120))
         ) AS VARCHAR(120))                                                                      AS NomenclaturaProceso,
    CAST(LTRIM(RTRIM(p.NOMBRE_PROV)) AS VARCHAR(200))                                            AS Proveedor,
    CAST(LTRIM(RTRIM(p.NRO_RUC)) AS VARCHAR(20))                                                 AS RucProveedor,
    CAST(ISNULL(c.VALOR_SOLES, 0) AS DECIMAL(18,2))                                              AS MontoContratado,
    CAST(ISNULL(NULLIF(LTRIM(RTRIM(c.ESTADO)), ''), 'VIGENTE') AS VARCHAR(40))                   AS Estado,
    CAST(COALESCE(c.FECHA_INICIAL, c.FECHA) AS DATE)                                             AS FechaInicio,
    CAST(c.FECHA_FINAL AS DATE)                                                                  AS FechaFin
FROM dbo.SIG_CONTRATOS c
INNER JOIN dbo.SIG_CONTRATO_DET_PPTAL cp
    ON cp.ANO_EJE       = c.ANO_EJE
   AND cp.SEC_EJEC      = c.SEC_EJEC
   AND cp.TIPO_CONTRATO = c.TIPO_CONTRATO
   AND cp.NRO_CONTRATO  = c.NRO_CONTRATO
INNER JOIN dbo.META m
    ON m.ano_eje  = cp.ANO_EJE
   AND m.sec_ejec = cp.SEC_EJEC
   AND m.sec_func = cp.SEC_FUNC
LEFT JOIN dbo.SIG_CONTRATISTAS p
    ON p.PROVEEDOR = c.PROVEEDOR
WHERE c.SEC_EJEC = 1443
  AND LEN(LTRIM(RTRIM(m.act_proy))) = 7
  AND LTRIM(RTRIM(m.act_proy)) LIKE '2%'

UNION ALL

-- B) Órdenes de Compra / Servicio SIGA vinculadas a metas de proyectos de inversión (CUI)
SELECT DISTINCT
    CAST(LTRIM(RTRIM(m.act_proy)) AS VARCHAR(20))                                                AS Cui,
    CAST(o.ANO_EJE AS SMALLINT)                                                                  AS AnioEje,
    CAST(CASE WHEN o.TIPO_BIEN = 'B' THEN 'ORDEN_COMPRA' ELSE 'ORDEN_SERVICIO' END AS VARCHAR(40)) AS TipoDocumento,
    CAST(o.NRO_ORDEN AS VARCHAR(60))                                                             AS NumeroContratoOrden,
    CAST(COALESCE(
            NULLIF(LTRIM(RTRIM(o.NRO_PROC_SEL)), ''),
            NULLIF(LTRIM(RTRIM(o.ID_PROCESO)), ''),
            NULLIF(LTRIM(RTRIM(o.NRO_CONTRATO)), '')
         ) AS VARCHAR(120))                                                                      AS NomenclaturaProceso,
    CAST(LTRIM(RTRIM(p.NOMBRE_PROV)) AS VARCHAR(200))                                            AS Proveedor,
    CAST(LTRIM(RTRIM(p.NRO_RUC)) AS VARCHAR(20))                                                 AS RucProveedor,
    CAST(ISNULL(o.TOTAL_FACT_SOLES, 0) AS DECIMAL(18,2))                                         AS MontoContratado,
    CAST(ISNULL(NULLIF(LTRIM(RTRIM(o.ESTADO)), ''), 'VIGENTE') AS VARCHAR(40))                   AS Estado,
    CAST(o.FECHA_ORDEN AS DATE)                                                                  AS FechaInicio,
    CAST(NULL AS DATE)                                                                           AS FechaFin
FROM dbo.SIG_ORDEN_ADQUISICION o
INNER JOIN dbo.SIG_ORDEN_PRESUPUESTO op
    ON op.ANO_EJE   = o.ANO_EJE
   AND op.SEC_EJEC  = o.SEC_EJEC
   AND op.NRO_ORDEN = o.NRO_ORDEN
   AND op.TIPO_BIEN = o.TIPO_BIEN
   AND op.TIPO_PPTO = o.TIPO_PPTO
INNER JOIN dbo.META m
    ON m.ano_eje  = op.ANO_EJE
   AND m.sec_ejec = op.SEC_EJEC
   AND m.sec_func = op.SEC_FUNC
LEFT JOIN dbo.SIG_CONTRATISTAS p
    ON p.PROVEEDOR = o.PROVEEDOR
WHERE o.SEC_EJEC = 1443
  AND LEN(LTRIM(RTRIM(m.act_proy))) = 7
  AND LTRIM(RTRIM(m.act_proy)) LIKE '2%';
GO

-- Permisos de solo lectura requeridos para la cuenta dedicada:
-- GRANT SELECT ON [dbo].[vw_SIGEPIR_SIAF_Presupuesto]       TO [u_sigepir_ogei_ro];
-- GRANT SELECT ON [dbo].[vw_SIGEPIR_SIAF_DevengadoMensual]  TO [u_sigepir_ogei_ro];
-- GRANT SELECT ON [dbo].[vw_SIGEPIR_SIGA_ContratosProcesos] TO [u_sigepir_ogei_ro];
