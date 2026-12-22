-- 02_CreateTables_Sec_Cfg.sql | BD_SIGEPIR
USE [BD_SIGEPIR];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

-- [Sec]
IF OBJECT_ID(N'[Sec].[MAE_UnidadesOrganicas]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[MAE_UnidadesOrganicas] (
        [UnidadOrganicaId]      BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]                VARCHAR(30)          NOT NULL,
        [Nombre]                NVARCHAR(150)        NOT NULL,
        [Sigla]                 NVARCHAR(30)         NOT NULL,
        [TipoUnidadId]          BIGINT               NOT NULL,
        [UnidadOrganicaIdPadre] BIGINT               NULL,
        [EsUnidadConsulta]      CHAR(1)              NOT NULL CONSTRAINT [DK_UnidadesOrganicas_EsUnidadConsulta] DEFAULT ('N'),
        [Activo]                CHAR(1)              NOT NULL CONSTRAINT [DK_UnidadesOrganicas_Activo] DEFAULT ('S'),
        [UsuarioCreacion]       BIGINT               NULL,
        [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_UnidadesOrganicas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]   BIGINT               NULL,
        [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]       INT                  NOT NULL CONSTRAINT [DK_UnidadesOrganicas_VersionRegistro] DEFAULT (1),
        [Eliminado]             CHAR(1)              NOT NULL CONSTRAINT [DK_UnidadesOrganicas_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]    BIGINT               NULL,
        [FechaEliminacion]      DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_UnidadesOrganicas] PRIMARY KEY CLUSTERED ([UnidadOrganicaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_UnidadesOrganicas_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_UnidadesOrganicas_EsUnidadConsulta] CHECK ([EsUnidadConsulta] IN ('S','N')),
        CONSTRAINT [CK_UnidadesOrganicas_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_UnidadesOrganicas_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[MAE_Usuarios]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[MAE_Usuarios] (
        [UsuarioId]           BIGINT IDENTITY(1,1) NOT NULL,
        [CodigoExterno]       VARCHAR(100)         NULL,
        [Correo]              NVARCHAR(180)        NOT NULL,
        [NombreCompleto]      NVARCHAR(180)        NOT NULL,
        [Cargo]               NVARCHAR(150)        NOT NULL,
        [UnidadOrganicaId]    BIGINT               NOT NULL,
        [Subunidad]           NVARCHAR(180)        NULL,
        [EsValidador]         CHAR(1)              NOT NULL CONSTRAINT [DK_Usuarios_EsValidador] DEFAULT ('N'),
        [EsCoordinador]       CHAR(1)              NOT NULL CONSTRAINT [DK_Usuarios_EsCoordinador] DEFAULT ('N'),
        [OcultoSelector]      CHAR(1)              NOT NULL CONSTRAINT [DK_Usuarios_OcultoSelector] DEFAULT ('N'),
        [PreferenciaNav]      VARCHAR(15)          NOT NULL CONSTRAINT [DK_Usuarios_PreferenciaNav] DEFAULT ('fijo'),
        [HashContrasena]      VARCHAR(255)         NULL,
        [FechaUltimoAcceso]      DATETIMEOFFSET(0)    NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Usuarios_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Usuarios_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Usuarios_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Usuarios_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Usuarios] PRIMARY KEY CLUSTERED ([UsuarioId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Usuarios_Correo] UNIQUE ([Correo]),
        CONSTRAINT [CK_Usuarios_EsValidador] CHECK ([EsValidador] IN ('S','N')),
        CONSTRAINT [CK_Usuarios_EsCoordinador] CHECK ([EsCoordinador] IN ('S','N')),
        CONSTRAINT [CK_Usuarios_OcultoSelector] CHECK ([OcultoSelector] IN ('S','N')),
        CONSTRAINT [CK_Usuarios_PreferenciaNav] CHECK ([PreferenciaNav] IN ('fijo','iconos','oculto')),
        CONSTRAINT [CK_Usuarios_Correo] CHECK ([Correo] LIKE N'%_@_%._%'),
        CONSTRAINT [CK_Usuarios_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Usuarios_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[GEN_PoliticasContrasena]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[GEN_PoliticasContrasena] (
        [PoliticaContrasenaId] BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(30)          NOT NULL,
        [Descripcion]          NVARCHAR(150)        NOT NULL,
        [LongitudMinima]       INT                  NOT NULL CONSTRAINT [DK_PoliticasContrasena_LongitudMinima] DEFAULT (10),
        [RequiereMayuscula]    CHAR(1)              NOT NULL CONSTRAINT [DK_PoliticasContrasena_RequiereMayuscula] DEFAULT ('S'),
        [RequiereNumero]       CHAR(1)              NOT NULL CONSTRAINT [DK_PoliticasContrasena_RequiereNumero] DEFAULT ('S'),
        [RequiereSimbolo]      CHAR(1)              NOT NULL CONSTRAINT [DK_PoliticasContrasena_RequiereSimbolo] DEFAULT ('S'),
        [CaducidadDias]        INT                  NOT NULL CONSTRAINT [DK_PoliticasContrasena_CaducidadDias] DEFAULT (90),
        [MaxIntentosFallidos]  INT                  NOT NULL CONSTRAINT [DK_PoliticasContrasena_MaxIntentosFallidos] DEFAULT (5),
        [BloqueoMinutos]       INT                  NOT NULL CONSTRAINT [DK_PoliticasContrasena_BloqueoMinutos] DEFAULT (15),
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_PoliticasContrasena_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_PoliticasContrasena_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_PoliticasContrasena_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_PoliticasContrasena_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_PoliticasContrasena] PRIMARY KEY CLUSTERED ([PoliticaContrasenaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_PoliticasContrasena_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_PoliticasContrasena_LongitudMinima] CHECK ([LongitudMinima] >= 8),
        CONSTRAINT [CK_PoliticasContrasena_RequiereMayuscula] CHECK ([RequiereMayuscula] IN ('S','N')),
        CONSTRAINT [CK_PoliticasContrasena_RequiereNumero] CHECK ([RequiereNumero] IN ('S','N')),
        CONSTRAINT [CK_PoliticasContrasena_RequiereSimbolo] CHECK ([RequiereSimbolo] IN ('S','N')),
        CONSTRAINT [CK_PoliticasContrasena_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_PoliticasContrasena_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[MAE_Roles]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[MAE_Roles] (
        [RolId]                BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(40)          NOT NULL,
        [CodigoFront]          VARCHAR(10)          NOT NULL,
        [Nombre]               NVARCHAR(100)        NOT NULL,
        [Descripcion]          NVARCHAR(300)        NULL,
        [AlcanceDefecto]       VARCHAR(20)          NOT NULL,
        [PoliticaContrasenaId] BIGINT               NOT NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_Roles_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Roles_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_Roles_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_Roles_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED ([RolId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Roles_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_Roles_AlcanceDefecto] CHECK ([AlcanceDefecto] IN ('PROPIO','UNIDAD','TODO')),
        CONSTRAINT [CK_Roles_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Roles_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[MAE_Permisos]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[MAE_Permisos] (
        [PermisoId]           BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(80)          NOT NULL,
        [Modulo]              VARCHAR(50)          NOT NULL,
        [Descripcion]         NVARCHAR(250)        NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Permisos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Permisos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Permisos_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Permisos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Permisos] PRIMARY KEY CLUSTERED ([PermisoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Permisos_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_Permisos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Permisos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[REL_RolPermisos]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[REL_RolPermisos] (
        [RolPermisoId]        BIGINT IDENTITY(1,1) NOT NULL,
        [RolId]               BIGINT               NOT NULL,
        [PermisoId]           BIGINT               NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_RolPermisos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_RolPermisos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_RolPermisos_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_RolPermisos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_RolPermisos] PRIMARY KEY CLUSTERED ([RolPermisoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_RolPermisos_RolIdPermisoId] UNIQUE ([RolId], [PermisoId]),
        CONSTRAINT [CK_RolPermisos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_RolPermisos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[REL_UsuarioRoles]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[REL_UsuarioRoles] (
        [UsuarioRolId]        BIGINT IDENTITY(1,1) NOT NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [RolId]               BIGINT               NOT NULL,
        [FechaInicioVigencia]        DATE                 NOT NULL CONSTRAINT [DK_UsuarioRoles_FechaInicioVigencia] DEFAULT (CAST(SYSDATETIMEOFFSET() AS DATE)),
        [FechaFinVigencia]        DATE                 NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_UsuarioRoles_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_UsuarioRoles_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_UsuarioRoles_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_UsuarioRoles_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_UsuarioRoles] PRIMARY KEY CLUSTERED ([UsuarioRolId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_UsuarioRoles_UsuarioIdRolId] UNIQUE ([UsuarioId], [RolId]),
        CONSTRAINT [CK_UsuarioRoles_Vigencia] CHECK ([FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]),
        CONSTRAINT [CK_UsuarioRoles_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_UsuarioRoles_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[REL_UsuarioUnidades]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[REL_UsuarioUnidades] (
        [UsuarioUnidadId]     BIGINT IDENTITY(1,1) NOT NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [UnidadOrganicaId]    BIGINT               NOT NULL,
        [Alcance]             VARCHAR(20)          NOT NULL,
        [PuedeValidar]        CHAR(1)              NOT NULL CONSTRAINT [DK_UsuarioUnidades_PuedeValidar] DEFAULT ('N'),
        [FechaFinVigencia]        DATE                 NULL,
        [EsSoloLectura]       CHAR(1)              NOT NULL CONSTRAINT [DK_UsuarioUnidades_EsSoloLectura] DEFAULT ('N'),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_UsuarioUnidades_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_UsuarioUnidades_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_UsuarioUnidades_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_UsuarioUnidades_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_UsuarioUnidades] PRIMARY KEY CLUSTERED ([UsuarioUnidadId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_UsuarioUnidades_UsuarioIdUnidadOrganicaId] UNIQUE ([UsuarioId], [UnidadOrganicaId]),
        CONSTRAINT [CK_UsuarioUnidades_Alcance] CHECK ([Alcance] IN ('PROPIO','UNIDAD','TODO')),
        CONSTRAINT [CK_UsuarioUnidades_PuedeValidar] CHECK ([PuedeValidar] IN ('S','N')),
        CONSTRAINT [CK_UsuarioUnidades_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_UsuarioUnidades_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL)),
        CONSTRAINT [CK_UsuarioUnidades_EsSoloLectura] CHECK ([EsSoloLectura] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[MAE_Menus]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[MAE_Menus] (
        [MenuId]              BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(50)          NOT NULL,
        [Seccion]             NVARCHAR(40)         NOT NULL,
        [Etiqueta]            NVARCHAR(100)        NOT NULL,
        [Ruta]                VARCHAR(150)         NOT NULL,
        [Icono]               VARCHAR(50)          NOT NULL,
        [ClaseIcono]          VARCHAR(80)          NULL,
        [TipoBadge]           VARCHAR(20)          NULL,
        [MenuIdPadre]         BIGINT               NULL,
        [PermisoId]           BIGINT               NULL,
        [OrdenVisual]         INT                  NOT NULL CONSTRAINT [DK_Menus_OrdenVisual] DEFAULT (10),
        [VisibleDefecto]      CHAR(1)              NOT NULL CONSTRAINT [DK_Menus_VisibleDefecto] DEFAULT ('S'),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Menus_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Menus_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Menus_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Menus_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Menus] PRIMARY KEY CLUSTERED ([MenuId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Menus_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_Menus_TipoBadge] CHECK ([TipoBadge] IS NULL OR [TipoBadge] IN ('seg','alertas','validar','equipo')),
        CONSTRAINT [CK_Menus_VisibleDefecto] CHECK ([VisibleDefecto] IN ('S','N')),
        CONSTRAINT [CK_Menus_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Menus_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Sec].[TRS_Sesiones]', N'U') IS NULL
BEGIN
    CREATE TABLE [Sec].[TRS_Sesiones] (
        [SesionId]            BIGINT IDENTITY(1,1) NOT NULL,
        [UsuarioId]           BIGINT               NOT NULL,
        [TokenHash]           CHAR(64)             NOT NULL,
        [IpOrigen]            VARCHAR(45)          NULL,
        [AgenteNavegador]     NVARCHAR(400)        NULL,
        [FechaEmision]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Sesiones_FechaEmision] DEFAULT (SYSDATETIMEOFFSET()),
        [FechaExpiracion]            DATETIMEOFFSET(0)    NOT NULL,
        [FechaRevocacion]          DATETIMEOFFSET(0)    NULL,
        [MotivoRevocacion]    NVARCHAR(100)        NULL,
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Sesiones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Sesiones] PRIMARY KEY CLUSTERED ([SesionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Sesiones_TokenHash] UNIQUE ([TokenHash])
    );
END;
GO

-- [Cfg]
IF OBJECT_ID(N'[Cfg].[MAE_TiposUnidad]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_TiposUnidad] (
        [TipoUnidadId]        BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Descripcion]         NVARCHAR(120)        NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_TiposUnidad_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_TiposUnidad_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_TiposUnidad_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_TiposUnidad_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_TiposUnidad] PRIMARY KEY CLUSTERED ([TipoUnidadId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_TiposUnidad_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_TiposUnidad_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_TiposUnidad_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_TiposUnidad_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_TiposUnidad_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_Ubigeos]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_Ubigeos] (
        [UbigeoId]            BIGINT IDENTITY(1,1) NOT NULL,
        [CodigoUbigeo]        CHAR(6)              NOT NULL,
        [Departamento]        NVARCHAR(80)         NOT NULL,
        [Provincia]           NVARCHAR(80)         NOT NULL,
        [Distrito]            NVARCHAR(100)        NOT NULL,
        [ZonaGeografica]      NVARCHAR(20)         NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Ubigeos_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Ubigeos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Ubigeos_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Ubigeos_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Ubigeos] PRIMARY KEY CLUSTERED ([UbigeoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Ubigeos_CodigoUbigeo] UNIQUE ([CodigoUbigeo]),
        CONSTRAINT [CK_Ubigeos_CodigoUbigeo] CHECK ([CodigoUbigeo] NOT LIKE '%[^0-9]%'),
        CONSTRAINT [CK_Ubigeos_ZonaGeografica] CHECK ([ZonaGeografica] IN (N'COSTA',N'SIERRA',N'SELVA')),
        CONSTRAINT [CK_Ubigeos_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Ubigeos_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EtapasProyecto]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EtapasProyecto] (
        [EtapaProyectoId]     BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(40)          NOT NULL,
        [Descripcion]         NVARCHAR(120)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL CONSTRAINT [DK_EtapasProyecto_OrdenVisual] DEFAULT (10),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_EtapasProyecto_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EtapasProyecto_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_EtapasProyecto_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_EtapasProyecto_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EtapasProyecto] PRIMARY KEY CLUSTERED ([EtapaProyectoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EtapasProyecto_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EtapasProyecto_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_EtapasProyecto_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_EtapasProyecto_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EtapasProyecto_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_ModalidadesEjecucion]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_ModalidadesEjecucion] (
        [ModalidadEjecucionId] BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(40)          NOT NULL,
        [Descripcion]          NVARCHAR(120)        NOT NULL,
        [OrdenVisual]          INT                  NOT NULL CONSTRAINT [DK_ModalidadesEjecucion_OrdenVisual] DEFAULT (10),
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_ModalidadesEjecucion_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ModalidadesEjecucion_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_ModalidadesEjecucion_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_ModalidadesEjecucion_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ModalidadesEjecucion] PRIMARY KEY CLUSTERED ([ModalidadEjecucionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_ModalidadesEjecucion_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_ModalidadesEjecucion_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_ModalidadesEjecucion_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_ModalidadesEjecucion_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ModalidadesEjecucion_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EstadosProyecto]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EstadosProyecto] (
        [EstadoProyectoId]    BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(40)          NOT NULL,
        [Descripcion]         NVARCHAR(120)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL CONSTRAINT [DK_EstadosProyecto_OrdenVisual] DEFAULT (10),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosProyecto_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EstadosProyecto_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_EstadosProyecto_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosProyecto_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EstadosProyecto] PRIMARY KEY CLUSTERED ([EstadoProyectoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EstadosProyecto_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EstadosProyecto_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_EstadosProyecto_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_EstadosProyecto_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EstadosProyecto_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_MetasPriorizadas]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_MetasPriorizadas] (
        [MetaPriorizadaId]    BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(40)          NOT NULL,
        [Descripcion]         NVARCHAR(180)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL CONSTRAINT [DK_MetasPriorizadas_OrdenVisual] DEFAULT (10),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_MetasPriorizadas_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_MetasPriorizadas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_MetasPriorizadas_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_MetasPriorizadas_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_MetasPriorizadas] PRIMARY KEY CLUSTERED ([MetaPriorizadaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_MetasPriorizadas_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_MetasPriorizadas_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_MetasPriorizadas_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_MetasPriorizadas_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_MetasPriorizadas_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_CategoriasRiesgo]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_CategoriasRiesgo] (
        [CategoriaRiesgoId]   BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(50)          NOT NULL,
        [Descripcion]         NVARCHAR(120)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL CONSTRAINT [DK_CategoriasRiesgo_OrdenVisual] DEFAULT (10),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_CategoriasRiesgo_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CategoriasRiesgo_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_CategoriasRiesgo_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_CategoriasRiesgo_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CategoriasRiesgo] PRIMARY KEY CLUSTERED ([CategoriaRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_CategoriasRiesgo_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_CategoriasRiesgo_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_CategoriasRiesgo_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_CategoriasRiesgo_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_CategoriasRiesgo_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EscalasProbabilidad]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EscalasProbabilidad] (
        [EscalaProbabilidadId] BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(30)          NOT NULL,
        [Etiqueta]             NVARCHAR(40)         NOT NULL,
        [ValorNumerico]        DECIMAL(5,3)         NOT NULL,
        [ValorOeceBase]        DECIMAL(5,3)         NOT NULL,
        [OrdenVisual]          INT                  NOT NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_EscalasProbabilidad_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EscalasProbabilidad_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_EscalasProbabilidad_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_EscalasProbabilidad_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EscalasProbabilidad] PRIMARY KEY CLUSTERED ([EscalaProbabilidadId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EscalasProbabilidad_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EscalasProbabilidad_Etiqueta] UNIQUE ([Etiqueta]),
        CONSTRAINT [CK_EscalasProbabilidad_ValorNumerico] CHECK ([ValorNumerico] > 0 AND [ValorNumerico] <= 1),
        CONSTRAINT [CK_EscalasProbabilidad_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EscalasProbabilidad_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EscalasImpacto]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EscalasImpacto] (
        [EscalaImpactoId]     BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Etiqueta]            NVARCHAR(40)         NOT NULL,
        [ValorNumerico]       DECIMAL(5,3)         NOT NULL,
        [ValorOeceBase]       DECIMAL(5,3)         NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_EscalasImpacto_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EscalasImpacto_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_EscalasImpacto_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_EscalasImpacto_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EscalasImpacto] PRIMARY KEY CLUSTERED ([EscalaImpactoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EscalasImpacto_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EscalasImpacto_Etiqueta] UNIQUE ([Etiqueta]),
        CONSTRAINT [CK_EscalasImpacto_ValorNumerico] CHECK ([ValorNumerico] > 0 AND [ValorNumerico] <= 1),
        CONSTRAINT [CK_EscalasImpacto_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EscalasImpacto_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_NivelesRiesgo]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_NivelesRiesgo] (
        [NivelRiesgoId]       BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Descripcion]         NVARCHAR(40)         NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_NivelesRiesgo_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_NivelesRiesgo_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_NivelesRiesgo_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_NivelesRiesgo_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_NivelesRiesgo] PRIMARY KEY CLUSTERED ([NivelRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_NivelesRiesgo_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_NivelesRiesgo_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_NivelesRiesgo_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_NivelesRiesgo_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_NivelesRiesgo_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EstadosRiesgo]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EstadosRiesgo] (
        [EstadoRiesgoId]      BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Descripcion]         NVARCHAR(50)         NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosRiesgo_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EstadosRiesgo_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_EstadosRiesgo_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosRiesgo_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EstadosRiesgo] PRIMARY KEY CLUSTERED ([EstadoRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EstadosRiesgo_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EstadosRiesgo_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_EstadosRiesgo_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_EstadosRiesgo_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EstadosRiesgo_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EstrategiasRiesgo]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EstrategiasRiesgo] (
        [EstrategiaRiesgoId]  BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Descripcion]         NVARCHAR(50)         NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_EstrategiasRiesgo_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EstrategiasRiesgo_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_EstrategiasRiesgo_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_EstrategiasRiesgo_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EstrategiasRiesgo] PRIMARY KEY CLUSTERED ([EstrategiaRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EstrategiasRiesgo_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EstrategiasRiesgo_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_EstrategiasRiesgo_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_EstrategiasRiesgo_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EstrategiasRiesgo_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_ComponentesObra]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_ComponentesObra] (
        [ComponenteObraId]    BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(40)          NOT NULL,
        [Descripcion]         NVARCHAR(100)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_ComponentesObra_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ComponentesObra_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_ComponentesObra_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_ComponentesObra_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ComponentesObra] PRIMARY KEY CLUSTERED ([ComponenteObraId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_ComponentesObra_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_ComponentesObra_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_ComponentesObra_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_ComponentesObra_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ComponentesObra_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_OrigenesRiesgo]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_OrigenesRiesgo] (
        [OrigenRiesgoId]      BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(40)          NOT NULL,
        [Descripcion]         NVARCHAR(100)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_OrigenesRiesgo_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_OrigenesRiesgo_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_OrigenesRiesgo_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_OrigenesRiesgo_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_OrigenesRiesgo] PRIMARY KEY CLUSTERED ([OrigenRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_OrigenesRiesgo_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_OrigenesRiesgo_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_OrigenesRiesgo_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_OrigenesRiesgo_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_OrigenesRiesgo_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_TiposAlerta]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_TiposAlerta] (
        [TipoAlertaId]        BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(10)          NOT NULL,
        [Titulo]              NVARCHAR(150)        NOT NULL,
        [Descripcion]         NVARCHAR(400)        NOT NULL,
        [SeveridadDefecto]    NVARCHAR(20)         NOT NULL,
        [ImplementadaFront]   CHAR(1)              NOT NULL CONSTRAINT [DK_TiposAlerta_ImplementadaFront] DEFAULT ('S'),
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_TiposAlerta_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_TiposAlerta_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_TiposAlerta_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_TiposAlerta_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_TiposAlerta] PRIMARY KEY CLUSTERED ([TipoAlertaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_TiposAlerta_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_TiposAlerta_SeveridadDefecto] CHECK ([SeveridadDefecto] IN (N'Crítica',N'Alta',N'Media')),
        CONSTRAINT [CK_TiposAlerta_ImplementadaFront] CHECK ([ImplementadaFront] IN ('S','N')),
        CONSTRAINT [CK_TiposAlerta_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_TiposAlerta_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_TiposEvidencia]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_TiposEvidencia] (
        [TipoEvidenciaId]     BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(40)          NOT NULL,
        [Descripcion]         NVARCHAR(120)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_TiposEvidencia_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_TiposEvidencia_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_TiposEvidencia_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_TiposEvidencia_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_TiposEvidencia] PRIMARY KEY CLUSTERED ([TipoEvidenciaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_TiposEvidencia_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_TiposEvidencia_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_TiposEvidencia_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_TiposEvidencia_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_TiposEvidencia_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_FormatosReporte]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_FormatosReporte] (
        [FormatoReporteId]    BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Descripcion]         NVARCHAR(80)         NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_FormatosReporte_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_FormatosReporte_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_FormatosReporte_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_FormatosReporte_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_FormatosReporte] PRIMARY KEY CLUSTERED ([FormatoReporteId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_FormatosReporte_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_FormatosReporte_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_FormatosReporte_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_FormatosReporte_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_FormatosReporte_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_TiposExportacion]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_TiposExportacion] (
        [TipoExportacionId]   BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(10)          NOT NULL,
        [Descripcion]         NVARCHAR(120)        NOT NULL,
        [OrdenVisual]         INT                  NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_TiposExportacion_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_TiposExportacion_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_TiposExportacion_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_TiposExportacion_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_TiposExportacion] PRIMARY KEY CLUSTERED ([TipoExportacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_TiposExportacion_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_TiposExportacion_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_TiposExportacion_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_TiposExportacion_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_TiposExportacion_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_MecanismosFuente]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_MecanismosFuente] (
        [MecanismoFuenteId]   BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(40)          NOT NULL,
        [Descripcion]         NVARCHAR(120)        NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_MecanismosFuente_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_MecanismosFuente_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_MecanismosFuente_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_MecanismosFuente_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_MecanismosFuente] PRIMARY KEY CLUSTERED ([MecanismoFuenteId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_MecanismosFuente_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_MecanismosFuente_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_MecanismosFuente_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_MecanismosFuente_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_MecanismosFuente_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EstadosLote]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EstadosLote] (
        [EstadoLoteId]        BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [Descripcion]         NVARCHAR(80)         NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosLote_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EstadosLote_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_EstadosLote_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosLote_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EstadosLote] PRIMARY KEY CLUSTERED ([EstadoLoteId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EstadosLote_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EstadosLote_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_EstadosLote_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_EstadosLote_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EstadosLote_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_EstadosConciliacion]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_EstadosConciliacion] (
        [EstadoConciliacionId] BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(30)          NOT NULL,
        [Descripcion]          NVARCHAR(80)         NOT NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosConciliacion_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_EstadosConciliacion_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_EstadosConciliacion_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_EstadosConciliacion_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_EstadosConciliacion] PRIMARY KEY CLUSTERED ([EstadoConciliacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_EstadosConciliacion_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_EstadosConciliacion_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_EstadosConciliacion_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_EstadosConciliacion_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_EstadosConciliacion_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[MAE_AccionesPriorizacion]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[MAE_AccionesPriorizacion] (
        [AccionPriorizacionId] BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(30)          NOT NULL,
        [Descripcion]          NVARCHAR(80)         NOT NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_AccionesPriorizacion_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_AccionesPriorizacion_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_AccionesPriorizacion_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_AccionesPriorizacion_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_AccionesPriorizacion] PRIMARY KEY CLUSTERED ([AccionPriorizacionId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_AccionesPriorizacion_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [UK_AccionesPriorizacion_Descripcion] UNIQUE ([Descripcion]),
        CONSTRAINT [CK_AccionesPriorizacion_Descripcion] CHECK ([Descripcion] = UPPER([Descripcion]) COLLATE Modern_Spanish_CS_AS),
        CONSTRAINT [CK_AccionesPriorizacion_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_AccionesPriorizacion_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[GEN_Parametros]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[GEN_Parametros] (
        [ParametroId]         BIGINT IDENTITY(1,1) NOT NULL,
        [Clave]               VARCHAR(100)         NOT NULL,
        [Valor]               NVARCHAR(MAX)        NOT NULL,
        [TipoValor]           VARCHAR(20)          NOT NULL,
        [Ambito]              VARCHAR(30)          NOT NULL CONSTRAINT [DK_Parametros_Ambito] DEFAULT ('GLOBAL'),
        [Descripcion]         NVARCHAR(400)        NOT NULL,
        [FechaInicioVigencia]        DATE                 NOT NULL CONSTRAINT [DK_Parametros_FechaInicioVigencia] DEFAULT (CAST(SYSDATETIMEOFFSET() AS DATE)),
        [FechaFinVigencia]        DATE                 NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_Parametros_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Parametros_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_Parametros_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_Parametros_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_Parametros] PRIMARY KEY CLUSTERED ([ParametroId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_Parametros_Clave] UNIQUE ([Clave]),
        CONSTRAINT [CK_Parametros_TipoValor] CHECK ([TipoValor] IN ('STRING','INTEGER','DECIMAL','BOOLEAN','DATE','JSON')),
        CONSTRAINT [CK_Parametros_ValorJson] CHECK ([TipoValor] <> 'JSON' OR ISJSON([Valor]) = 1),
        CONSTRAINT [CK_Parametros_Ambito] CHECK ([Ambito] IN ('GLOBAL','UNIDAD','MODULO')),
        CONSTRAINT [CK_Parametros_Vigencia] CHECK ([FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]),
        CONSTRAINT [CK_Parametros_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Parametros_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[GEN_UmbralesRiesgo]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[GEN_UmbralesRiesgo] (
        [UmbralRiesgoId]      BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [CorteBajaMax]        DECIMAL(5,3)         NOT NULL,
        [CorteAltaMin]        DECIMAL(5,3)         NOT NULL,
        [FechaInicioVigencia]        DATE                 NOT NULL CONSTRAINT [DK_UmbralesRiesgo_FechaInicioVigencia] DEFAULT (CAST(SYSDATETIMEOFFSET() AS DATE)),
        [FechaFinVigencia]        DATE                 NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_UmbralesRiesgo_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_UmbralesRiesgo_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_UmbralesRiesgo_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_UmbralesRiesgo_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_UmbralesRiesgo] PRIMARY KEY CLUSTERED ([UmbralRiesgoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_UmbralesRiesgo_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_UmbralesRiesgo_Rangos] CHECK ([CorteBajaMax] > 0 AND [CorteBajaMax] < [CorteAltaMin] AND [CorteAltaMin] <= 1),
        CONSTRAINT [CK_UmbralesRiesgo_Vigencia] CHECK ([FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]),
        CONSTRAINT [CK_UmbralesRiesgo_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_UmbralesRiesgo_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[GEN_ReglasAlerta]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[GEN_ReglasAlerta] (
        [ReglaAlertaId]       BIGINT IDENTITY(1,1) NOT NULL,
        [TipoAlertaId]        BIGINT               NOT NULL,
        [Severidad]           NVARCHAR(20)         NOT NULL,
        [Habilitada]          CHAR(1)              NOT NULL CONSTRAINT [DK_ReglasAlerta_Habilitada] DEFAULT ('S'),
        [ParametrosJson]      NVARCHAR(MAX)        NOT NULL CONSTRAINT [DK_ReglasAlerta_ParametrosJson] DEFAULT (N'{}'),
        [PlantillaTexto]      NVARCHAR(400)        NOT NULL,
        [PlantillaSituacion]  NVARCHAR(250)        NOT NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_ReglasAlerta_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ReglasAlerta_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_ReglasAlerta_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_ReglasAlerta_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ReglasAlerta] PRIMARY KEY CLUSTERED ([ReglaAlertaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_ReglasAlerta_TipoAlertaId] UNIQUE ([TipoAlertaId]),
        CONSTRAINT [CK_ReglasAlerta_Severidad] CHECK ([Severidad] IN (N'Crítica',N'Alta',N'Media')),
        CONSTRAINT [CK_ReglasAlerta_Habilitada] CHECK ([Habilitada] IN ('S','N')),
        CONSTRAINT [CK_ReglasAlerta_ParametrosJson] CHECK (ISJSON([ParametrosJson]) = 1),
        CONSTRAINT [CK_ReglasAlerta_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ReglasAlerta_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[GEN_PlantillasDocumento]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[GEN_PlantillasDocumento] (
        [PlantillaDocumentoId] BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]               VARCHAR(30)          NOT NULL,
        [Nombre]               NVARCHAR(150)        NOT NULL,
        [VersionDocumento]     INT                  NOT NULL CONSTRAINT [DK_PlantillasDocumento_VersionDocumento] DEFAULT (1),
        [EstructuraJson]       NVARCHAR(MAX)        NOT NULL,
        [EsVigente]            CHAR(1)              NOT NULL CONSTRAINT [DK_PlantillasDocumento_EsVigente] DEFAULT ('S'),
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_PlantillasDocumento_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_PlantillasDocumento_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_PlantillasDocumento_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_PlantillasDocumento_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_PlantillasDocumento] PRIMARY KEY CLUSTERED ([PlantillaDocumentoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_PlantillasDocumento_CodigoVersion] UNIQUE ([Codigo], [VersionDocumento]),
        CONSTRAINT [CK_PlantillasDocumento_EstructuraJson] CHECK (ISJSON([EstructuraJson]) = 1),
        CONSTRAINT [CK_PlantillasDocumento_EsVigente] CHECK ([EsVigente] IN ('S','N')),
        CONSTRAINT [CK_PlantillasDocumento_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_PlantillasDocumento_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[HST_Parametros]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[HST_Parametros] (
        [ParametroHistorialId] BIGINT IDENTITY(1,1) NOT NULL,
        [ParametroId]          BIGINT               NOT NULL,
        [ValorAnterior]        NVARCHAR(MAX)        NULL,
        [ValorNuevo]           NVARCHAR(MAX)        NOT NULL,
        [Motivo]               NVARCHAR(300)        NULL,
        [UsuarioId]            BIGINT               NULL,
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_ParametroHistoriales_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_ParametroHistoriales] PRIMARY KEY CLUSTERED ([ParametroHistorialId]) WITH (FILLFACTOR = 80)
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[GEN_AnticipacionesAlerta]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[GEN_AnticipacionesAlerta] (
        [AnticipacionAlertaId] BIGINT IDENTITY(1,1) NOT NULL,
        [UnidadOrganicaId]     BIGINT               NULL,
        [ProyectoGestionId]    BIGINT               NULL,
        [DiasHito]             SMALLINT             NOT NULL,
        [DiasAccion]           SMALLINT             NOT NULL,
        [Activo]               CHAR(1)              NOT NULL CONSTRAINT [DK_AnticipacionesAlerta_Activo] DEFAULT ('S'),
        [UsuarioCreacion]      BIGINT               NULL,
        [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_AnticipacionesAlerta_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion]  BIGINT               NULL,
        [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]      INT                  NOT NULL CONSTRAINT [DK_AnticipacionesAlerta_VersionRegistro] DEFAULT (1),
        [Eliminado]            CHAR(1)              NOT NULL CONSTRAINT [DK_AnticipacionesAlerta_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]   BIGINT               NULL,
        [FechaEliminacion]     DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_AnticipacionesAlerta] PRIMARY KEY CLUSTERED ([AnticipacionAlertaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [CK_AnticipacionesAlerta_Dias] CHECK ([DiasHito] > 0 AND [DiasAccion] > 0),
        CONSTRAINT [CK_AnticipacionesAlerta_Alcance] CHECK (
        ([UnidadOrganicaId] IS NOT NULL AND [ProyectoGestionId] IS NULL) OR
        ([UnidadOrganicaId] IS NULL AND [ProyectoGestionId] IS NOT NULL)
        ),
        CONSTRAINT [CK_AnticipacionesAlerta_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_AnticipacionesAlerta_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'[Cfg].[GEN_CalendarioCortes]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[GEN_CalendarioCortes] (
        [CalendarioCorteId]   BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [DiaAperturaSemanal]  TINYINT              NOT NULL,
        [HoraAperturaSemanal] CHAR(5)              NOT NULL,
        [DiaCierreSemanal]    TINYINT              NOT NULL,
        [HoraCierreSemanal]   CHAR(5)              NOT NULL,
        [DiasAntesCierreMes]  TINYINT              NOT NULL,
        [HoraCierreMensual]   CHAR(5)              NOT NULL,
        [FeriadosJson]        NVARCHAR(MAX)        NULL,
        [Activo]              CHAR(1)              NOT NULL CONSTRAINT [DK_CalendarioCortes_Activo] DEFAULT ('S'),
        [UsuarioCreacion]     BIGINT               NULL,
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CalendarioCortes_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        [UsuarioModificacion] BIGINT               NULL,
        [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
        [VersionRegistro]     INT                  NOT NULL CONSTRAINT [DK_CalendarioCortes_VersionRegistro] DEFAULT (1),
        [Eliminado]           CHAR(1)              NOT NULL CONSTRAINT [DK_CalendarioCortes_Eliminado] DEFAULT ('N'),
        [UsuarioEliminacion]  BIGINT               NULL,
        [FechaEliminacion]    DATETIMEOFFSET(0)    NULL,
        CONSTRAINT [PK_CalendarioCortes] PRIMARY KEY CLUSTERED ([CalendarioCorteId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_CalendarioCortes_Codigo] UNIQUE ([Codigo]),
        CONSTRAINT [CK_CalendarioCortes_Dias] CHECK ([DiaAperturaSemanal] BETWEEN 1 AND 5 AND [DiaCierreSemanal] BETWEEN 1 AND 5 AND [DiasAntesCierreMes] BETWEEN 1 AND 5),
        CONSTRAINT [CK_CalendarioCortes_Horas] CHECK ([HoraAperturaSemanal] LIKE '[0-2][0-9]:[0-5][0-9]' AND [HoraCierreSemanal] LIKE '[0-2][0-9]:[0-5][0-9]' AND [HoraCierreMensual] LIKE '[0-2][0-9]:[0-5][0-9]'),
        CONSTRAINT [CK_CalendarioCortes_FeriadosJson] CHECK ([FeriadosJson] IS NULL OR ISJSON([FeriadosJson]) = 1),
        CONSTRAINT [CK_CalendarioCortes_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_CalendarioCortes_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
    );
END;
GO

