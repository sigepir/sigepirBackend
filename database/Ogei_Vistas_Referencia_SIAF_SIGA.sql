-- Ogei_Vistas_Referencia_SIAF_SIGA.sql
-- Contrato SQL de referencia para OGEI-MVCS (DBA) — Integración de solo lectura con SIGEPIR (UE 1443 PNSR).
-- Ejecutar en la BD réplica / Data Mart de OGEI donde se consolidan los datos diarios de SIAF y SIGA.
-- Ajustar únicamente los nombres de tablas fuente de OGEI manteniendo intactos los nombres de columna de salida.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ============================================================================
   1. PRESUPUESTO ANUAL SIAF POR CUI (UE 1443 — PNSR)
   ============================================================================ */
CREATE OR ALTER VIEW [dbo].[vw_SIGEPIR_SIAF_Presupuesto]
AS
SELECT
    CAST(m.ACT_PROY AS VARCHAR(20))             AS Cui,
    CAST(g.ANO_EJE AS SMALLINT)                 AS AnioEje,
    CAST(SUM(ISNULL(g.MONTO_PIA, 0)) AS DECIMAL(18,2))             AS Pia,
    CAST(SUM(ISNULL(g.MONTO_PIM, 0)) AS DECIMAL(18,2))             AS Pim,
    CAST(SUM(ISNULL(g.MONTO_CERTIFICADO, 0)) AS DECIMAL(18,2))     AS Certificado,
    CAST(SUM(ISNULL(g.MONTO_COMPROMETIDO_ANUAL, 0)) AS DECIMAL(18,2)) AS CompromisoAnual,
    CAST(SUM(ISNULL(g.MONTO_DEVENGADO, 0)) AS DECIMAL(18,2))       AS Devengado,
    CAST(SUM(ISNULL(g.MONTO_GIRADO, 0)) AS DECIMAL(18,2))          AS Girado,
    CAST(GETDATE() AS DATE)                     AS FechaCorte
FROM dbo.SIAF_GASTO g
INNER JOIN dbo.SIAF_META m
    ON m.ANO_EJE = g.ANO_EJE AND m.SEC_FUNC = g.SEC_FUNC
WHERE LEN(LTRIM(RTRIM(m.ACT_PROY))) = 7
  AND m.ACT_PROY LIKE '2%'
GROUP BY m.ACT_PROY, g.ANO_EJE;
GO

/* ============================================================================
   2. DEVENGADO Y GIRADO MENSUAL SIAF POR CUI (MES 01..12)
   ============================================================================ */
CREATE OR ALTER VIEW [dbo].[vw_SIGEPIR_SIAF_DevengadoMensual]
AS
SELECT
    CAST(m.ACT_PROY AS VARCHAR(20))             AS Cui,
    CAST(g.ANO_EJE AS SMALLINT)                 AS AnioEje,
    CAST(g.MES_EJE AS SMALLINT)                 AS MesEje,
    CAST(SUM(ISNULL(g.MONTO_DEVENGADO, 0)) AS DECIMAL(18,2)) AS DevengadoMes,
    CAST(SUM(ISNULL(g.MONTO_GIRADO, 0)) AS DECIMAL(18,2))    AS GiradoMes
FROM dbo.SIAF_GASTO_ACUMULADO g
INNER JOIN dbo.SIAF_META m
    ON m.ANO_EJE = g.ANO_EJE AND m.SEC_FUNC = g.SEC_FUNC
WHERE LEN(LTRIM(RTRIM(m.ACT_PROY))) = 7
  AND m.ACT_PROY LIKE '2%'
  AND g.MES_EJE BETWEEN 1 AND 12
GROUP BY m.ACT_PROY, g.ANO_EJE, g.MES_EJE;
GO

/* ============================================================================
   3. CONTRATOS, ÓRDENES Y PROCESOS DE SELECCIÓN SIGA POR CUI (SALDOS DE OBRA)
   ============================================================================ */
CREATE OR ALTER VIEW [dbo].[vw_SIGEPIR_SIGA_ContratosProcesos]
AS
SELECT
    CAST(c.ACT_PROY AS VARCHAR(20))             AS Cui,
    CAST(c.ANO_EJE AS SMALLINT)                 AS AnioEje,
    CAST(c.TIPO_DOCUMENTO AS VARCHAR(40))       AS TipoDocumento,
    CAST(c.NRO_CONTRATO_ORDEN AS VARCHAR(60))   AS NumeroContratoOrden,
    CAST(c.NOMENCLATURA_PROCESO AS VARCHAR(120)) AS NomenclaturaProceso,
    CAST(c.PROVEEDOR AS VARCHAR(200))           AS Proveedor,
    CAST(ISNULL(c.MONTO_CONTRATADO, 0) AS DECIMAL(18,2)) AS MontoContratado,
    CAST(c.ESTADO AS VARCHAR(40))               AS Estado,
    CAST(c.FECHA_INICIO AS DATE)                AS FechaInicio,
    CAST(c.FECHA_FIN AS DATE)                   AS FechaFin
FROM dbo.SIGA_CONTRATOS_PROCESOS c
WHERE LEN(LTRIM(RTRIM(c.ACT_PROY))) = 7
  AND c.ACT_PROY LIKE '2%';
GO

-- Permisos de solo lectura sugeridos para cuenta dedicada:
-- GRANT SELECT ON [dbo].[vw_SIGEPIR_SIAF_Presupuesto]       TO [u_sigepir_ogei_ro];
-- GRANT SELECT ON [dbo].[vw_SIGEPIR_SIAF_DevengadoMensual]  TO [u_sigepir_ogei_ro];
-- GRANT SELECT ON [dbo].[vw_SIGEPIR_SIGA_ContratosProcesos] TO [u_sigepir_ogei_ro];
