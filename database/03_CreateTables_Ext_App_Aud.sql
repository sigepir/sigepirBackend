-- 03_CreateTables_Ext_App_Aud.sql | BD_SIGEPIR
USE [BD_SIGEPIR];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

-- [Ext]
IF OBJECT_ID(N'[Ext].[MAE_Fuentes]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[MAE_Fuentes] (
        [FuenteId]            BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Nombre]              NVARCHAR(150)        NOT NULL,
        [EntidadEmisora]      NVARCHAR(150)        NOT NULL,
        [MecanismoFuenteId]   BIGINT               NOT NULL,
        [UrlReferencia]       VARCHAR(400)         NULL,
        [PrioridadGeneral]    SMALLINT             NOT NULL CONSTRAINT [DK_Fuentes_PrioridadGeneral] DEFAULT (10),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Fuentes_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Fuentes_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Fuentes_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Fuentes_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Fuentes] PRIMARY KEY CLUSTERED ([FuenteId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Fuentes_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_Fuentes_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Fuentes_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Ext].[GEN_SecretoReferencias]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[GEN_SecretoReferencias] (
        [SecretoReferenciaId] BIGINT IDENTITY(1,1) NOT NULL,
        [FuenteId]            BIGINT               NOT NULL,
        [ClaveLogica]         VARCHAR(100)         NOT NULL,
        [ProveedorVault]      VARCHAR(60)          NOT NULL,
        [RutaSecreto]         VARCHAR(250)         NOT NULL,
        [FechaRotacion]            DATETIMEOFFSET(0)    NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_SecretoReferencias_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_SecretoReferencias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_SecretoReferencias_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_SecretoReferencias_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_SecretoReferencias] PRIMARY KEY CLUSTERED ([SecretoReferenciaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_SecretoReferencias_ClaveLogica] UNIQUE ([ClaveLogica]),
        CONSTRAINT [CK_SecretoReferencias_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_SecretoReferencias_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Ext].[GEN_MapeoCampos]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[GEN_MapeoCampos] (
        [MapeoCampoId]        BIGINT IDENTITY(1,1) NOT NULL,
        [FuenteId]            BIGINT               NOT NULL,
        [CampoOrigen]         VARCHAR(120)         NOT NULL,
        [TablaDestino]        VARCHAR(100)         NOT NULL,
        [ColumnaDestino]      VARCHAR(100)         NOT NULL,
        [Transformacion]      NVARCHAR(200)        NULL,
        [EsObligatorio]       CHAR(1)              NOT NULL CONSTRAINT [DK_MapeoCampos_EsObligatorio] DEFAULT ('N'),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_MapeoCampos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_MapeoCampos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_MapeoCampos_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_MapeoCampos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_MapeoCampos] PRIMARY KEY CLUSTERED ([MapeoCampoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_MapeoCampos_FuenteCampoDestino] UNIQUE ([FuenteId], [CampoOrigen], [TablaDestino], [ColumnaDestino]),
        CONSTRAINT [CK_MapeoCampos_EsObligatorio] CHECK ([EsObligatorio] IN ('S','N')),
        CONSTRAINT [CK_MapeoCampos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_MapeoCampos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Ext].[GEN_TrabajosSincronizacion]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[GEN_TrabajosSincronizacion] (
        [TrabajoSincronizacionId] BIGINT IDENTITY(1,1) NOT NULL,
        [FuenteId]                BIGINT               NOT NULL,
        [Codigo]                  VARCHAR(60)          NOT NULL,
        [Nombre]                  NVARCHAR(150)        NOT NULL,
        [ExpresionCron]           VARCHAR(60)          NOT NULL,
        [ReintentosMax]           SMALLINT             NOT NULL CONSTRAINT [DK_TrabajosSincronizacion_ReintentosMax] DEFAULT (3),
        [TimeoutSegundos]         INT                  NOT NULL CONSTRAINT [DK_TrabajosSincronizacion_TimeoutSegundos] DEFAULT (120),
        [Habilitado]              CHAR(1)              NOT NULL CONSTRAINT [DK_TrabajosSincronizacion_Habilitado] DEFAULT ('S'),
        [Activo]                  CHAR(1)              NOT NULL CONSTRAINT [DK_TrabajosSincronizacion_Activo] DEFAULT ('S'),
        [UsuarioCreacion]         BIGINT               NULL,
        [FechaCreacion]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_TrabajosSincronizacion_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]     BIGINT               NULL,
        [FechaModificacion]       DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]         INT                  NOT NULL CONSTRAINT [DK_TrabajosSincronizacion_VersionRegistro] DEFAULT (1),
        [Eliminado]               CHAR(1)              NOT NULL CONSTRAINT [DK_TrabajosSincronizacion_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]      BIGINT               NULL,
        [FechaEliminacion]        DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_TrabajosSincronizacion] PRIMARY KEY CLUSTERED ([TrabajoSincronizacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_TrabajosSincronizacion_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_TrabajosSincronizacion_Habilitado] CHECK ([Habilitado] IN ('S','N')),
        CONSTRAINT [CK_TrabajosSincronizacion_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_TrabajosSincronizacion_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Ext].[TRS_LotesCarga]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[TRS_LotesCarga] (
        [LoteCargaId]             BIGINT IDENTITY(1,1) NOT NULL,
        [FuenteId]                BIGINT               NOT NULL,
        [TrabajoSincronizacionId] BIGINT               NULL,
        [TipoEjecucion]           VARCHAR(20)          NOT NULL,
        [FechaCorte]              DATE                 NOT NULL,
        [FechaInicio]              DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_LotesCarga_FechaInicio] DEFAULT (SYSDATETIMEOFFSET()),
        [FechaFin]            DATETIMEOFFSET(0)    NULL,
        [EstadoLoteId]            BIGINT               NOT NULL,
        [RegistrosLeidos]         INT                  NOT NULL CONSTRAINT [DK_LotesCarga_RegistrosLeidos] DEFAULT (0),
        [RegistrosAplicados]      INT                  NOT NULL CONSTRAINT [DK_LotesCarga_RegistrosAplicados] DEFAULT (0),
        [RegistrosError]          INT                  NOT NULL CONSTRAINT [DK_LotesCarga_RegistrosError] DEFAULT (0),
        [HashArchivo]             CHAR(64)             NULL,
        [UsuarioId]               BIGINT               NULL,
        [Detalle]                 NVARCHAR(MAX)        NULL,
        [UsuarioCreacion]         BIGINT               NULL,
        [FechaCreacion]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_LotesCarga_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]     BIGINT               NULL,
        [FechaModificacion]       DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_LotesCarga] PRIMARY KEY CLUSTERED ([LoteCargaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_LotesCarga_TipoEjecucion] CHECK ([TipoEjecucion] IN ('PROGRAMADA','MANUAL','ARCHIVO')),
        CONSTRAINT [CK_LotesCarga_Fechas] CHECK ([FechaFin] IS NULL OR [FechaFin] >= [FechaInicio])
    );
END;
GO

IF OBJECT_ID(N'[Ext].[LOG_ErroresCarga]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[LOG_ErroresCarga] (
        [ErrorCargaId]        BIGINT IDENTITY(1,1) NOT NULL,
        [LoteCargaId]         BIGINT               NOT NULL,
        [ClaveRegistro]       VARCHAR(80)          NULL,
        [CodigoError]         VARCHAR(50)          NOT NULL,
        [Mensaje]             NVARCHAR(MAX)        NOT NULL,
        [CargaUtilJson]       NVARCHAR(MAX)        NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ErroresCarga_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ErroresCarga] PRIMARY KEY CLUSTERED ([ErrorCargaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_ErroresCarga_CargaUtilJson] CHECK ([CargaUtilJson] IS NULL OR ISJSON([CargaUtilJson]) = 1)
    );
