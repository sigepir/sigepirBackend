/* ============================================================================
   SIGEPIR — Script Incremental de Actualización en Producción (S-01 a S-65)
   Base de datos : BD_SIGEPIR (SQL Server 2022 - SRVBDEXT\MSSQLSERVER_EXT)
   Lineamientos  : MVCS LI-OTI.001 / LI-OTI.002 (idempotente, transaccional)
   Fecha         : 2026-12-30
   Descripción   :
     1) S-23: Calendario semanal Lunes 08:00 a Viernes 16:00 + parámetro de
        ampliación de proyección de enero 2027.
     2) S-32 / S-03: Subunidad del Administrador TI = 'Informática' y
        preferencia de menú por defecto = 'iconos'.
     3) S-34: Garantiza registro de anticipación de alertas para AMAZONIA_RURAL.
     4) S-14 / S-59: Parámetro editable de corte Crítico (> 0.280) para
        clasificación en 4 niveles por puntaje.
     5) S-58: Corrige ZonaGeografica = 'COSTA' para departamentos costeros
        (incluyendo Tumbes) en [Cfg].[MAE_Ubigeos].
     6) S-44: Actualiza etiquetas del menú institucional en [Sec].[MAE_Menus].
   ============================================================================ */

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    /* ------------------------------------------------------------------------
       1. S-23: Calendario de cortes (Lunes 08:00 a Viernes 16:00)
       ------------------------------------------------------------------------ */
    IF EXISTS (SELECT 1 FROM [Cfg].[GEN_CalendarioCortes] WHERE [Eliminado] = 'N')
    BEGIN
        UPDATE [Cfg].[GEN_CalendarioCortes]
        SET [DiaAperturaSemanal]  = 1,
            [HoraAperturaSemanal] = '08:00',
            [DiaCierreSemanal]    = 5,
            [HoraCierreSemanal]   = '16:00',
            [FechaModificacion]   = SYSDATETIMEOFFSET(),
            [VersionRegistro]     = [VersionRegistro] + 1
        WHERE [Eliminado] = 'N'
          AND ([DiaAperturaSemanal] <> 1 OR [HoraAperturaSemanal] <> '08:00' OR [DiaCierreSemanal] <> 5 OR [HoraCierreSemanal] <> '16:00');
    END;

    /* Parámetro para reapertura/ampliación excepcional de Proyección enero 2027 (S-23)
       y corte editable del 4.º nivel Crítico por puntaje (S-14 / S-59) */
    MERGE [Cfg].[GEN_Parametros] AS tgt
    USING (VALUES
        ('calendario.proyeccion_enero_2027_cierre', N'2027-01-08T18:00:00-05:00', 'STRING',  'GLOBAL',
         N'Fecha y hora límite excepcional (hora Perú) para registrar la proyección mensual de enero 2027 (S-23).'),
        ('riesgos.corte_critico_max_alto',          N'0.280',                     'DECIMAL', 'MODULO',
         N'Puntaje máximo del nivel Alto; puntajes estrictamente superiores clasifican como Crítico en los 4 niveles (S-14 / S-59).')
    ) AS src ([Clave], [Valor], [TipoValor], [Ambito], [Descripcion])
    ON tgt.[Clave] = src.[Clave]
    WHEN NOT MATCHED THEN
        INSERT ([Clave], [Valor], [TipoValor], [Ambito], [Descripcion])
        VALUES (src.[Clave], src.[Valor], src.[TipoValor], src.[Ambito], src.[Descripcion]);

    /* ------------------------------------------------------------------------
       2. S-32 y S-03: Unidad Orgánica OTI ('Informática') para Admin TI y menú 'iconos'
       ------------------------------------------------------------------------ */
    DECLARE @TipoSubunidadId BIGINT = (
        SELECT TOP 1 [TipoUnidadId] FROM [Cfg].[MAE_TiposUnidad] WHERE [Codigo] = 'SUBUNIDAD'
    );

    IF @TipoSubunidadId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [Sec].[MAE_UnidadesOrganicas] WHERE [Codigo] = 'OTI')
    BEGIN
        INSERT INTO [Sec].[MAE_UnidadesOrganicas]
            ([Codigo], [Nombre], [Sigla], [TipoUnidadId], [EsUnidadConsulta], [Activo])
        VALUES
            ('OTI', N'Oficina de Tecnologías de la Información', N'Informática', @TipoSubunidadId, 'N', 'S');
    END;

    DECLARE @OtiUnidadId BIGINT = (
        SELECT TOP 1 [UnidadOrganicaId] FROM [Sec].[MAE_UnidadesOrganicas] WHERE [Codigo] = 'OTI' AND [Eliminado] = 'N'
    );

    UPDATE [Sec].[MAE_Usuarios]
    SET [UnidadOrganicaId]  = ISNULL(@OtiUnidadId, [UnidadOrganicaId]),
        [Subunidad]         = N'Informática',
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE [Correo] IN (N'admin@vivienda.gob.pe', N'admin.sigepir@vivienda.gob.pe')
      AND (ISNULL([Subunidad], N'') <> N'Informática' OR (@OtiUnidadId IS NOT NULL AND [UnidadOrganicaId] <> @OtiUnidadId));

    UPDATE [Sec].[MAE_Usuarios]
    SET [PreferenciaNav]    = 'iconos',
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE [PreferenciaNav] = 'fijo';

    /* ------------------------------------------------------------------------
       3. S-34: Anticipación de alertas para Programa Amazonía Rural
       ------------------------------------------------------------------------ */
    DECLARE @AmazoniaUnidadId BIGINT = (
        SELECT TOP 1 [UnidadOrganicaId]
        FROM [Sec].[MAE_UnidadesOrganicas]
        WHERE [Codigo] = 'AMAZONIA_RURAL' AND [Eliminado] = 'N'
    );

    IF @AmazoniaUnidadId IS NOT NULL
       AND NOT EXISTS (
           SELECT 1
           FROM [Cfg].[GEN_AnticipacionesAlerta]
           WHERE [UnidadOrganicaId] = @AmazoniaUnidadId
             AND [ProyectoGestionId] IS NULL
             AND [Eliminado] = 'N'
       )
    BEGIN
        INSERT INTO [Cfg].[GEN_AnticipacionesAlerta]
            ([UnidadOrganicaId], [ProyectoGestionId], [DiasHito], [DiasAccion], [Activo])
        VALUES
            (@AmazoniaUnidadId, NULL, 7, 7, 'S');
    END;

    /* ------------------------------------------------------------------------
       4. S-58: Corrección de ZonaGeografica (COSTA / SIERRA / SELVA) en Ubigeos
       ------------------------------------------------------------------------ */
    UPDATE [Cfg].[MAE_Ubigeos]
    SET [ZonaGeografica]    = N'COSTA',
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE UPPER(LTRIM(RTRIM([Departamento]))) IN (
            N'TUMBES', N'PIURA', N'LAMBAYEQUE', N'LA LIBERTAD',
            N'LIMA', N'CALLAO', N'PROVINCIA CONSTITUCIONAL DEL CALLAO',
            N'ICA', N'AREQUIPA', N'MOQUEGUA', N'TACNA'
          )
      AND [ZonaGeografica] <> N'COSTA';

    UPDATE [Cfg].[MAE_Ubigeos]
    SET [ZonaGeografica]    = N'SELVA',
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE UPPER(LTRIM(RTRIM([Departamento]))) IN (
            N'AMAZONAS', N'LORETO', N'UCAYALI',
            N'SAN MARTIN', N'SAN MARTÍN', N'MADRE DE DIOS'
          )
      AND [ZonaGeografica] <> N'SELVA';

    /* ------------------------------------------------------------------------
       5. S-44: Etiquetas normalizadas del menú lateral en [Sec].[MAE_Menus]
       ------------------------------------------------------------------------ */
    UPDATE [Sec].[MAE_Menus]
    SET [Etiqueta]          = N'Compromisos VMCS',
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE ([Ruta] LIKE N'%/vmcs%' OR [Ruta] LIKE N'%/priorizados%')
      AND [Etiqueta] <> N'Compromisos VMCS';

    UPDATE [Sec].[MAE_Menus]
    SET [Etiqueta]          = N'Equipo y asignación',
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE [Ruta] LIKE N'%/equipo%'
      AND [Etiqueta] <> N'Equipo y asignación';

    UPDATE [Sec].[MAE_Menus]
    SET [Etiqueta]          = N'Compromisos del proyecto',
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE [Ruta] LIKE N'%/compromisos%'
      AND [Etiqueta] = N'Compromisos';

    /* ------------------------------------------------------------------------
       6. S-56: Etapas oficiales de saldos de obra en [Cfg].[MAE_EtapasProyecto],
          reclasificación inmediata en [Ext].[TMP_SspProyectos] desde SSP real,
          S-22 (paralizadas nunca culminan en el año) y corte 0.140 en Umbrales
       ------------------------------------------------------------------------ */
    MERGE [Cfg].[MAE_EtapasProyecto] AS tgt
    USING (VALUES
        ('OBRA_EXPEDIENTE_SALDO', N'OBRA (EXPEDIENTE DE SALDO)', 35),
        ('OBRA_SALDO',            N'OBRA (SALDO)',               36)
    ) AS src ([Codigo], [Descripcion], [OrdenVisual])
    ON tgt.[Codigo] = src.[Codigo]
    WHEN NOT MATCHED THEN
        INSERT ([Codigo], [Descripcion], [OrdenVisual], [Activo])
        VALUES (src.[Codigo], src.[Descripcion], src.[OrdenVisual], 'S');

    DECLARE @EtapaExpSaldoId BIGINT = (SELECT TOP 1 [EtapaProyectoId] FROM [Cfg].[MAE_EtapasProyecto] WHERE [Codigo] = 'OBRA_EXPEDIENTE_SALDO');
    DECLARE @EtapaObraSaldoId BIGINT = (SELECT TOP 1 [EtapaProyectoId] FROM [Cfg].[MAE_EtapasProyecto] WHERE [Codigo] = 'OBRA_SALDO');
    DECLARE @EtapaFichaId BIGINT = (SELECT TOP 1 [EtapaProyectoId] FROM [Cfg].[MAE_EtapasProyecto] WHERE [Codigo] = 'FICHA_TECNICA');

    IF @EtapaExpSaldoId IS NOT NULL
    BEGIN
        UPDATE [Ext].[TMP_SspProyectos]
        SET [EtapaProyectoId] = @EtapaExpSaldoId
        WHERE ISJSON([ContratoJson]) = 1
          AND UPPER(ISNULL(JSON_VALUE([ContratoJson], '$.ssp.tipoProyecto'), N'')) LIKE N'%SALDO%'
          AND UPPER(ISNULL(JSON_VALUE([ContratoJson], '$.ssp.tipoProyecto'), N'')) LIKE N'%EXPEDIENTE%'
          AND [EtapaProyectoId] <> @EtapaExpSaldoId;
    END;

    IF @EtapaObraSaldoId IS NOT NULL
    BEGIN
        UPDATE [Ext].[TMP_SspProyectos]
        SET [EtapaProyectoId] = @EtapaObraSaldoId
        WHERE ISJSON([ContratoJson]) = 1
          AND UPPER(ISNULL(JSON_VALUE([ContratoJson], '$.ssp.tipoProyecto'), N'')) LIKE N'%SALDO%'
          AND UPPER(ISNULL(JSON_VALUE([ContratoJson], '$.ssp.tipoProyecto'), N'')) NOT LIKE N'%EXPEDIENTE%'
          AND [EtapaProyectoId] <> @EtapaObraSaldoId;
    END;

    IF @EtapaFichaId IS NOT NULL
    BEGIN
        UPDATE [Ext].[TMP_SspProyectos]
        SET [EtapaProyectoId] = @EtapaFichaId
        WHERE ISJSON([ContratoJson]) = 1
          AND UPPER(ISNULL(JSON_VALUE([ContratoJson], '$.ssp.tipoProyecto'), N'')) LIKE N'%PREINVERSION%'
          AND [EtapaProyectoId] <> @EtapaFichaId;
    END;

    /* S-22: Proyectos paralizados o suspendidos en SSP nunca culminan en el año vigente */
    UPDATE pg
    SET pg.[CulminaAnioVigente]    = N'No',
        pg.[EsMultianualSiguiente] = 'S',
        pg.[FechaModificacion]     = SYSDATETIMEOFFSET(),
        pg.[VersionRegistro]       = pg.[VersionRegistro] + 1
    FROM [App].[TRS_ProyectoGestiones] pg
    INNER JOIN [Ext].[TMP_SspProyectos] c ON c.[Cui] = pg.[Cui]
    WHERE ISJSON(c.[ContratoJson]) = 1
      AND (
            UPPER(ISNULL(JSON_VALUE(c.[ContratoJson], '$.ssp.estadoEjecucion'), N'')) LIKE N'%PARALIZ%'
         OR UPPER(ISNULL(JSON_VALUE(c.[ContratoJson], '$.ssp.estadoEjecucion'), N'')) LIKE N'%SUSPEND%'
      )
      AND pg.[CulminaAnioVigente] <> N'No';

    UPDATE [Cfg].[GEN_UmbralesRiesgo]
    SET [CorteBajaMax]      = 0.050,
        [CorteAltaMin]      = 0.140,
        [FechaModificacion] = SYSDATETIMEOFFSET(),
        [VersionRegistro]   = [VersionRegistro] + 1
    WHERE [Activo] = 'S'
      AND [FechaFinVigencia] IS NULL
      AND ([CorteBajaMax] <> 0.050 OR [CorteAltaMin] <> 0.140);

    /* Garantizar alcance de unidad orgánica por defecto para todo usuario activo creado desde Administración */
    INSERT INTO [Sec].[REL_UsuarioUnidades]
        ([UsuarioId], [UnidadOrganicaId], [Alcance], [PuedeValidar], [EsSoloLectura], [Activo], [Eliminado], [FechaCreacion], [VersionRegistro])
    SELECT
        u.[UsuarioId],
        u.[UnidadOrganicaId],
        CASE
            WHEN EXISTS (
                SELECT 1
                FROM [Sec].[REL_UsuarioRoles] ur
                INNER JOIN [Sec].[MAE_Roles] r ON r.[RolId] = ur.[RolId]
                WHERE ur.[UsuarioId] = u.[UsuarioId]
                  AND ur.[Activo] = 'S' AND ur.[Eliminado] = 'N'
                  AND r.[Activo] = 'S'
                  AND UPPER(r.[AlcanceDefecto]) IN (N'TODO', N'GLOBAL')
            ) THEN N'TODO'
            WHEN EXISTS (
                SELECT 1
                FROM [Sec].[REL_UsuarioRoles] ur
                INNER JOIN [Sec].[MAE_Roles] r ON r.[RolId] = ur.[RolId]
                WHERE ur.[UsuarioId] = u.[UsuarioId]
                  AND ur.[Activo] = 'S' AND ur.[Eliminado] = 'N'
                  AND r.[Activo] = 'S'
                  AND UPPER(r.[AlcanceDefecto]) = N'UNIDAD'
            ) THEN N'UNIDAD'
            ELSE N'PROPIO'
        END,
        CASE WHEN u.[EsValidador] = 'S' OR u.[EsCoordinador] = 'S' THEN 'S' ELSE 'N' END,
        'N',
        'S',
        'N',
        SYSDATETIMEOFFSET(),
        1
    FROM [Sec].[MAE_Usuarios] u
    WHERE u.[Activo] = 'S'
      AND u.[Eliminado] = 'N'
      AND u.[UnidadOrganicaId] IS NOT NULL
      AND NOT EXISTS (
          SELECT 1
          FROM [Sec].[REL_UsuarioUnidades] uu
          WHERE uu.[UsuarioId] = u.[UsuarioId]
            AND uu.[Activo] = 'S'
            AND uu.[Eliminado] = 'N'
      );

    COMMIT TRANSACTION;
    PRINT N'OK: 08_Update_Prod_Ajustes_S01_S65.sql aplicado correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
