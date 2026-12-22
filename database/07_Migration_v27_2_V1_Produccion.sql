-- ============================================================================
-- 07_Migration_v27_2_V1_Produccion.sql
-- Migración idempotente SIGEPIR Versión 1 (corte v27.2 · Pase a Producción)
-- Convenciones MVCS: CHAR(1) 'S'/'N', borrado lógico, auditoría, idempotente.
-- ============================================================================
SET NOCOUNT ON;
GO

/* ----------------------------------------------------------------------------
   1. [App].[Hitos] — Campos v27 de registro, validación y retiro con motivo
   ---------------------------------------------------------------------------- */
IF COL_LENGTH(N'App.Hitos', N'UsuarioRegistroId') IS NULL
BEGIN
    ALTER TABLE [App].[Hitos] ADD [UsuarioRegistroId] BIGINT NULL;
END
GO

IF COL_LENGTH(N'App.Hitos', N'FechaRegistro') IS NULL
BEGIN
    ALTER TABLE [App].[Hitos] ADD [FechaRegistro] DATETIMEOFFSET(0) NULL;
END
GO

IF COL_LENGTH(N'App.Hitos', N'EstadoValidacion') IS NULL
BEGIN
    ALTER TABLE [App].[Hitos] ADD [EstadoValidacion] VARCHAR(20) NOT NULL
        CONSTRAINT [DF_App_Hitos_EstadoValidacion] DEFAULT ('VALIDADO');
END
GO

IF COL_LENGTH(N'App.Hitos', N'UsuarioValidacionId') IS NULL
BEGIN
    ALTER TABLE [App].[Hitos] ADD [UsuarioValidacionId] BIGINT NULL;
END
GO

IF COL_LENGTH(N'App.Hitos', N'FechaValidacion') IS NULL
BEGIN
    ALTER TABLE [App].[Hitos] ADD [FechaValidacion] DATETIMEOFFSET(0) NULL;
END
GO

IF COL_LENGTH(N'App.Hitos', N'MotivoRetiro') IS NULL
BEGIN
    ALTER TABLE [App].[Hitos] ADD [MotivoRetiro] NVARCHAR(300) NULL;
END
GO

/* ----------------------------------------------------------------------------
   2. [Cfg].[Parametros] — Parámetros UPP v27.2 (meta reprogramada, umbrales
      de antigüedad de fuentes y feriados oficiales del Perú)
   ---------------------------------------------------------------------------- */
DECLARE @ParamsV27 TABLE (
    Clave VARCHAR(100),
    Valor NVARCHAR(MAX),
    TipoValor VARCHAR(20),
    Ambito VARCHAR(30),
    Descripcion NVARCHAR(400)
);

INSERT INTO @ParamsV27 (Clave, Valor, TipoValor, Ambito, Descripcion) VALUES
('presupuesto.meta_reprogramada', N'0', 'DECIMAL', 'GLOBAL', N'Meta reprogramada de ejecución presupuestal anual definida por la UPP (S/).'),
('fuentes.umbral_ambar_dias', N'7', 'INTEGER', 'GLOBAL', N'Días de antigüedad para pintar en ámbar las fuentes semanales/diarias (SSP, SIAF, SSI, Matriz VMCS).'),
('fuentes.umbral_rojo_dias', N'15', 'INTEGER', 'GLOBAL', N'Días de antigüedad para pintar en rojo las fuentes semanales/diarias.'),
('fuentes.oece_umbral_ambar_dias', N'35', 'INTEGER', 'GLOBAL', N'Días de antigüedad para pintar en ámbar el paquete mensual OECE / SEACE.'),
('fuentes.oece_umbral_rojo_dias', N'50', 'INTEGER', 'GLOBAL', N'Días de antigüedad para pintar en rojo el paquete mensual OECE / SEACE.'),
('calendario.feriados_peru_json', N'["2026-01-01","2026-04-02","2026-04-03","2026-05-01","2026-06-07","2026-06-29","2026-07-23","2026-07-28","2026-07-29","2026-08-06","2026-08-30","2026-10-08","2026-11-01","2026-12-08","2026-12-09","2026-12-25"]', 'JSON', 'GLOBAL', N'Feriados nacionales oficiales del Perú; si un viernes de cierre es feriado, el corte cierra el día hábil anterior.');