END;
GO

IF OBJECT_ID(N'[Ext].[TMP_SspProyectos]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[TMP_SspProyectos] (
        [Cui]                  VARCHAR(15)       NOT NULL,
        [NombreOficial]        NVARCHAR(600)     NOT NULL,
        [UnidadSspCodigo]      VARCHAR(30)       NOT NULL,
        [EtapaProyectoId]      BIGINT            NOT NULL,
        [ModalidadEjecucionId] BIGINT            NOT NULL,
        [EstadoProyectoId]     BIGINT            NOT NULL,
        [UbigeoId]             BIGINT            NULL,
        [Beneficiarios]        INT               NULL,
        [Conexiones]           INT               NULL,
        [CostoInversion]       DECIMAL(18,2)     NOT NULL CONSTRAINT [DK_CacheSspProyectos_CostoInversion] DEFAULT (0),
        [DeficitEstimado]      DECIMAL(18,2)     NOT NULL CONSTRAINT [DK_CacheSspProyectos_DeficitEstimado] DEFAULT (0),
        [AvanceFisicoReal]     DECIMAL(5,2)      NULL,
        [AvanceFisicoProg]     DECIMAL(5,2)      NULL,
        [RitmoSemanal]         DECIMAL(6,3)      NULL,
        [FechaTerminoVigente]  DATE              NULL,
        [ContratoJson]         NVARCHAR(MAX)     NULL,
        [Latitud]              DECIMAL(9,6)      NULL,
        [Longitud]             DECIMAL(9,6)      NULL,
        [FuenteId]             BIGINT            NOT NULL,
        [FechaCorte]           DATE              NOT NULL,
        [LoteCargaId]          BIGINT            NOT NULL,
        [HashRegistro]         CHAR(64)          NOT NULL,
        [UsuarioCreacion]      BIGINT            NULL,
        [FechaCreacion]        DATETIMEOFFSET(0) NOT NULL CONSTRAINT [DK_CacheSspProyectos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT            NULL,
        [FechaModificacion]    DATETIMEOFFSET(0) NULL,
        CONSTRAINT [PK_CacheSspProyectos] PRIMARY KEY CLUSTERED ([Cui]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_CacheSspProyectos_Cui] CHECK (LEN([Cui]) = 7 AND [Cui] NOT LIKE '%[^0-9]%'),
        CONSTRAINT [CK_CacheSspProyectos_AvanceFisicoReal] CHECK ([AvanceFisicoReal] IS NULL OR ([AvanceFisicoReal] >= 0 AND [AvanceFisicoReal] <= 100)),
        CONSTRAINT [CK_CacheSspProyectos_AvanceFisicoProg] CHECK ([AvanceFisicoProg] IS NULL OR ([AvanceFisicoProg] >= 0 AND [AvanceFisicoProg] <= 100)),
        CONSTRAINT [CK_CacheSspProyectos_ContratoJson] CHECK ([ContratoJson] IS NULL OR ISJSON([ContratoJson]) = 1),
        CONSTRAINT [CK_CacheSspProyectos_Latitud] CHECK ([Latitud] IS NULL OR [Latitud] BETWEEN -20 AND 1),
        CONSTRAINT [CK_CacheSspProyectos_Longitud] CHECK ([Longitud] IS NULL OR [Longitud] BETWEEN -83 AND -68)
    );
END;
GO

IF OBJECT_ID(N'[Ext].[TMP_MefPresupuestos]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[TMP_MefPresupuestos] (
        [CacheMefPresupuestoId] BIGINT IDENTITY(1,1) NOT NULL,
        [Cui]                   VARCHAR(15)          NOT NULL,
        [Anio]                  SMALLINT             NOT NULL,
        [Mes]                   SMALLINT             NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_Mes] DEFAULT (0),
        [Pia]                   DECIMAL(18,2)        NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_Pia] DEFAULT (0),
        [Pim]                   DECIMAL(18,2)        NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_Pim] DEFAULT (0),
        [Certificado]           DECIMAL(18,2)        NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_Certificado] DEFAULT (0),
        [Comprometido]          DECIMAL(18,2)        NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_Comprometido] DEFAULT (0),
        [Devengado]             DECIMAL(18,2)        NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_Devengado] DEFAULT (0),
        [Girado]                DECIMAL(18,2)        NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_Girado] DEFAULT (0),
        [EstadoSsi]             NVARCHAR(40)         NULL,
        [FuenteId]              BIGINT               NOT NULL,
        [FechaCorte]            DATE                 NOT NULL,
        [LoteCargaId]           BIGINT               NOT NULL,
        [HashRegistro]          CHAR(64)             NOT NULL,
        [UsuarioCreacion]       BIGINT               NULL,
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CacheMefPresupuestos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   BIGINT               NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CacheMefPresupuestos] PRIMARY KEY CLUSTERED ([CacheMefPresupuestoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_CacheMefPresupuestos_CuiPeriodo] UNIQUE ([Cui], [Anio], [Mes], [FuenteId]),
        CONSTRAINT [CK_CacheMefPresupuestos_Anio] CHECK ([Anio] BETWEEN 2000 AND 2100),
        CONSTRAINT [CK_CacheMefPresupuestos_Mes] CHECK ([Mes] BETWEEN 0 AND 12)
    );
END;
GO

IF OBJECT_ID(N'[Ext].[TMP_CurvaSOficiales]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[TMP_CurvaSOficiales] (
        [CacheCurvaSOficialId] BIGINT IDENTITY(1,1) NOT NULL,
        [Cui]                  VARCHAR(15)          NOT NULL,
        [FechaPunto]           DATE                 NOT NULL,
        [ProgramadoPct]        DECIMAL(5,2)         NOT NULL,
        [FisicoPct]            DECIMAL(5,2)         NOT NULL,
        [FinancieroPct]        DECIMAL(5,2)         NOT NULL,
        [FuenteId]             BIGINT               NOT NULL,
        [FechaCorte]           DATE                 NOT NULL,
        [LoteCargaId]          BIGINT               NOT NULL,
        [HashRegistro]         CHAR(64)             NOT NULL,
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CacheCurvaSOficiales_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CacheCurvaSOficiales] PRIMARY KEY CLUSTERED ([CacheCurvaSOficialId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_CacheCurvaSOficiales_CuiFechaFuente] UNIQUE ([Cui], [FechaPunto], [FuenteId])
    );
END;
GO

IF OBJECT_ID(N'[Ext].[TMP_Cargas]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[TMP_Cargas] (
        [StagingCargaId]      BIGINT IDENTITY(1,1) NOT NULL,
        [LoteCargaId]         BIGINT               NOT NULL,
        [FuenteId]            BIGINT               NOT NULL,
        [Cui]                 VARCHAR(15)          NULL,
        [ClaveExterna]        VARCHAR(80)          NULL,
        [PayloadJson]         NVARCHAR(MAX)        NOT NULL,
        [HashRegistro]        CHAR(64)             NOT NULL,
        [Procesado]           CHAR(1)              NOT NULL CONSTRAINT [DK_StagingCargas_Procesado] DEFAULT ('N'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_StagingCargas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_StagingCargas] PRIMARY KEY CLUSTERED ([StagingCargaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_StagingCargas_PayloadJson] CHECK (ISJSON([PayloadJson]) = 1),
        CONSTRAINT [CK_StagingCargas_Procesado] CHECK ([Procesado] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[Ext].[TMP_SspMonitoreo]', N'U') IS NULL
BEGIN
    CREATE TABLE [Ext].[TMP_SspMonitoreo] (
        [TipoSeccion]           TINYINT              NOT NULL,
        [PayloadGzip]           VARBINARY(MAX)       NOT NULL,
        [TotalRegistros]        INT                  NOT NULL,
        [HashSha256]            CHAR(64)             NOT NULL,
        [FechaActualizacionUtc] DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_TMP_SspMonitoreo_FechaAct] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioCreacion]       NVARCHAR(100)        NOT NULL CONSTRAINT [DK_TMP_SspMonitoreo_UsrCrea] DEFAULT (N'SISTEMA'),
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_TMP_SspMonitoreo_FecCrea] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   NVARCHAR(100)        NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_TMP_SspMonitoreo] PRIMARY KEY CLUSTERED ([TipoSeccion]) WITH (FILLFACTOR = 90),
        CONSTRAINT [CK_TMP_SspMonitoreo_Tipo] CHECK ([TipoSeccion] BETWEEN 1 AND 10)
    );