INSERT INTO [Cfg].[Parametros] ([Clave], [Valor], [TipoValor], [Ambito], [Descripcion], [Activo], [FechaCreacion])
SELECT p.Clave, p.Valor, p.TipoValor, p.Ambito, p.Descripcion, 'S', SYSDATETIMEOFFSET()
FROM @ParamsV27 p
WHERE NOT EXISTS (SELECT 1 FROM [Cfg].[Parametros] c WHERE c.[Clave] = p.Clave);
GO

/* ----------------------------------------------------------------------------
   3. [Cfg].[TiposAlerta] + [Cfg].[ReglasAlerta] — Catálogo completo v27.2 (A01–A21)
   ---------------------------------------------------------------------------- */
DECLARE @AlertasV27 TABLE (
    Codigo VARCHAR(10),
    Titulo NVARCHAR(150),
    Descripcion NVARCHAR(400),
    SeveridadDefecto NVARCHAR(20)
);

INSERT INTO @AlertasV27 (Codigo, Titulo, Descripcion, SeveridadDefecto) VALUES
('A10', N'Obra atrasada', N'Avance físico real por debajo del umbral programado (atrPct, por defecto 80 %) o subestado Atrasada en SSP.', N'Alta'),
('A18', N'Carta fianza por vencer', N'Carta fianza próxima a vencer dentro de los siguientes 30 días calendario.', N'Alta'),
('A19', N'Carta fianza vencida', N'Carta fianza con fecha de vencimiento anterior a la fecha de corte.', N'Crítica'),
('A20', N'Desfase físico-financiero', N'Brecha entre avance físico y avance financiero superior al umbral dfPct (por defecto 15 puntos).', N'Alta'),
('A21', N'En peligro de paralizarse', N'Obra marcada en peligro de paralización o paralizada sin actualización reciente en Destrabe / Matriz VMCS.', N'Crítica');

INSERT INTO [Cfg].[TiposAlerta] ([Codigo], [Titulo], [Descripcion], [SeveridadDefecto], [ImplementadaFront], [Activo], [FechaCreacion])
SELECT a.Codigo, a.Titulo, a.Descripcion, a.SeveridadDefecto, 'S', 'S', SYSDATETIMEOFFSET()
FROM @AlertasV27 a
WHERE NOT EXISTS (SELECT 1 FROM [Cfg].[TiposAlerta] t WHERE t.[Codigo] = a.Codigo);

UPDATE [Cfg].[TiposAlerta]
SET [Titulo] = N'Carta fianza por vencer',
    [Descripcion] = N'Carta fianza próxima a vencer dentro de los siguientes 30 días calendario.'
WHERE [Codigo] = 'A18' AND [Titulo] LIKE N'%contraste%';

MERGE [Cfg].[ReglasAlerta] AS tgt
USING (
    SELECT ta.[TipoAlertaId], ta.[SeveridadDefecto] AS [Severidad],
           ta.[Titulo] AS [PlantillaTexto], LEFT(ta.[Descripcion], 250) AS [PlantillaSituacion]
    FROM [Cfg].[TiposAlerta] AS ta
    WHERE ta.[Codigo] IN ('A10', 'A18', 'A19', 'A20', 'A21')
) AS src
ON tgt.[TipoAlertaId] = src.[TipoAlertaId]
WHEN NOT MATCHED THEN
    INSERT ([TipoAlertaId], [Severidad], [Habilitada], [ParametrosJson], [PlantillaTexto], [PlantillaSituacion])
    VALUES (src.[TipoAlertaId], src.[Severidad], 'S', N'{}', src.[PlantillaTexto], src.[PlantillaSituacion]);
GO

PRINT N'Migración 07_Migration_v27_2_V1_Produccion.sql aplicada correctamente.';
GO