END;
GO

-- [App]
IF OBJECT_ID(N'[App].[TRS_Archivos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Archivos] (
        [ArchivoId]           BIGINT IDENTITY(1,1) NOT NULL,
        [Proveedor]           VARCHAR(30)          NOT NULL CONSTRAINT [DK_Archivos_Proveedor] DEFAULT ('GOOGLE_DRIVE'),
        [DriveFileId]         VARCHAR(200)         NOT NULL,
        [DriveRuta]           NVARCHAR(500)        NULL,
        [NombreOriginal]      NVARCHAR(255)        NOT NULL,
        [TipoMime]            VARCHAR(120)         NOT NULL,
        [TamanoBytes]         BIGINT               NOT NULL,
        [HashSha256]          CHAR(64)             NOT NULL,
        [EntidadTipo]         VARCHAR(50)          NOT NULL,
        [EntidadId]           BIGINT               NOT NULL,
        [TipoEvidenciaId]     BIGINT               NOT NULL,
        [EstadoEscaneo]       VARCHAR(20)          NOT NULL CONSTRAINT [DK_Archivos_EstadoEscaneo] DEFAULT ('PENDIENTE'),
        [EstadoVerificacion]  VARCHAR(20)          NOT NULL CONSTRAINT [DK_Archivos_EstadoVerificacion] DEFAULT ('OK'),
        [FechaVerificacion]        DATETIMEOFFSET(0)    NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Archivos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Archivos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Archivos_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Archivos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Archivos] PRIMARY KEY CLUSTERED ([ArchivoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Archivos_DriveFileId] UNIQUE ([DriveFileId]),
        CONSTRAINT [CK_Archivos_Proveedor] CHECK ([Proveedor] IN ('GOOGLE_DRIVE','ONEDRIVE_SHAREPOINT','LOCAL_DEV')),
        CONSTRAINT [CK_Archivos_TamanoBytes] CHECK ([TamanoBytes] > 0),
        CONSTRAINT [CK_Archivos_EstadoEscaneo] CHECK ([EstadoEscaneo] IN ('PENDIENTE','LIMPIO','RECHAZADO')),
        CONSTRAINT [CK_Archivos_EstadoVerificacion] CHECK ([EstadoVerificacion] IN ('OK','NO_ENCONTRADO','HASH_DISTINTO','MOVIDO')),
        CONSTRAINT [CK_Archivos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Archivos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_ProyectoGestiones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_ProyectoGestiones] (
        [ProyectoGestionId]     BIGINT IDENTITY(1,1) NOT NULL,
        [Cui]                   VARCHAR(15)          NOT NULL,
        [NombreCorto]           NVARCHAR(150)        NULL,
        [UnidadOrganicaId]      BIGINT               NOT NULL,
        [TipoCartera]           VARCHAR(30)          NOT NULL CONSTRAINT [DK_ProyectoGestiones_TipoCartera] DEFAULT ('DIRECTA'),
        [CulminaAnioVigente]    NVARCHAR(10)         NOT NULL CONSTRAINT [DK_ProyectoGestiones_CulminaAnioVigente] DEFAULT (N'Duda'),
        [EsMultianualSiguiente] CHAR(1)              NOT NULL CONSTRAINT [DK_ProyectoGestiones_EsMultianualSiguiente] DEFAULT ('N'),
        [UsuarioIdResponsable]  BIGINT               NULL,
        [UsuarioIdValidador]    BIGINT               NULL,
        [SubunidadCodigo]       NVARCHAR(10)         NULL,
        [FuenteIdPrimaria]      BIGINT               NOT NULL,
        [EsSaldoObra]           CHAR(1)              NOT NULL CONSTRAINT [DK_ProyectoGestiones_EsSaldoObra] DEFAULT ('N'),
        [EsCarteraPriorizadaMvcs] CHAR(1)            NOT NULL CONSTRAINT [DK_ProyectoGestiones_EsCarteraPriorizadaMvcs] DEFAULT ('N'),
        [Activo]                CHAR(1)              NOT NULL CONSTRAINT [DK_ProyectoGestiones_Activo] DEFAULT ('S'),
        [UsuarioCreacion]       BIGINT               NULL,
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ProyectoGestiones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   BIGINT               NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]       INT                  NOT NULL CONSTRAINT [DK_ProyectoGestiones_VersionRegistro] DEFAULT (1),
        [Eliminado]             CHAR(1)              NOT NULL CONSTRAINT [DK_ProyectoGestiones_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]    BIGINT               NULL,
        [FechaEliminacion]      DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ProyectoGestiones] PRIMARY KEY CLUSTERED ([ProyectoGestionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_ProyectoGestiones_Cui] UNIQUE ([Cui]),
        CONSTRAINT [CK_ProyectoGestiones_Cui] CHECK (LEN([Cui]) = 7 AND [Cui] NOT LIKE '%[^0-9]%'),
        CONSTRAINT [CK_ProyectoGestiones_TipoCartera] CHECK ([TipoCartera] IN ('DIRECTA','CONVENIO_MUNICIPAL')),
        CONSTRAINT [CK_ProyectoGestiones_CulminaAnioVigente] CHECK ([CulminaAnioVigente] IN (N'Sí',N'Duda',N'No')),
        CONSTRAINT [CK_ProyectoGestiones_EsMultianualSiguiente] CHECK ([EsMultianualSiguiente] IN ('S','N')),
        CONSTRAINT [CK_ProyectoGestiones_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ProyectoGestiones_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL)),
        CONSTRAINT [CK_ProyectoGestiones_EsSaldoObra] CHECK ([EsSaldoObra] IN ('S','N')),
        CONSTRAINT [CK_ProyectoGestiones_EsCarteraPriorizadaMvcs] CHECK ([EsCarteraPriorizadaMvcs] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_ProyeccionesFinancieras]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_ProyeccionesFinancieras] (
        [ProyeccionFinancieraId] BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]      BIGINT               NOT NULL,
        [Anio]                   SMALLINT             NOT NULL,
        [Mes]                    SMALLINT             NOT NULL,
        [DevengadoProyectado]    DECIMAL(18,2)        NOT NULL,
        [Sustento]               NVARCHAR(300)        NULL,
        [Activo]                 CHAR(1)              NOT NULL CONSTRAINT [DK_ProyeccionesFinancieras_Activo] DEFAULT ('S'),
        [UsuarioCreacion]        BIGINT               NULL,
        [FechaCreacion]          DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ProyeccionesFinancieras_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]    BIGINT               NULL,
        [FechaModificacion]      DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]        INT                  NOT NULL CONSTRAINT [DK_ProyeccionesFinancieras_VersionRegistro] DEFAULT (1),
        [Eliminado]              CHAR(1)              NOT NULL CONSTRAINT [DK_ProyeccionesFinancieras_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]     BIGINT               NULL,
        [FechaEliminacion]       DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ProyeccionesFinancieras] PRIMARY KEY CLUSTERED ([ProyeccionFinancieraId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_ProyeccionesFinancieras_Mes] CHECK ([Mes] BETWEEN 1 AND 12),
        CONSTRAINT [CK_ProyeccionesFinancieras_Monto] CHECK ([DevengadoProyectado] >= 0),
        CONSTRAINT [CK_ProyeccionesFinancieras_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ProyeccionesFinancieras_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Hitos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Hitos] (
        [HitoId]              BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [CodigoHito]          VARCHAR(40)          NOT NULL,
        [TipoHito]            CHAR(1)              NOT NULL,
        [Descripcion]         NVARCHAR(300)        NOT NULL,
        [FechaProgramada]     DATE                 NOT NULL,
        [FechaReal]           DATE                 NULL,
        [EstadoHito]          NVARCHAR(20)         NOT NULL CONSTRAINT [DK_Hitos_EstadoHito] DEFAULT (N'Pendiente'),
        [EstadoValidacion]    VARCHAR(20)          NOT NULL CONSTRAINT [DK_TRS_Hitos_EstadoValidacion] DEFAULT ('VALIDADO'),
        [UsuarioRegistroId]   BIGINT               NULL,
        [FechaRegistro]       DATETIMEOFFSET(0)    NULL,
        [UsuarioValidacionId] BIGINT               NULL,
        [FechaValidacion]     DATETIMEOFFSET(0)    NULL,
        [MotivoRetiro]        NVARCHAR(300)        NULL,
        [OrigenExterno]       CHAR(1)              NOT NULL CONSTRAINT [DK_Hitos_OrigenExterno] DEFAULT ('S'),
        [FuenteId]            BIGINT               NULL,
        [FechaCorte]          DATE                 NULL,
        [LoteCargaId]         BIGINT               NULL,
        [HashRegistro]        CHAR(64)             NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Hitos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Hitos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Hitos_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Hitos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Hitos] PRIMARY KEY CLUSTERED ([HitoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_Hitos_TipoHito] CHECK ([TipoHito] IN ('T','P')),
        CONSTRAINT [CK_Hitos_EstadoHito] CHECK (([EstadoHito] = N'Pendiente' AND [FechaReal] IS NULL) OR ([EstadoHito] = N'Cumplido' AND [FechaReal] IS NOT NULL)),
        CONSTRAINT [CK_TRS_Hitos_EstadoValidacion] CHECK ([EstadoValidacion] IN ('POR_VALIDAR', 'VALIDADO', 'RETIRADO')),
        CONSTRAINT [CK_Hitos_OrigenExterno] CHECK ([OrigenExterno] IN ('S','N')),
        CONSTRAINT [CK_Hitos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Hitos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[HST_Hitos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[HST_Hitos] (
        [HitoReprogramacionId] BIGINT IDENTITY(1,1) NOT NULL,
        [HitoId]               BIGINT               NOT NULL,
        [FechaAnterior]        DATE                 NOT NULL,
        [FechaNueva]           DATE                 NOT NULL,
        [Motivo]               NVARCHAR(400)        NOT NULL,
        [DocumentoSustento]    NVARCHAR(150)        NULL,
        [UsuarioId]            BIGINT               NOT NULL,
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_HitoReprogramaciones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_HitoReprogramaciones] PRIMARY KEY CLUSTERED ([HitoReprogramacionId]) WITH (FILLFACTOR = 80)
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_SeguimientosSemanales]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_SeguimientosSemanales] (
        [SeguimientoSemanalId] BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]    BIGINT               NOT NULL,
        [FechaCorte]           DATE                 NOT NULL,
        [AvanceFisico]         DECIMAL(5,2)         NULL,
        [DetalleSituacional]   NVARCHAR(MAX)        NOT NULL,
        [RevisoRiesgos]        CHAR(1)              NOT NULL CONSTRAINT [DK_SeguimientosSemanales_RevisoRiesgos] DEFAULT ('N'),
        [ArchivoId]            BIGINT               NULL,
        [UsuarioId]            BIGINT               NOT NULL,
        [EstadoValidacion]     NVARCHAR(20)         NULL,
        [UsuarioIdValidador]   BIGINT               NULL,
        [FechaValidacion]      DATETIMEOFFSET(0)    NULL,
        [ObservacionValidacion] NVARCHAR(1000)      NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_SeguimientosSemanales_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_SeguimientosSemanales_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_SeguimientosSemanales_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_SeguimientosSemanales_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_SeguimientosSemanales] PRIMARY KEY CLUSTERED ([SeguimientoSemanalId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_SeguimientosSemanales_AvanceFisico] CHECK ([AvanceFisico] IS NULL OR ([AvanceFisico] >= 0 AND [AvanceFisico] <= 100)),
        CONSTRAINT [CK_SeguimientosSemanales_RevisoRiesgos] CHECK ([RevisoRiesgos] IN ('S','N')),
        CONSTRAINT [CK_SeguimientosSemanales_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_SeguimientosSemanales_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[REL_SeguimientoHitos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[REL_SeguimientoHitos] (
        [SeguimientoHitoId]    BIGINT IDENTITY(1,1) NOT NULL,
        [SeguimientoSemanalId] BIGINT               NOT NULL,
        [HitoId]               BIGINT               NOT NULL,
        [MarcadoCumplido]      CHAR(1)              NOT NULL CONSTRAINT [DK_SeguimientoHitos_MarcadoCumplido] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_SeguimientoHitos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_SeguimientoHitos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_SeguimientoHitos] PRIMARY KEY CLUSTERED ([SeguimientoHitoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_SeguimientoHitos_MarcadoCumplido] CHECK ([MarcadoCumplido] IN ('S','N')),
        CONSTRAINT [CK_SeguimientoHitos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_RevisionesRiesgo]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_RevisionesRiesgo] (
        [RevisionRiesgoId]    BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [FechaRevision]       DATE                 NOT NULL,
        [SinCambios]          CHAR(1)              NOT NULL CONSTRAINT [DK_RevisionesRiesgo_SinCambios] DEFAULT ('S'),
        [UsuarioId]           BIGINT               NOT NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_RevisionesRiesgo_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_RevisionesRiesgo] PRIMARY KEY CLUSTERED ([RevisionRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_RevisionesRiesgo_ProyectoFecha] UNIQUE ([ProyectoGestionId], [FechaRevision]),
        CONSTRAINT [CK_RevisionesRiesgo_SinCambios] CHECK ([SinCambios] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Priorizaciones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Priorizaciones] (
        [PriorizacionId]      BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [TipoPriorizacion]    NVARCHAR(20)         NOT NULL CONSTRAINT [DK_Priorizaciones_TipoPriorizacion] DEFAULT (N'Priorizado'),
        [MetaPriorizadaId]    BIGINT               NOT NULL,
        [FechaMeta]           DATE                 NOT NULL,
        [Sustento]            NVARCHAR(400)        NOT NULL,
        [ArchivoId]           BIGINT               NULL,
        [FechaInicioVigencia]        DATE                 NOT NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Priorizaciones_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Priorizaciones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Priorizaciones_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Priorizaciones_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Priorizaciones] PRIMARY KEY CLUSTERED ([PriorizacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_Priorizaciones_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Priorizaciones_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[HST_Priorizaciones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[HST_Priorizaciones] (
        [PriorizacionHistorialId] BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]       BIGINT               NOT NULL,
        [FechaEvento]             DATE                 NOT NULL,
        [AccionPriorizacionId]    BIGINT               NOT NULL,
        [ValorAnterior]           NVARCHAR(200)        NULL,
        [ValorNuevo]              NVARCHAR(200)        NULL,
        [Motivo]                  NVARCHAR(MAX)        NOT NULL,
        [ArchivoId]               BIGINT               NULL,
        [UsuarioId]               BIGINT               NOT NULL,
        [UsuarioCreacion]         BIGINT               NULL,
        [FechaCreacion]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_PriorizacionHistoriales_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]     BIGINT               NULL,
        [FechaModificacion]       DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_PriorizacionHistoriales] PRIMARY KEY CLUSTERED ([PriorizacionHistorialId]) WITH (FILLFACTOR = 80)
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_ContrastesFuente]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_ContrastesFuente] (
        [ContrasteFuenteId]      BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]      BIGINT               NOT NULL,
        [MetricaCodigo]          VARCHAR(40)          NOT NULL CONSTRAINT [DK_ContrastesFuente_MetricaCodigo] DEFAULT ('AVANCE_FISICO'),
        [FechaCorte]             DATE                 NOT NULL,
        [FuenteIdPrimaria]       BIGINT               NOT NULL,
        [ValorPrimario]          DECIMAL(12,4)        NOT NULL,
        [FuenteIdSecundaria]     BIGINT               NOT NULL,
        [ValorSecundario]        DECIMAL(12,4)        NOT NULL,
        [DiferenciaAbs]          AS (ABS([ValorPrimario] - [ValorSecundario])) PERSISTED,
        [UmbralAplicado]         DECIMAL(12,4)        NOT NULL,
        [SuperaUmbral]           AS (CASE WHEN ABS([ValorPrimario] - [ValorSecundario]) > [UmbralAplicado] THEN 'S' ELSE 'N' END) PERSISTED,
        [EstadoConciliacionId]   BIGINT               NOT NULL,
        [ComentarioConciliacion] NVARCHAR(MAX)        NULL,
        [UsuarioIdConciliador]   BIGINT               NULL,
        [FechaConciliacion]           DATETIMEOFFSET(0)    NULL,
        [Activo]                 CHAR(1)              NOT NULL CONSTRAINT [DK_ContrastesFuente_Activo] DEFAULT ('S'),
        [UsuarioCreacion]        BIGINT               NULL,
        [FechaCreacion]          DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ContrastesFuente_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]    BIGINT               NULL,
        [FechaModificacion]      DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]        INT                  NOT NULL CONSTRAINT [DK_ContrastesFuente_VersionRegistro] DEFAULT (1),
        [Eliminado]              CHAR(1)              NOT NULL CONSTRAINT [DK_ContrastesFuente_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]     BIGINT               NULL,
        [FechaEliminacion]       DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ContrastesFuente] PRIMARY KEY CLUSTERED ([ContrasteFuenteId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_ContrastesFuente_Unico] UNIQUE ([ProyectoGestionId], [MetricaCodigo], [FechaCorte], [FuenteIdPrimaria], [FuenteIdSecundaria]),
        CONSTRAINT [CK_ContrastesFuente_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ContrastesFuente_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Riesgos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Riesgos] (
        [RiesgoId]              BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]                VARCHAR(20)          NOT NULL,
        [ProyectoGestionId]     BIGINT               NOT NULL,
        [HitoId]                BIGINT               NULL,
        [ComponenteObraId]      BIGINT               NOT NULL,
        [OrigenRiesgoId]        BIGINT               NOT NULL,
        [Mitigable]             CHAR(1)              NOT NULL CONSTRAINT [DK_Riesgos_Mitigable] DEFAULT ('S'),
        [Causa]                 NVARCHAR(MAX)        NOT NULL,
        [Evento]                NVARCHAR(MAX)        NOT NULL,
        [Consecuencia]          NVARCHAR(MAX)        NOT NULL,
        [EscalaProbabilidadId]  BIGINT               NOT NULL,
        [EscalaImpactoId]       BIGINT               NOT NULL,
        [PuntajeCalculado]      DECIMAL(5,3)         NOT NULL,
        [UmbralRiesgoId]        BIGINT               NOT NULL,
        [NivelRiesgoId]         BIGINT               NOT NULL,
        [EstadoRiesgoId]        BIGINT               NOT NULL,
        [EstrategiaRiesgoId]    BIGINT               NULL,
        [ResponsableTexto]      NVARCHAR(150)        NULL,
        [FechaLimite]           DATE                 NULL,
        [EstadoValidacion]      NVARCHAR(20)         NULL,
        [UsuarioIdValidador]    BIGINT               NULL,
        [FechaValidacion]       DATE                 NULL,
        [ObservacionValidacion] NVARCHAR(MAX)        NULL,
        [UsuarioIdRechazo]      BIGINT               NULL,
        [FechaRechazo]          DATE                 NULL,
        [MotivoRechazo]         NVARCHAR(MAX)        NULL,
        [FechaRegistro]         DATE                 NOT NULL,
        [UsuarioIdRegistrador]  BIGINT               NOT NULL,
        [UsuarioIdActualizador] BIGINT               NULL,
        [FechaActualizacion]    DATE                 NULL,
        [Activo]                CHAR(1)              NOT NULL CONSTRAINT [DK_Riesgos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]       BIGINT               NULL,
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Riesgos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   BIGINT               NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]       INT                  NOT NULL CONSTRAINT [DK_Riesgos_VersionRegistro] DEFAULT (1),
        [Eliminado]             CHAR(1)              NOT NULL CONSTRAINT [DK_Riesgos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]    BIGINT               NULL,
        [FechaEliminacion]      DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Riesgos] PRIMARY KEY CLUSTERED ([RiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Riesgos_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_Riesgos_Mitigable] CHECK ([Mitigable] IN ('S','N')),
        CONSTRAINT [CK_Riesgos_EstadoValidacion] CHECK ([EstadoValidacion] IS NULL OR [EstadoValidacion] IN (N'Por validar',N'Validado',N'Observado')),
        CONSTRAINT [CK_Riesgos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Riesgos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[REL_RiesgoCategorias]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[REL_RiesgoCategorias] (
        [RiesgoId]            BIGINT            NOT NULL,
        [CategoriaRiesgoId]   BIGINT            NOT NULL,
        [UsuarioCreacion]     BIGINT            NULL,
        [FechaCreacion]       DATETIMEOFFSET(0) NOT NULL CONSTRAINT [DK_RiesgoCategorias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT            NULL,
        [FechaModificacion]   DATETIMEOFFSET(0) NULL,
        [Eliminado]           CHAR(1)           NOT NULL CONSTRAINT [DK_RiesgoCategorias_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT            NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0) NULL,
        CONSTRAINT [PK_RiesgoCategorias] PRIMARY KEY CLUSTERED ([RiesgoId], [CategoriaRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_RiesgoCategorias_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[HST_Riesgos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[HST_Riesgos] (
        [RiesgoHistorialId]    BIGINT IDENTITY(1,1) NOT NULL,
        [RiesgoId]             BIGINT               NOT NULL,
        [FechaEvento]          DATE                 NOT NULL,
        [EscalaProbabilidadId] BIGINT               NOT NULL,
        [EscalaImpactoId]      BIGINT               NOT NULL,
        [Puntaje]              DECIMAL(5,3)         NOT NULL,
        [UmbralRiesgoId]       BIGINT               NULL,
        [Nota]                 NVARCHAR(400)        NOT NULL,
        [UsuarioId]            BIGINT               NOT NULL,
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_RiesgoHistoriales_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_RiesgoHistoriales] PRIMARY KEY CLUSTERED ([RiesgoHistorialId]) WITH (FILLFACTOR = 80)
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_PlanAcciones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_PlanAcciones] (
        [PlanAccionId]        BIGINT IDENTITY(1,1) NOT NULL,
        [RiesgoId]            BIGINT               NOT NULL,
        [OrdenVisual]         SMALLINT             NOT NULL CONSTRAINT [DK_PlanAcciones_OrdenVisual] DEFAULT (1),
        [Descripcion]         NVARCHAR(MAX)        NOT NULL,
        [ResponsableTexto]    NVARCHAR(150)        NOT NULL,
        [FechaCompromiso]     DATE                 NULL,
        [AvancePct]           SMALLINT             NOT NULL CONSTRAINT [DK_PlanAcciones_AvancePct] DEFAULT (0),
        [EstadoAccion]        NVARCHAR(20)         NOT NULL CONSTRAINT [DK_PlanAcciones_EstadoAccion] DEFAULT (N'Pendiente'),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_PlanAcciones_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_PlanAcciones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_PlanAcciones_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_PlanAcciones_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_PlanAcciones] PRIMARY KEY CLUSTERED ([PlanAccionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_PlanAcciones_AvancePct] CHECK ([AvancePct] BETWEEN 0 AND 100),
        CONSTRAINT [CK_PlanAcciones_EstadoAccion] CHECK ([EstadoAccion] IN (N'Pendiente',N'En curso',N'Atendida')),
        CONSTRAINT [CK_PlanAcciones_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_PlanAcciones_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[REL_PlanAccionEvidencias]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[REL_PlanAccionEvidencias] (
        [PlanAccionEvidenciaId] BIGINT IDENTITY(1,1) NOT NULL,
        [PlanAccionId]          BIGINT               NOT NULL,
        [ArchivoId]             BIGINT               NOT NULL,
        [Comentario]            NVARCHAR(300)        NULL,
        [UsuarioId]             BIGINT               NOT NULL,
        [UsuarioCreacion]       BIGINT               NULL,
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_PlanAccionEvidencias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   BIGINT               NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        [Eliminado]             CHAR(1)              NOT NULL CONSTRAINT [DK_PlanAccionEvidencias_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]    BIGINT               NULL,
        [FechaEliminacion]      DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_PlanAccionEvidencias] PRIMARY KEY CLUSTERED ([PlanAccionEvidenciaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_PlanAccionEvidencias_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[GEN_RiesgoSugerencias]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[GEN_RiesgoSugerencias] (
        [RiesgoSugerenciaId]   BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(30)          NULL,
        [EtapasJson]           NVARCHAR(MAX)        NOT NULL CONSTRAINT [DK_RiesgoSugerencias_EtapasJson] DEFAULT (N'[]'),
        [ZonasJson]            NVARCHAR(MAX)        NOT NULL CONSTRAINT [DK_RiesgoSugerencias_ZonasJson] DEFAULT (N'[]'),
        [CategoriasJson]       NVARCHAR(MAX)        NOT NULL CONSTRAINT [DK_RiesgoSugerencias_CategoriasJson] DEFAULT (N'[]'),
        [Causa]                NVARCHAR(MAX)        NOT NULL,
        [Evento]               NVARCHAR(MAX)        NOT NULL,
        [Consecuencia]         NVARCHAR(MAX)        NOT NULL,
        [EscalaProbabilidadId] BIGINT               NOT NULL,
        [EscalaImpactoId]      BIGINT               NOT NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_RiesgoSugerencias_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_RiesgoSugerencias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_RiesgoSugerencias_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_RiesgoSugerencias_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_RiesgoSugerencias] PRIMARY KEY CLUSTERED ([RiesgoSugerenciaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_RiesgoSugerencias_EtapasJson] CHECK (ISJSON([EtapasJson]) = 1),
        CONSTRAINT [CK_RiesgoSugerencias_ZonasJson] CHECK (ISJSON([ZonasJson]) = 1),
        CONSTRAINT [CK_RiesgoSugerencias_CategoriasJson] CHECK (ISJSON([CategoriasJson]) = 1),
        CONSTRAINT [CK_RiesgoSugerencias_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_RiesgoSugerencias_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Compromisos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Compromisos] (
        [CompromisoId]        BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(20)          NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [TipoCompromiso]      NVARCHAR(20)         NOT NULL CONSTRAINT [DK_Compromisos_TipoCompromiso] DEFAULT (N'Compromiso'),
        [Problema]            NVARCHAR(MAX)        NOT NULL,
        [Decision]            NVARCHAR(MAX)        NOT NULL,
        [ResponsableTexto]    NVARCHAR(150)        NOT NULL,
        [FechaCompromiso]     DATE                 NOT NULL,
        [EstadoCompromiso]    NVARCHAR(20)         NOT NULL CONSTRAINT [DK_Compromisos_EstadoCompromiso] DEFAULT (N'Pendiente'),
        [FechaRegistro]       DATE                 NOT NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Compromisos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Compromisos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Compromisos_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Compromisos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Compromisos] PRIMARY KEY CLUSTERED ([CompromisoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Compromisos_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_Compromisos_TipoCompromiso] CHECK ([TipoCompromiso] IN (N'Compromiso',N'Contingencia')),
        CONSTRAINT [CK_Compromisos_EstadoCompromiso] CHECK ([EstadoCompromiso] IN (N'Pendiente',N'En curso',N'Cumplido')),
        CONSTRAINT [CK_Compromisos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Compromisos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[HST_Compromisos]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[HST_Compromisos] (
        [CompromisoHistorialId] BIGINT IDENTITY(1,1) NOT NULL,
        [CompromisoId]          BIGINT               NOT NULL,
        [EstadoAnterior]        NVARCHAR(20)         NULL,
        [EstadoNuevo]           NVARCHAR(20)         NOT NULL,
        [Comentario]            NVARCHAR(400)        NULL,
        [UsuarioId]             BIGINT               NOT NULL,
        [UsuarioCreacion]       BIGINT               NULL,
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CompromisoHistoriales_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   BIGINT               NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CompromisoHistoriales] PRIMARY KEY CLUSTERED ([CompromisoHistorialId]) WITH (FILLFACTOR = 80)
    );
END;
GO

IF OBJECT_ID(N'[App].[REL_CompromisoEvidencias]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[REL_CompromisoEvidencias] (
        [CompromisoEvidenciaId] BIGINT IDENTITY(1,1) NOT NULL,
        [CompromisoId]          BIGINT               NOT NULL,
        [ArchivoId]             BIGINT               NOT NULL,
        [UsuarioId]             BIGINT               NOT NULL,
        [UsuarioCreacion]       BIGINT               NULL,
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CompromisoEvidencias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   BIGINT               NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        [Eliminado]             CHAR(1)              NOT NULL CONSTRAINT [DK_CompromisoEvidencias_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]    BIGINT               NULL,
        [FechaEliminacion]      DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CompromisoEvidencias] PRIMARY KEY CLUSTERED ([CompromisoEvidenciaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_CompromisoEvidencias_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Alertas]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Alertas] (
        [AlertaId]            BIGINT IDENTITY(1,1) NOT NULL,
        [TipoAlertaId]        BIGINT               NOT NULL,
        [Severidad]           NVARCHAR(20)         NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [RiesgoId]            BIGINT               NULL,
        [PlanAccionId]        BIGINT               NULL,
        [HitoId]              BIGINT               NULL,
        [ContrasteFuenteId]   BIGINT               NULL,
        [Texto]               NVARCHAR(500)        NOT NULL,
        [Situacion]           NVARCHAR(200)        NOT NULL,
        [FechaReferencia]     DATE                 NULL,
        [FechaCorte]          DATE                 NOT NULL,
        [ClaveDeduplicacion]  VARCHAR(120)         NOT NULL,
        [Vigente]             CHAR(1)              NOT NULL CONSTRAINT [DK_Alertas_Vigente] DEFAULT ('S'),
        [FechaResolucion]          DATETIMEOFFSET(0)    NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Alertas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Alertas] PRIMARY KEY CLUSTERED ([AlertaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Alertas_ClaveDeduplicacion] UNIQUE ([ClaveDeduplicacion]),
        CONSTRAINT [CK_Alertas_Severidad] CHECK ([Severidad] IN (N'Crítica',N'Alta',N'Media')),
        CONSTRAINT [CK_Alertas_Vigente] CHECK ([Vigente] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Notificaciones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Notificaciones] (
        [NotificacionId]      BIGINT IDENTITY(1,1) NOT NULL,
        [AlertaId]            BIGINT               NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [Canal]               VARCHAR(20)          NOT NULL CONSTRAINT [DK_Notificaciones_Canal] DEFAULT ('IN_APP'),
        [Titulo]              NVARCHAR(200)        NOT NULL,
        [Cuerpo]              NVARCHAR(500)        NOT NULL,
        [FechaEnvio]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Notificaciones_FechaEnvio] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Notificaciones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Notificaciones] PRIMARY KEY CLUSTERED ([NotificacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_Notificaciones_Canal] CHECK ([Canal] IN ('IN_APP','EMAIL'))
    );
END;
GO

IF OBJECT_ID(N'[App].[REL_NotificacionLecturas]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[REL_NotificacionLecturas] (
        [NotificacionId]      BIGINT            NOT NULL,
        [UsuarioId]           BIGINT            NOT NULL,
        [FechaLectura]             DATETIMEOFFSET(0) NOT NULL CONSTRAINT [DK_NotificacionLecturas_FechaLectura] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioCreacion]     BIGINT            NULL,
        [FechaCreacion]       DATETIMEOFFSET(0) NOT NULL CONSTRAINT [DK_NotificacionLecturas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT            NULL,
        [FechaModificacion]   DATETIMEOFFSET(0) NULL,
        CONSTRAINT [PK_NotificacionLecturas] PRIMARY KEY CLUSTERED ([NotificacionId], [UsuarioId]) WITH (FILLFACTOR = 80)
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_GeneracionesAyudaMemoria] (
        [GeneracionAyudaMemoriaId] BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]        BIGINT               NOT NULL,
        [PlantillaDocumentoId]     BIGINT               NOT NULL,
        [TipoExportacionId]        BIGINT               NOT NULL,
        [FormatoReporteId]         BIGINT               NOT NULL,
        [CodigoVerificacion]       VARCHAR(40)          NOT NULL,
        [HashSha256]               CHAR(64)             NOT NULL,
        [FechaCorte]               DATE                 NOT NULL,
        [UsuarioId]                BIGINT               NOT NULL,
        [UsuarioCreacion]          BIGINT               NULL,
        [FechaCreacion]            DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_GeneracionesAyudaMemoria_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]      BIGINT               NULL,
        [FechaModificacion]        DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_GeneracionesAyudaMemoria] PRIMARY KEY CLUSTERED ([GeneracionAyudaMemoriaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_GeneracionesAyudaMemoria_CodigoVerificacion] UNIQUE ([CodigoVerificacion])
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Exportaciones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Exportaciones] (
        [ExportacionId]       BIGINT IDENTITY(1,1) NOT NULL,
        [CodigoVerificacion]  VARCHAR(40)          NOT NULL,
        [TipoExportacionId]   BIGINT               NOT NULL,
        [Etiqueta]            NVARCHAR(250)        NOT NULL,
        [FormatoReporteId]    BIGINT               NOT NULL,
        [FiltrosJson]         NVARCHAR(MAX)        NOT NULL CONSTRAINT [DK_Exportaciones_FiltrosJson] DEFAULT (N'{}'),
        [FilasExportadas]     INT                  NULL,
        [HashSha256]          CHAR(64)             NOT NULL,
        [FechaCorte]          DATE                 NOT NULL,
        [UnidadOrganicaId]    BIGINT               NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Exportaciones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Exportaciones] PRIMARY KEY CLUSTERED ([ExportacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Exportaciones_CodigoVerificacion] UNIQUE ([CodigoVerificacion]),
        CONSTRAINT [CK_Exportaciones_FiltrosJson] CHECK (ISJSON([FiltrosJson]) = 1)
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_CortesCerrados]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_CortesCerrados] (
        [CorteCerradoId]      BIGINT IDENTITY(1,1) NOT NULL,
        [TipoCorte]           VARCHAR(10)          NOT NULL,
        [PeriodoClave]        VARCHAR(10)          NOT NULL,
        [FechaApertura]       DATETIMEOFFSET(0)    NOT NULL,
        [FechaCierre]         DATETIMEOFFSET(0)    NOT NULL,
        [CerradoAutomatico]   CHAR(1)              NOT NULL CONSTRAINT [DK_CortesCerrados_CerradoAuto] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CortesCerrados_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CortesCerrados] PRIMARY KEY CLUSTERED ([CorteCerradoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_CortesCerrados_TipoPeriodo] UNIQUE ([TipoCorte], [PeriodoClave]),
        CONSTRAINT [CK_CortesCerrados_Tipo] CHECK ([TipoCorte] IN ('SEMANAL','MENSUAL')),
        CONSTRAINT [CK_CortesCerrados_CerradoAutomatico] CHECK ([CerradoAutomatico] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_ProyeccionesMensuales]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_ProyeccionesMensuales] (
        [ProyeccionMensualId]  BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]    BIGINT               NOT NULL,
        [AnioMes]              CHAR(7)              NOT NULL,
        [AvanceFisicoEsperado] DECIMAL(5,2)         NULL,
        [DevengadoProyectado]  DECIMAL(18,2)        NOT NULL CONSTRAINT [DK_ProyeccionesMensuales_Dev] DEFAULT (0),
        [FechaRegistro]        DATE                 NOT NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_ProyeccionesMensuales_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ProyeccionesMensuales_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_ProyeccionesMensuales_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_ProyeccionesMensuales_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ProyeccionesMensuales] PRIMARY KEY CLUSTERED ([ProyeccionMensualId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_ProyeccionesMensuales_AnioMes] CHECK ([AnioMes] LIKE '[12][0-9][0-9][0-9]-[01][0-9]'),
        CONSTRAINT [CK_ProyeccionesMensuales_Avance] CHECK ([AvanceFisicoEsperado] IS NULL OR [AvanceFisicoEsperado] BETWEEN 0 AND 100),
        CONSTRAINT [CK_ProyeccionesMensuales_Dev] CHECK ([DevengadoProyectado] >= 0),
        CONSTRAINT [CK_ProyeccionesMensuales_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ProyeccionesMensuales_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_ProyeccionMensualSemanas]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_ProyeccionMensualSemanas] (
        [ProyeccionSemanaId]   BIGINT IDENTITY(1,1) NOT NULL,
        [ProyeccionMensualId]  BIGINT               NOT NULL,
        [FechaCorteSemanal]    DATE                 NOT NULL,
        [AvanceFisicoEsperado] DECIMAL(5,2)         NULL,
        [HitoActividadClave]   NVARCHAR(300)        NOT NULL,
        [OrdenSemana]          TINYINT              NOT NULL,
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ProyeccionMensualSemanas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ProyeccionMensualSemanas] PRIMARY KEY CLUSTERED ([ProyeccionSemanaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_ProyeccionMensualSemanas_Orden] UNIQUE ([ProyeccionMensualId], [OrdenSemana]),
        CONSTRAINT [CK_ProyeccionMensualSemanas_Avance] CHECK ([AvanceFisicoEsperado] IS NULL OR [AvanceFisicoEsperado] BETWEEN 0 AND 100)
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_CartasFianza]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_CartasFianza] (
        [CartaFianzaId]       BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [TipoCartaFianza]     NVARCHAR(60)         NOT NULL,
        [OrigenGarantia]      NVARCHAR(40)         NOT NULL,
        [EmpresaEmisora]      NVARCHAR(200)        NOT NULL,
        [Monto]               DECIMAL(18,2)        NOT NULL,
        [FechaVencimiento]    DATE                 NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_CartasFianza_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CartasFianza_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_CartasFianza_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_CartasFianza_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CartasFianza] PRIMARY KEY CLUSTERED ([CartaFianzaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_CartasFianza_Monto] CHECK ([Monto] >= 0),
        CONSTRAINT [CK_CartasFianza_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_CartasFianza_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_Valorizaciones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_Valorizaciones] (
        [ValorizacionId]      BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [NumeroValorizacion]  INT                  NOT NULL,
        [PeriodoEtiqueta]     NVARCHAR(30)         NOT NULL,
        [Monto]               DECIMAL(18,2)        NOT NULL,
        [EstadoValorizacion]  VARCHAR(20)          NOT NULL,
        [FechaPago]           DATE                 NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Valorizaciones_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Valorizaciones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Valorizaciones_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Valorizaciones_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Valorizaciones] PRIMARY KEY CLUSTERED ([ValorizacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_Valorizaciones_Monto] CHECK ([Monto] >= 0),
        CONSTRAINT [CK_Valorizaciones_Estado] CHECK ([EstadoValorizacion] IN ('PAGADA','EN_TRAMITE')),
        CONSTRAINT [CK_Valorizaciones_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Valorizaciones_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_DestrabeFichas]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_DestrabeFichas] (
        [DestrabeFichaId]         BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]       BIGINT               NOT NULL,
        [Cui]                     NVARCHAR(20)         NOT NULL,
        [EstadoObra]              NVARCHAR(30)         NOT NULL CONSTRAINT [DF_DestrabeFichas_EstadoObra] DEFAULT (N'Paralizada'),
        [SubEstado]               NVARCHAR(120)        NULL,
        [Motivo]                  NVARCHAR(500)        NULL,
        [HitoActual]              NVARCHAR(120)        NULL,
        [FechaParalizacion]       NVARCHAR(30)         NULL,
        [FechaEstimadaDestrabe]   NVARCHAR(30)         NULL,
        [EstadoSituacional]       NVARCHAR(1000)       NULL,
        [AccionesDestrabe]        NVARCHAR(1000)       NULL,
        [AccionesReactivacion]    NVARCHAR(1000)       NULL,
        [Responsable]             NVARCHAR(200)        NULL,
        [PresupuestoNecesario2027] DECIMAL(18,2)       NULL,
        [Apm2027]                 DECIMAL(18,2)        NULL,
        [ProcesoSeleccionJson]    NVARCHAR(MAX)        NULL,
        [MotivoInclusionRetiro]   NVARCHAR(500)        NULL,
        [FechaActualizacion]      DATE                 NOT NULL,
        [Activo]                  CHAR(1)              NOT NULL CONSTRAINT [DF_DestrabeFichas_Activo] DEFAULT ('S'),
        [Eliminado]               CHAR(1)              NOT NULL CONSTRAINT [DF_DestrabeFichas_Eliminado] DEFAULT ('N'),
        [UsuarioCreacion]         BIGINT               NULL,
        [FechaCreacion]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DF_DestrabeFichas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]     BIGINT               NULL,
        [FechaModificacion]       DATETIMEOFFSET(0)    NULL,
        [UsuarioEliminacion]      BIGINT               NULL,
        [FechaEliminacion]        DATETIMEOFFSET(0)    NULL,
        [Version]                 INT                  NOT NULL CONSTRAINT [DF_DestrabeFichas_Version] DEFAULT (1),
        CONSTRAINT [PK_TRS_DestrabeFichas] PRIMARY KEY CLUSTERED ([DestrabeFichaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_DestrabeFichas_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_DestrabeFichas_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[App].[TRS_DestrabeCargas]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[TRS_DestrabeCargas] (
        [DestrabeCargaId]         BIGINT IDENTITY(1,1) NOT NULL,
        [ArchivoNombre]           NVARCHAR(260)        NOT NULL,
        [HojaNombre]              NVARCHAR(120)        NOT NULL,
        [UsuarioNombre]           NVARCHAR(200)        NOT NULL,
        [TotalFilas]              INT                  NOT NULL,
        [FilasAplicadas]          INT                  NOT NULL,
        [FilasOmitidas]           INT                  NOT NULL,
        [FechaCarga]              DATETIMEOFFSET(0)    NOT NULL,
        [UsuarioCreacion]         BIGINT               NULL,
        [FechaCreacion]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DF_DestrabeCargas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]     BIGINT               NULL,
        [FechaModificacion]       DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_TRS_DestrabeCargas] PRIMARY KEY CLUSTERED ([DestrabeCargaId]) WITH (FILLFACTOR = 80)
    );
END;
GO

-- [Aud]
IF OBJECT_ID(N'[Aud].[AUD_Eventos]', N'U') IS NULL
BEGIN
    CREATE TABLE [Aud].[AUD_Eventos] (
        [EventoId]            BIGINT IDENTITY(1,1) NOT NULL,
        [CorrelacionId]       UNIQUEIDENTIFIER     NOT NULL,
        [UsuarioId]           BIGINT               NULL,
        [UsuarioCorreo]       NVARCHAR(180)        NULL,
        [IpOrigen]            VARCHAR(45)          NULL,
        [AgenteNavegador]     NVARCHAR(400)        NULL,
        [EsquemaEntidad]      VARCHAR(30)          NOT NULL,
        [NombreEntidad]       VARCHAR(80)          NOT NULL,
        [EntidadId]           VARCHAR(80)          NOT NULL,
        [Accion]              VARCHAR(40)          NOT NULL,
        [ValoresAntesJson]    NVARCHAR(MAX)        NULL,
        [ValoresDespuesJson]  NVARCHAR(MAX)        NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Eventos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Eventos] PRIMARY KEY CLUSTERED ([EventoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_Eventos_ValoresAntesJson] CHECK ([ValoresAntesJson] IS NULL OR ISJSON([ValoresAntesJson]) = 1),
        CONSTRAINT [CK_Eventos_ValoresDespuesJson] CHECK ([ValoresDespuesJson] IS NULL OR ISJSON([ValoresDespuesJson]) = 1)
    );
END;
GO

IF OBJECT_ID(N'[Aud].[AUD_Sesiones]', N'U') IS NULL
BEGIN
    CREATE TABLE [Aud].[AUD_Sesiones] (
        [SesionAuditoriaId]   BIGINT IDENTITY(1,1) NOT NULL,
        [UsuarioId]           BIGINT               NULL,
        [CorreoIntento]       NVARCHAR(180)        NOT NULL,
        [EventoSesion]        VARCHAR(30)          NOT NULL,
        [IpOrigen]            VARCHAR(45)          NULL,
        [AgenteNavegador]     NVARCHAR(400)        NULL,
        [Detalle]             NVARCHAR(300)        NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_SesionAuditorias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_SesionAuditorias] PRIMARY KEY CLUSTERED ([SesionAuditoriaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_SesionAuditorias_EventoSesion] CHECK ([EventoSesion] IN ('LOGIN_OK','LOGIN_FAIL','LOGOUT','TOKEN_REFRESH','SESSION_REVOKED'))
    );
END;
GO

IF OBJECT_ID(N'[Aud].[AUD_AccesosDenegados]', N'U') IS NULL
BEGIN
    CREATE TABLE [Aud].[AUD_AccesosDenegados] (
        [AccesoDenegadoId]    BIGINT IDENTITY(1,1) NOT NULL,
        [CorrelacionId]       UNIQUEIDENTIFIER     NOT NULL,
        [UsuarioId]           BIGINT               NULL,
        [RutaEndpoint]        VARCHAR(250)         NOT NULL,
        [MetodoHttp]          VARCHAR(10)          NOT NULL,
        [PermisoFaltante]     VARCHAR(80)          NULL,
        [IpOrigen]            VARCHAR(45)          NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_AccesosDenegados_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_AccesosDenegados] PRIMARY KEY CLUSTERED ([AccesoDenegadoId]) WITH (FILLFACTOR = 80)
    );
END;
GO

