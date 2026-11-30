USE [BD_SSCPI];
GO

/*******************************************************************************
* MVCS - PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR)
* OFICINA DE TECNOLOGIAS DE LA INFORMACION (OTI) / OGEI
* NOMBRE: 04-modelo-datos.sql (Base de Datos: BD_SSCPI)
* OBJETIVO: Creacion de esquemas, tablas, restricciones, indices y vistas del
*           Sistema de Seguimiento de Proyectos de Inversion del PNSR (SSCPI).
*
* VER. | FECHA      | DESCRIPCION                                | DOCUMENTO REFERENCIA          | AUTOR
* 1.0  | 22/11/2026 | Modelo inicial                             | Mapeo PNSR              | JBBV
*******************************************************************************/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

-- =============================================================================
-- 0. CREACION DE 5 ESQUEMAS (3 caracteres, PascalCase - LI-OTI.002)
--    NOTA: Ejecutar en la base de datos destino (ej. USE [BD_SSCPI];) con un
--    usuario db_owner / permiso CREATE SCHEMA y desde la linea 1 (con GO).
-- =============================================================================
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Sec') EXEC(N'CREATE SCHEMA [Sec] AUTHORIZATION [dbo]');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Cfg') EXEC(N'CREATE SCHEMA [Cfg] AUTHORIZATION [dbo]');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Ext') EXEC(N'CREATE SCHEMA [Ext] AUTHORIZATION [dbo]');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'App') EXEC(N'CREATE SCHEMA [App] AUTHORIZATION [dbo]');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Aud') EXEC(N'CREATE SCHEMA [Aud] AUTHORIZATION [dbo]');
GO

-- =============================================================================
-- 1. ESQUEMA [Cfg] - TABLAS MAESTRAS NORMALIZADAS (LI-OTI.001 3.5, 3.6, 3.7)
--    Sin tabla catalogo generica. Descripciones en MAYUSCULA sin tildes.
-- =============================================================================

CREATE TABLE [Cfg].[TiposUnidad] (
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
    CONSTRAINT [CK_TiposUnidad_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[Ubigeos] (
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
    CONSTRAINT [CK_Ubigeos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Ubigeos_DepartamentoProvincia_NC]
    ON [Cfg].[Ubigeos]([Departamento], [Provincia]) WITH (FILLFACTOR = 80);

CREATE TABLE [Cfg].[EtapasProyecto] (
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
    CONSTRAINT [CK_EtapasProyecto_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[ModalidadesEjecucion] (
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
    CONSTRAINT [CK_ModalidadesEjecucion_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[EstadosProyecto] (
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
    CONSTRAINT [CK_EstadosProyecto_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[MetasPriorizadas] (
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
    CONSTRAINT [CK_MetasPriorizadas_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[CategoriasRiesgo] (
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
    CONSTRAINT [CK_CategoriasRiesgo_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[EscalasProbabilidad] (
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
    CONSTRAINT [CK_EscalasProbabilidad_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[EscalasImpacto] (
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
    CONSTRAINT [CK_EscalasImpacto_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[NivelesRiesgo] (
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
    CONSTRAINT [CK_NivelesRiesgo_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[EstadosRiesgo] (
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
    CONSTRAINT [CK_EstadosRiesgo_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[EstrategiasRiesgo] (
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
    CONSTRAINT [CK_EstrategiasRiesgo_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[ComponentesObra] (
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
    CONSTRAINT [CK_ComponentesObra_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[OrigenesRiesgo] (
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
    CONSTRAINT [CK_OrigenesRiesgo_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[TiposAlerta] (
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
    CONSTRAINT [CK_TiposAlerta_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[TiposEvidencia] (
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
    CONSTRAINT [CK_TiposEvidencia_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[FormatosReporte] (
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
    CONSTRAINT [CK_FormatosReporte_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[TiposExportacion] (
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
    CONSTRAINT [CK_TiposExportacion_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[MecanismosFuente] (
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
    CONSTRAINT [CK_MecanismosFuente_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[EstadosLote] (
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
    CONSTRAINT [CK_EstadosLote_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[EstadosConciliacion] (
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
    CONSTRAINT [CK_EstadosConciliacion_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[AccionesPriorizacion] (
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
    CONSTRAINT [CK_AccionesPriorizacion_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[Parametros] (
    [ParametroId]         BIGINT IDENTITY(1,1) NOT NULL,
    [Clave]               VARCHAR(100)         NOT NULL,
    [Valor]               NVARCHAR(MAX)        NOT NULL,
    [TipoValor]           VARCHAR(20)          NOT NULL,
    [Ambito]              VARCHAR(30)          NOT NULL CONSTRAINT [DK_Parametros_Ambito] DEFAULT ('GLOBAL'),
    [Descripcion]         NVARCHAR(400)        NOT NULL,
    [VigenteDesde]        DATE                 NOT NULL CONSTRAINT [DK_Parametros_VigenteDesde] DEFAULT (CAST(SYSDATETIMEOFFSET() AS DATE)),
    [VigenteHasta]        DATE                 NULL,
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
    CONSTRAINT [CK_Parametros_Ambito] CHECK ([Ambito] IN ('GLOBAL','UNIDAD','MODULO')),
    CONSTRAINT [CK_Parametros_Vigencia] CHECK ([VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]),
    CONSTRAINT [CK_Parametros_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Parametros_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[UmbralesRiesgo] (
    [UmbralRiesgoId]      BIGINT IDENTITY(1,1) NOT NULL,
    [Codigo]              VARCHAR(30)          NOT NULL,
    [CorteBajaMax]        DECIMAL(5,3)         NOT NULL,
    [CorteAltaMin]        DECIMAL(5,3)         NOT NULL,
    [VigenteDesde]        DATE                 NOT NULL CONSTRAINT [DK_UmbralesRiesgo_VigenteDesde] DEFAULT (CAST(SYSDATETIMEOFFSET() AS DATE)),
    [VigenteHasta]        DATE                 NULL,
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
    CONSTRAINT [CK_UmbralesRiesgo_Vigencia] CHECK ([VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]),
    CONSTRAINT [CK_UmbralesRiesgo_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_UmbralesRiesgo_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[ReglasAlerta] (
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
    CONSTRAINT [FK_ReglasAlertaTipoAlertaId_TiposAlertaTipoAlertaId] FOREIGN KEY ([TipoAlertaId]) REFERENCES [Cfg].[TiposAlerta]([TipoAlertaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_ReglasAlerta_Severidad] CHECK ([Severidad] IN (N'Crítica',N'Alta',N'Media')),
    CONSTRAINT [CK_ReglasAlerta_Habilitada] CHECK ([Habilitada] IN ('S','N')),
    CONSTRAINT [CK_ReglasAlerta_ParametrosJson] CHECK (ISJSON([ParametrosJson]) = 1),
    CONSTRAINT [CK_ReglasAlerta_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_ReglasAlerta_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Cfg].[PlantillasDocumento] (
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
    CONSTRAINT [CK_PlantillasDocumento_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
GO

-- =============================================================================
-- 2. ESQUEMA [Sec] - SEGURIDAD, UNIDADES ORGANICAS, RBAC Y MENUS DINAMICOS
-- =============================================================================

CREATE TABLE [Sec].[UnidadesOrganicas] (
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
    CONSTRAINT [FK_UnidadesOrganicasTipoUnidadId_TiposUnidadTipoUnidadId] FOREIGN KEY ([TipoUnidadId]) REFERENCES [Cfg].[TiposUnidad]([TipoUnidadId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnidadesOrganicasPadre_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaIdPadre]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_UnidadesOrganicas_EsUnidadConsulta] CHECK ([EsUnidadConsulta] IN ('S','N')),
    CONSTRAINT [CK_UnidadesOrganicas_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_UnidadesOrganicas_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_UnidadesOrganicas_TipoUnidadId_NC] ON [Sec].[UnidadesOrganicas]([TipoUnidadId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_UnidadesOrganicas_UnidadOrganicaIdPadre_NC] ON [Sec].[UnidadesOrganicas]([UnidadOrganicaIdPadre]) WITH (FILLFACTOR = 80);

CREATE TABLE [Sec].[Usuarios] (
    [UsuarioId]           BIGINT IDENTITY(1,1) NOT NULL,
    [CodigoExterno]       VARCHAR(100)         NULL,
    [Correo]              NVARCHAR(180)        NOT NULL,
    [NombreCompleto]      NVARCHAR(180)        NOT NULL,
    [Cargo]               NVARCHAR(150)        NOT NULL,
    [UnidadOrganicaId]    BIGINT               NOT NULL,
    [Subunidad]           NVARCHAR(180)        NULL,
    [EsValidador]         CHAR(1)              NOT NULL CONSTRAINT [DK_Usuarios_EsValidador] DEFAULT ('N'),
    [OcultoSelector]      CHAR(1)              NOT NULL CONSTRAINT [DK_Usuarios_OcultoSelector] DEFAULT ('N'),
    [PreferenciaNav]      VARCHAR(15)          NOT NULL CONSTRAINT [DK_Usuarios_PreferenciaNav] DEFAULT ('fijo'),
    [HashContrasena]      VARCHAR(255)         NULL,
    [UltimoAccesoEn]      DATETIMEOFFSET(0)    NULL,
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
    CONSTRAINT [FK_UsuariosUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Usuarios_EsValidador] CHECK ([EsValidador] IN ('S','N')),
    CONSTRAINT [CK_Usuarios_OcultoSelector] CHECK ([OcultoSelector] IN ('S','N')),
    CONSTRAINT [CK_Usuarios_PreferenciaNav] CHECK ([PreferenciaNav] IN ('fijo','iconos','oculto')),
    CONSTRAINT [CK_Usuarios_Correo] CHECK ([Correo] LIKE N'%_@_%._%'),
    CONSTRAINT [CK_Usuarios_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Usuarios_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
);
CREATE UNIQUE NONCLUSTERED INDEX [IDX_Usuarios_CodigoExterno_U]
    ON [Sec].[Usuarios]([CodigoExterno]) WHERE [CodigoExterno] IS NOT NULL WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Usuarios_UnidadOrganicaId_NC]
    ON [Sec].[Usuarios]([UnidadOrganicaId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);

CREATE TABLE [Sec].[PoliticasContrasena] (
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
    CONSTRAINT [CK_PoliticasContrasena_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Sec].[Roles] (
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
    CONSTRAINT [FK_RolesPoliticaContrasenaId_PoliticasContrasenaId] FOREIGN KEY ([PoliticaContrasenaId]) REFERENCES [Sec].[PoliticasContrasena]([PoliticaContrasenaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Roles_AlcanceDefecto] CHECK ([AlcanceDefecto] IN ('PROPIO','UNIDAD','TODO')),
    CONSTRAINT [CK_Roles_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Roles_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Roles_PoliticaContrasenaId_NC] ON [Sec].[Roles]([PoliticaContrasenaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Sec].[Permisos] (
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
    CONSTRAINT [CK_Permisos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Sec].[RolPermisos] (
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
    CONSTRAINT [FK_RolPermisosRolId_RolesRolId] FOREIGN KEY ([RolId]) REFERENCES [Sec].[Roles]([RolId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RolPermisosPermisoId_PermisosPermisoId] FOREIGN KEY ([PermisoId]) REFERENCES [Sec].[Permisos]([PermisoId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_RolPermisos_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_RolPermisos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_RolPermisos_PermisoId_NC] ON [Sec].[RolPermisos]([PermisoId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Sec].[UsuarioRoles] (
    [UsuarioRolId]        BIGINT IDENTITY(1,1) NOT NULL,
    [UsuarioId]           BIGINT               NOT NULL,
    [RolId]               BIGINT               NOT NULL,
    [VigenteDesde]        DATE                 NOT NULL CONSTRAINT [DK_UsuarioRoles_VigenteDesde] DEFAULT (CAST(SYSDATETIMEOFFSET() AS DATE)),
    [VigenteHasta]        DATE                 NULL,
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
    CONSTRAINT [FK_UsuarioRolesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UsuarioRolesRolId_RolesRolId] FOREIGN KEY ([RolId]) REFERENCES [Sec].[Roles]([RolId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_UsuarioRoles_Vigencia] CHECK ([VigenteHasta] IS NULL OR [VigenteHasta] >= [VigenteDesde]),
    CONSTRAINT [CK_UsuarioRoles_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_UsuarioRoles_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_UsuarioRoles_RolId_NC] ON [Sec].[UsuarioRoles]([RolId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);

CREATE TABLE [Sec].[UsuarioUnidades] (
    [UsuarioUnidadId]     BIGINT IDENTITY(1,1) NOT NULL,
    [UsuarioId]           BIGINT               NOT NULL,
    [UnidadOrganicaId]    BIGINT               NOT NULL,
    [Alcance]             VARCHAR(20)          NOT NULL,
    [PuedeValidar]        CHAR(1)              NOT NULL CONSTRAINT [DK_UsuarioUnidades_PuedeValidar] DEFAULT ('N'),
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
    CONSTRAINT [FK_UsuarioUnidadesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UsuarioUnidadesUnidadOrganicaId_UnidadesOrganicasUnidadOrganicaId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_UsuarioUnidades_Alcance] CHECK ([Alcance] IN ('PROPIO','UNIDAD','TODO')),
    CONSTRAINT [CK_UsuarioUnidades_PuedeValidar] CHECK ([PuedeValidar] IN ('S','N')),
    CONSTRAINT [CK_UsuarioUnidades_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_UsuarioUnidades_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_UsuarioUnidades_UnidadOrganicaId_NC] ON [Sec].[UsuarioUnidades]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Sec].[Menus] (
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
    CONSTRAINT [FK_MenusMenuIdPadre_MenusMenuId] FOREIGN KEY ([MenuIdPadre]) REFERENCES [Sec].[Menus]([MenuId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MenusPermisoId_PermisosPermisoId] FOREIGN KEY ([PermisoId]) REFERENCES [Sec].[Permisos]([PermisoId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Menus_TipoBadge] CHECK ([TipoBadge] IS NULL OR [TipoBadge] IN ('seg','alertas')),
    CONSTRAINT [CK_Menus_VisibleDefecto] CHECK ([VisibleDefecto] IN ('S','N')),
    CONSTRAINT [CK_Menus_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Menus_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Menus_MenuIdPadre_NC] ON [Sec].[Menus]([MenuIdPadre]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Menus_PermisoId_NC] ON [Sec].[Menus]([PermisoId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Sec].[Sesiones] (
    [SesionId]            BIGINT IDENTITY(1,1) NOT NULL,
    [UsuarioId]           BIGINT               NOT NULL,
    [TokenHash]           CHAR(64)             NOT NULL,
    [IpOrigen]            VARCHAR(45)          NULL,
    [AgenteNavegador]     NVARCHAR(400)        NULL,
    [EmitidoEn]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Sesiones_EmitidoEn] DEFAULT (SYSDATETIMEOFFSET()),
    [ExpiraEn]            DATETIMEOFFSET(0)    NOT NULL,
    [RevocadoEn]          DATETIMEOFFSET(0)    NULL,
    [MotivoRevocacion]    NVARCHAR(100)        NULL,
    [UsuarioCreacion]     BIGINT               NULL,
    [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Sesiones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion] BIGINT               NULL,
    [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
    CONSTRAINT [PK_Sesiones] PRIMARY KEY CLUSTERED ([SesionId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [UK_Sesiones_TokenHash] UNIQUE ([TokenHash]),
    CONSTRAINT [FK_SesionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_Sesiones_UsuarioId_NC] ON [Sec].[Sesiones]([UsuarioId], [ExpiraEn] DESC) WITH (FILLFACTOR = 80);

CREATE TABLE [Cfg].[ParametroHistoriales] (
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
    CONSTRAINT [PK_ParametroHistoriales] PRIMARY KEY CLUSTERED ([ParametroHistorialId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_ParametroHistorialesParametroId_ParametrosParametroId] FOREIGN KEY ([ParametroId]) REFERENCES [Cfg].[Parametros]([ParametroId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ParametroHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_ParametroHistoriales_ParametroId_NC] ON [Cfg].[ParametroHistoriales]([ParametroId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_ParametroHistoriales_UsuarioId_NC] ON [Cfg].[ParametroHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);
GO

-- =============================================================================
-- 3. ESQUEMA [Ext] - INTEGRACION, LOTES Y CACHES DE SOLO LECTURA (CERO DUPLICACION)
-- =============================================================================

CREATE TABLE [Ext].[Fuentes] (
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
    CONSTRAINT [FK_FuentesMecanismoFuenteId_MecanismosFuenteMecanismoFuenteId] FOREIGN KEY ([MecanismoFuenteId]) REFERENCES [Cfg].[MecanismosFuente]([MecanismoFuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Fuentes_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Fuentes_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Fuentes_MecanismoFuenteId_NC] ON [Ext].[Fuentes]([MecanismoFuenteId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[SecretoReferencias] (
    [SecretoReferenciaId] BIGINT IDENTITY(1,1) NOT NULL,
    [FuenteId]            BIGINT               NOT NULL,
    [ClaveLogica]         VARCHAR(100)         NOT NULL,
    [ProveedorVault]      VARCHAR(60)          NOT NULL,
    [RutaSecreto]         VARCHAR(250)         NOT NULL,
    [RotadoEn]            DATETIMEOFFSET(0)    NULL,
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
    CONSTRAINT [FK_SecretoReferenciasFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_SecretoReferencias_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_SecretoReferencias_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_SecretoReferencias_FuenteId_NC] ON [Ext].[SecretoReferencias]([FuenteId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[MapeoCampos] (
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
    CONSTRAINT [FK_MapeoCamposFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_MapeoCampos_EsObligatorio] CHECK ([EsObligatorio] IN ('S','N')),
    CONSTRAINT [CK_MapeoCampos_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_MapeoCampos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [Ext].[TrabajosSincronizacion] (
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
    CONSTRAINT [FK_TrabajosSincronizacionFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_TrabajosSincronizacion_Habilitado] CHECK ([Habilitado] IN ('S','N')),
    CONSTRAINT [CK_TrabajosSincronizacion_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_TrabajosSincronizacion_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_TrabajosSincronizacion_FuenteId_NC] ON [Ext].[TrabajosSincronizacion]([FuenteId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[LotesCarga] (
    [LoteCargaId]             BIGINT IDENTITY(1,1) NOT NULL,
    [FuenteId]                BIGINT               NOT NULL,
    [TrabajoSincronizacionId] BIGINT               NULL,
    [TipoEjecucion]           VARCHAR(20)          NOT NULL,
    [FechaCorte]              DATE                 NOT NULL,
    [IniciadoEn]              DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_LotesCarga_IniciadoEn] DEFAULT (SYSDATETIMEOFFSET()),
    [FinalizadoEn]            DATETIMEOFFSET(0)    NULL,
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
    CONSTRAINT [FK_LotesCargaFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LotesCargaTrabajoSincronizacionId_TrabajosSincronizacionId] FOREIGN KEY ([TrabajoSincronizacionId]) REFERENCES [Ext].[TrabajosSincronizacion]([TrabajoSincronizacionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LotesCargaEstadoLoteId_EstadosLoteEstadoLoteId] FOREIGN KEY ([EstadoLoteId]) REFERENCES [Cfg].[EstadosLote]([EstadoLoteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LotesCargaUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_LotesCarga_TipoEjecucion] CHECK ([TipoEjecucion] IN ('PROGRAMADA','MANUAL','ARCHIVO')),
    CONSTRAINT [CK_LotesCarga_Fechas] CHECK ([FinalizadoEn] IS NULL OR [FinalizadoEn] >= [IniciadoEn])
);
CREATE NONCLUSTERED INDEX [IDX_LotesCarga_FuenteIdFechaCorte_NC] ON [Ext].[LotesCarga]([FuenteId], [FechaCorte] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_LotesCarga_TrabajoSincronizacionId_NC] ON [Ext].[LotesCarga]([TrabajoSincronizacionId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_LotesCarga_EstadoLoteId_NC] ON [Ext].[LotesCarga]([EstadoLoteId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_LotesCarga_UsuarioId_NC] ON [Ext].[LotesCarga]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[ErroresCarga] (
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
    CONSTRAINT [FK_ErroresCargaLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_ErroresCarga_CargaUtilJson] CHECK ([CargaUtilJson] IS NULL OR ISJSON([CargaUtilJson]) = 1)
);
CREATE NONCLUSTERED INDEX [IDX_ErroresCarga_LoteCargaId_NC] ON [Ext].[ErroresCarga]([LoteCargaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[CacheSspProyectos] (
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
    CONSTRAINT [FK_CacheSspProyectosEtapaProyectoId_EtapasProyectoEtapaProyectoId] FOREIGN KEY ([EtapaProyectoId]) REFERENCES [Cfg].[EtapasProyecto]([EtapaProyectoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CacheSspProyectosModalidadEjecucionId_ModalidadesEjecucionId] FOREIGN KEY ([ModalidadEjecucionId]) REFERENCES [Cfg].[ModalidadesEjecucion]([ModalidadEjecucionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CacheSspProyectosEstadoProyectoId_EstadosProyectoEstadoProyectoId] FOREIGN KEY ([EstadoProyectoId]) REFERENCES [Cfg].[EstadosProyecto]([EstadoProyectoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CacheSspProyectosUbigeoId_UbigeosUbigeoId] FOREIGN KEY ([UbigeoId]) REFERENCES [Cfg].[Ubigeos]([UbigeoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CacheSspProyectosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CacheSspProyectosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_CacheSspProyectos_AvanceFisicoReal] CHECK ([AvanceFisicoReal] IS NULL OR ([AvanceFisicoReal] >= 0 AND [AvanceFisicoReal] <= 100)),
    CONSTRAINT [CK_CacheSspProyectos_AvanceFisicoProg] CHECK ([AvanceFisicoProg] IS NULL OR ([AvanceFisicoProg] >= 0 AND [AvanceFisicoProg] <= 100)),
    CONSTRAINT [CK_CacheSspProyectos_ContratoJson] CHECK ([ContratoJson] IS NULL OR ISJSON([ContratoJson]) = 1)
);
CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_EtapaProyectoId_NC] ON [Ext].[CacheSspProyectos]([EtapaProyectoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_ModalidadEjecucionId_NC] ON [Ext].[CacheSspProyectos]([ModalidadEjecucionId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_EstadoProyectoId_NC] ON [Ext].[CacheSspProyectos]([EstadoProyectoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_UbigeoId_NC] ON [Ext].[CacheSspProyectos]([UbigeoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_FuenteId_NC] ON [Ext].[CacheSspProyectos]([FuenteId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheSspProyectos_LoteCargaId_NC] ON [Ext].[CacheSspProyectos]([LoteCargaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[CacheMefPresupuestos] (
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
    CONSTRAINT [FK_CacheMefPresupuestosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CacheMefPresupuestosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_CacheMefPresupuestos_Anio] CHECK ([Anio] BETWEEN 2000 AND 2100),
    CONSTRAINT [CK_CacheMefPresupuestos_Mes] CHECK ([Mes] BETWEEN 0 AND 12)
);
CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_CuiAnioMes_NC] ON [Ext].[CacheMefPresupuestos]([Cui], [Anio], [Mes]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_FuenteId_NC] ON [Ext].[CacheMefPresupuestos]([FuenteId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheMefPresupuestos_LoteCargaId_NC] ON [Ext].[CacheMefPresupuestos]([LoteCargaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[CacheCurvaSOficiales] (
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
    CONSTRAINT [UK_CacheCurvaSOficiales_CuiFechaFuente] UNIQUE ([Cui], [FechaPunto], [FuenteId]),
    CONSTRAINT [FK_CacheCurvaSOficialesFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CacheCurvaSOficialesLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_CacheCurvaSOficiales_FuenteId_NC] ON [Ext].[CacheCurvaSOficiales]([FuenteId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CacheCurvaSOficiales_LoteCargaId_NC] ON [Ext].[CacheCurvaSOficiales]([LoteCargaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Ext].[StagingCargas] (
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
    CONSTRAINT [FK_StagingCargasLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StagingCargasFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_StagingCargas_PayloadJson] CHECK (ISJSON([PayloadJson]) = 1),
    CONSTRAINT [CK_StagingCargas_Procesado] CHECK ([Procesado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_StagingCargas_LoteCargaIdCui_NC] ON [Ext].[StagingCargas]([LoteCargaId], [Cui]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_StagingCargas_FuenteId_NC] ON [Ext].[StagingCargas]([FuenteId]) WITH (FILLFACTOR = 80);
GO

-- =============================================================================
-- 4. ESQUEMA [App] - GESTION OPERATIVA PNSR (CERO DUPLICACION, BORRADO LOGICO)
-- =============================================================================

CREATE TABLE [App].[Archivos] (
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
    [VerificadoEn]        DATETIMEOFFSET(0)    NULL,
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
    CONSTRAINT [FK_ArchivosTipoEvidenciaId_TiposEvidenciaTipoEvidenciaId] FOREIGN KEY ([TipoEvidenciaId]) REFERENCES [Cfg].[TiposEvidencia]([TipoEvidenciaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ArchivosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Archivos_Proveedor] CHECK ([Proveedor] IN ('GOOGLE_DRIVE','ONEDRIVE_SHAREPOINT','LOCAL_DEV')),
    CONSTRAINT [CK_Archivos_TamanoBytes] CHECK ([TamanoBytes] > 0),
    CONSTRAINT [CK_Archivos_EstadoEscaneo] CHECK ([EstadoEscaneo] IN ('PENDIENTE','LIMPIO','RECHAZADO')),
    CONSTRAINT [CK_Archivos_EstadoVerificacion] CHECK ([EstadoVerificacion] IN ('OK','NO_ENCONTRADO','HASH_DISTINTO','MOVIDO')),
    CONSTRAINT [CK_Archivos_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Archivos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE UNIQUE NONCLUSTERED INDEX [IDX_Archivos_EntidadHash_U]
    ON [App].[Archivos]([EntidadTipo], [EntidadId], [HashSha256]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Archivos_TipoEvidenciaId_NC] ON [App].[Archivos]([TipoEvidenciaId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Archivos_UsuarioId_NC] ON [App].[Archivos]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[ProyectoGestiones] (
    [ProyectoGestionId]     BIGINT IDENTITY(1,1) NOT NULL,
    [Cui]                   VARCHAR(15)          NOT NULL,
    [NombreCorto]           NVARCHAR(150)        NULL,
    [UnidadOrganicaId]      BIGINT               NOT NULL,
    [TipoCartera]           VARCHAR(30)          NOT NULL CONSTRAINT [DK_ProyectoGestiones_TipoCartera] DEFAULT ('DIRECTA'),
    [CulminaAnioVigente]    NVARCHAR(10)         NOT NULL CONSTRAINT [DK_ProyectoGestiones_CulminaAnioVigente] DEFAULT (N'Duda'),
    [EsMultianualSiguiente] CHAR(1)              NOT NULL CONSTRAINT [DK_ProyectoGestiones_EsMultianualSiguiente] DEFAULT ('N'),
    [UsuarioIdResponsable]  BIGINT               NULL,
    [FuenteIdPrimaria]      BIGINT               NOT NULL,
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
    CONSTRAINT [FK_ProyectoGestionesCui_CacheSspProyectosCui] FOREIGN KEY ([Cui]) REFERENCES [Ext].[CacheSspProyectos]([Cui]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProyectoGestionesUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProyectoGestionesUsuarioIdResponsable_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdResponsable]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProyectoGestionesFuenteIdPrimaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdPrimaria]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_ProyectoGestiones_TipoCartera] CHECK ([TipoCartera] IN ('DIRECTA','CONVENIO_MUNICIPAL')),
    CONSTRAINT [CK_ProyectoGestiones_CulminaAnioVigente] CHECK ([CulminaAnioVigente] IN (N'Sí',N'Duda',N'No')),
    CONSTRAINT [CK_ProyectoGestiones_EsMultianualSiguiente] CHECK ([EsMultianualSiguiente] IN ('S','N')),
    CONSTRAINT [CK_ProyectoGestiones_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_ProyectoGestiones_Eliminado] CHECK (([Eliminado] = 'N' AND [FechaEliminacion] IS NULL) OR ([Eliminado] = 'S' AND [FechaEliminacion] IS NOT NULL))
);
CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UnidadOrganicaId_NC] ON [App].[ProyectoGestiones]([UnidadOrganicaId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_UsuarioIdResponsable_NC] ON [App].[ProyectoGestiones]([UsuarioIdResponsable]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_ProyectoGestiones_FuenteIdPrimaria_NC] ON [App].[ProyectoGestiones]([FuenteIdPrimaria]) WITH (FILLFACTOR = 80);

CREATE TABLE [Cfg].[AnticipacionesAlerta] (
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
    CONSTRAINT [FK_AnticipacionesAlertaUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AnticipacionesAlertaProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_AnticipacionesAlerta_Dias] CHECK ([DiasHito] > 0 AND [DiasAccion] > 0),
    CONSTRAINT [CK_AnticipacionesAlerta_Alcance] CHECK (
        ([UnidadOrganicaId] IS NOT NULL AND [ProyectoGestionId] IS NULL) OR
        ([UnidadOrganicaId] IS NULL AND [ProyectoGestionId] IS NOT NULL)
    ),
    CONSTRAINT [CK_AnticipacionesAlerta_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_AnticipacionesAlerta_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE UNIQUE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_UnidadOrganicaId_U]
    ON [Cfg].[AnticipacionesAlerta]([UnidadOrganicaId]) WHERE [UnidadOrganicaId] IS NOT NULL AND [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE UNIQUE NONCLUSTERED INDEX [IDX_AnticipacionesAlerta_ProyectoGestionId_U]
    ON [Cfg].[AnticipacionesAlerta]([ProyectoGestionId]) WHERE [ProyectoGestionId] IS NOT NULL AND [Eliminado] = 'N' WITH (FILLFACTOR = 80);

CREATE TABLE [App].[ProyeccionesFinancieras] (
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
    CONSTRAINT [UK_ProyeccionesFinancieras_Periodo] UNIQUE ([ProyectoGestionId], [Anio], [Mes]),
    CONSTRAINT [FK_ProyeccionesFinancierasProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_ProyeccionesFinancieras_Mes] CHECK ([Mes] BETWEEN 1 AND 12),
    CONSTRAINT [CK_ProyeccionesFinancieras_Monto] CHECK ([DevengadoProyectado] >= 0),
    CONSTRAINT [CK_ProyeccionesFinancieras_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_ProyeccionesFinancieras_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);

CREATE TABLE [App].[Hitos] (
    [HitoId]              BIGINT IDENTITY(1,1) NOT NULL,
    [ProyectoGestionId]   BIGINT               NOT NULL,
    [CodigoHito]          VARCHAR(40)          NOT NULL,
    [TipoHito]            CHAR(1)              NOT NULL,
    [Descripcion]         NVARCHAR(300)        NOT NULL,
    [FechaProgramada]     DATE                 NOT NULL,
    [FechaReal]           DATE                 NULL,
    [EstadoHito]          NVARCHAR(20)         NOT NULL CONSTRAINT [DK_Hitos_EstadoHito] DEFAULT (N'Pendiente'),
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
    CONSTRAINT [UK_Hitos_ProyectoCodigo] UNIQUE ([ProyectoGestionId], [CodigoHito]),
    CONSTRAINT [FK_HitosProyectoGestionId_ProyectoGestionesProyectoGestionId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_HitosFuenteId_FuentesFuenteId] FOREIGN KEY ([FuenteId]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_HitosLoteCargaId_LotesCargaLoteCargaId] FOREIGN KEY ([LoteCargaId]) REFERENCES [Ext].[LotesCarga]([LoteCargaId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Hitos_TipoHito] CHECK ([TipoHito] IN ('T','P')),
    CONSTRAINT [CK_Hitos_EstadoHito] CHECK (([EstadoHito] = N'Pendiente' AND [FechaReal] IS NULL) OR ([EstadoHito] = N'Cumplido' AND [FechaReal] IS NOT NULL)),
    CONSTRAINT [CK_Hitos_OrigenExterno] CHECK ([OrigenExterno] IN ('S','N')),
    CONSTRAINT [CK_Hitos_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Hitos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Hitos_ProyectoEstadoFecha_NC] ON [App].[Hitos]([ProyectoGestionId], [EstadoHito], [FechaProgramada]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Hitos_FuenteId_NC] ON [App].[Hitos]([FuenteId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Hitos_LoteCargaId_NC] ON [App].[Hitos]([LoteCargaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[HitoReprogramaciones] (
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
    CONSTRAINT [PK_HitoReprogramaciones] PRIMARY KEY CLUSTERED ([HitoReprogramacionId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_HitoReprogramacionesHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_HitoReprogramacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_HitoReprogramaciones_HitoId_NC] ON [App].[HitoReprogramaciones]([HitoId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_HitoReprogramaciones_UsuarioId_NC] ON [App].[HitoReprogramaciones]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[SeguimientosSemanales] (
    [SeguimientoSemanalId] BIGINT IDENTITY(1,1) NOT NULL,
    [ProyectoGestionId]    BIGINT               NOT NULL,
    [FechaCorte]           DATE                 NOT NULL,
    [AvanceFisico]         DECIMAL(5,2)         NULL,
    [DetalleSituacional]   NVARCHAR(MAX)        NOT NULL,
    [RevisoRiesgos]        CHAR(1)              NOT NULL CONSTRAINT [DK_SeguimientosSemanales_RevisoRiesgos] DEFAULT ('N'),
    [ArchivoId]            BIGINT               NULL,
    [UsuarioId]            BIGINT               NOT NULL,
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
    CONSTRAINT [UK_SeguimientosSemanales_ProyectoFechaCorte] UNIQUE ([ProyectoGestionId], [FechaCorte]),
    CONSTRAINT [FK_SeguimientosSemanalesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SeguimientosSemanalesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SeguimientosSemanalesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_SeguimientosSemanales_AvanceFisico] CHECK ([AvanceFisico] IS NULL OR ([AvanceFisico] >= 0 AND [AvanceFisico] <= 100)),
    CONSTRAINT [CK_SeguimientosSemanales_RevisoRiesgos] CHECK ([RevisoRiesgos] IN ('S','N')),
    CONSTRAINT [CK_SeguimientosSemanales_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_SeguimientosSemanales_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_ArchivoId_NC] ON [App].[SeguimientosSemanales]([ArchivoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_SeguimientosSemanales_UsuarioId_NC] ON [App].[SeguimientosSemanales]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[SeguimientoHitos] (
    [SeguimientoHitoId]    BIGINT IDENTITY(1,1) NOT NULL,
    [SeguimientoSemanalId] BIGINT               NOT NULL,
    [HitoId]               BIGINT               NOT NULL,
    [MarcadoCumplido]      CHAR(1)              NOT NULL CONSTRAINT [DK_SeguimientoHitos_MarcadoCumplido] DEFAULT ('S'),
    [UsuarioCreacion]      BIGINT               NULL,
    [FechaCreacion]        DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_SeguimientoHitos_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion]  BIGINT               NULL,
    [FechaModificacion]    DATETIMEOFFSET(0)    NULL,
    CONSTRAINT [PK_SeguimientoHitos] PRIMARY KEY CLUSTERED ([SeguimientoHitoId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [UK_SeguimientoHitos_SeguimientoHito] UNIQUE ([SeguimientoSemanalId], [HitoId]),
    CONSTRAINT [FK_SeguimientoHitosSeguimientoSemanalId_SeguimientosSemanalesId] FOREIGN KEY ([SeguimientoSemanalId]) REFERENCES [App].[SeguimientosSemanales]([SeguimientoSemanalId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SeguimientoHitosHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_SeguimientoHitos_MarcadoCumplido] CHECK ([MarcadoCumplido] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_SeguimientoHitos_HitoId_NC] ON [App].[SeguimientoHitos]([HitoId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[RevisionesRiesgo] (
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
    CONSTRAINT [FK_RevisionesRiesgoProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RevisionesRiesgoUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_RevisionesRiesgo_SinCambios] CHECK ([SinCambios] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_RevisionesRiesgo_UsuarioId_NC] ON [App].[RevisionesRiesgo]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[Priorizaciones] (
    [PriorizacionId]      BIGINT IDENTITY(1,1) NOT NULL,
    [ProyectoGestionId]   BIGINT               NOT NULL,
    [TipoPriorizacion]    NVARCHAR(20)         NOT NULL,
    [MetaPriorizadaId]    BIGINT               NOT NULL,
    [FechaMeta]           DATE                 NOT NULL,
    [Sustento]            NVARCHAR(400)        NOT NULL,
    [ArchivoId]           BIGINT               NULL,
    [VigenteDesde]        DATE                 NOT NULL,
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
    CONSTRAINT [UK_Priorizaciones_ProyectoGestionId] UNIQUE ([ProyectoGestionId]),
    CONSTRAINT [FK_PriorizacionesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PriorizacionesMetaPriorizadaId_MetasPriorizadasId] FOREIGN KEY ([MetaPriorizadaId]) REFERENCES [Cfg].[MetasPriorizadas]([MetaPriorizadaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PriorizacionesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PriorizacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Priorizaciones_TipoPriorizacion] CHECK ([TipoPriorizacion] IN (N'Compromiso',N'Contingencia')),
    CONSTRAINT [CK_Priorizaciones_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Priorizaciones_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_MetaPriorizadaId_NC] ON [App].[Priorizaciones]([MetaPriorizadaId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_ArchivoId_NC] ON [App].[Priorizaciones]([ArchivoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Priorizaciones_UsuarioId_NC] ON [App].[Priorizaciones]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[PriorizacionHistoriales] (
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
    CONSTRAINT [PK_PriorizacionHistoriales] PRIMARY KEY CLUSTERED ([PriorizacionHistorialId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_PriorizacionHistorialesProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PriorizacionHistorialesAccionPriorizacionId_AccionesId] FOREIGN KEY ([AccionPriorizacionId]) REFERENCES [Cfg].[AccionesPriorizacion]([AccionPriorizacionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PriorizacionHistorialesArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PriorizacionHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_ProyectoGestionId_NC] ON [App].[PriorizacionHistoriales]([ProyectoGestionId], [FechaEvento] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_AccionPriorizacionId_NC] ON [App].[PriorizacionHistoriales]([AccionPriorizacionId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_ArchivoId_NC] ON [App].[PriorizacionHistoriales]([ArchivoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_PriorizacionHistoriales_UsuarioId_NC] ON [App].[PriorizacionHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[ContrastesFuente] (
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
    [ConciliadoEn]           DATETIMEOFFSET(0)    NULL,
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
    CONSTRAINT [FK_ContrastesFuenteProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ContrastesFuenteFuenteIdPrimaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdPrimaria]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ContrastesFuenteFuenteIdSecundaria_FuentesFuenteId] FOREIGN KEY ([FuenteIdSecundaria]) REFERENCES [Ext].[Fuentes]([FuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ContrastesFuenteEstadoConciliacionId_EstadosConciliacionId] FOREIGN KEY ([EstadoConciliacionId]) REFERENCES [Cfg].[EstadosConciliacion]([EstadoConciliacionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ContrastesFuenteUsuarioIdConciliador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdConciliador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_ContrastesFuente_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_ContrastesFuente_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_ProyectoEstado_NC]
    ON [App].[ContrastesFuente]([ProyectoGestionId], [EstadoConciliacionId], [SuperaUmbral])
    INCLUDE ([DiferenciaAbs])
    WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_FuenteIdPrimaria_NC] ON [App].[ContrastesFuente]([FuenteIdPrimaria]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_FuenteIdSecundaria_NC] ON [App].[ContrastesFuente]([FuenteIdSecundaria]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_ContrastesFuente_UsuarioIdConciliador_NC] ON [App].[ContrastesFuente]([UsuarioIdConciliador]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[Riesgos] (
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
    CONSTRAINT [FK_RiesgosProyectoGestionId_ProyectoGestionesProyectoGestionId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosComponenteObraId_ComponentesObraComponenteObraId] FOREIGN KEY ([ComponenteObraId]) REFERENCES [Cfg].[ComponentesObra]([ComponenteObraId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosOrigenRiesgoId_OrigenesRiesgoOrigenRiesgoId] FOREIGN KEY ([OrigenRiesgoId]) REFERENCES [Cfg].[OrigenesRiesgo]([OrigenRiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosEscalaImpactoId_EscalasImpactoEscalaImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosUmbralRiesgoId_UmbralesRiesgoUmbralRiesgoId] FOREIGN KEY ([UmbralRiesgoId]) REFERENCES [Cfg].[UmbralesRiesgo]([UmbralRiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosNivelRiesgoId_NivelesRiesgoNivelRiesgoId] FOREIGN KEY ([NivelRiesgoId]) REFERENCES [Cfg].[NivelesRiesgo]([NivelRiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosEstadoRiesgoId_EstadosRiesgoEstadoRiesgoId] FOREIGN KEY ([EstadoRiesgoId]) REFERENCES [Cfg].[EstadosRiesgo]([EstadoRiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosEstrategiaRiesgoId_EstrategiasRiesgoId] FOREIGN KEY ([EstrategiaRiesgoId]) REFERENCES [Cfg].[EstrategiasRiesgo]([EstrategiaRiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosUsuarioIdValidador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdValidador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosUsuarioIdRechazo_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdRechazo]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosUsuarioIdRegistrador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdRegistrador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgosUsuarioIdActualizador_UsuariosUsuarioId] FOREIGN KEY ([UsuarioIdActualizador]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Riesgos_Mitigable] CHECK ([Mitigable] IN ('S','N')),
    CONSTRAINT [CK_Riesgos_EstadoValidacion] CHECK ([EstadoValidacion] IS NULL OR [EstadoValidacion] IN (N'Por validar',N'Validado',N'Observado')),
    CONSTRAINT [CK_Riesgos_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Riesgos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_ProyectoEstado_NC] ON [App].[Riesgos]([ProyectoGestionId], [EstadoRiesgoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_NivelValidacion_NC] ON [App].[Riesgos]([NivelRiesgoId], [EstadoValidacion]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_HitoId_NC] ON [App].[Riesgos]([HitoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_ComponenteObraId_NC] ON [App].[Riesgos]([ComponenteObraId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_OrigenRiesgoId_NC] ON [App].[Riesgos]([OrigenRiesgoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_EscalaProbabilidadId_NC] ON [App].[Riesgos]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_EscalaImpactoId_NC] ON [App].[Riesgos]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_UmbralRiesgoId_NC] ON [App].[Riesgos]([UmbralRiesgoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_EstrategiaRiesgoId_NC] ON [App].[Riesgos]([EstrategiaRiesgoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdValidador_NC] ON [App].[Riesgos]([UsuarioIdValidador]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdRechazo_NC] ON [App].[Riesgos]([UsuarioIdRechazo]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdRegistrador_NC] ON [App].[Riesgos]([UsuarioIdRegistrador]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Riesgos_UsuarioIdActualizador_NC] ON [App].[Riesgos]([UsuarioIdActualizador]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[RiesgoCategorias] (
    [RiesgoId]            BIGINT            NOT NULL,
    [CategoriaRiesgoId]   BIGINT            NOT NULL,
    [UsuarioCreacion]     BIGINT            NULL,
    [FechaCreacion]       DATETIMEOFFSET(0) NOT NULL CONSTRAINT [DK_RiesgoCategorias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion] BIGINT            NULL,
    [FechaModificacion]   DATETIMEOFFSET(0) NULL,
    CONSTRAINT [PK_RiesgoCategorias] PRIMARY KEY CLUSTERED ([RiesgoId], [CategoriaRiesgoId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_RiesgoCategoriasRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgoCategoriasCategoriaRiesgoId_CategoriasRiesgoId] FOREIGN KEY ([CategoriaRiesgoId]) REFERENCES [Cfg].[CategoriasRiesgo]([CategoriaRiesgoId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_RiesgoCategorias_CategoriaRiesgoId_NC] ON [App].[RiesgoCategorias]([CategoriaRiesgoId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[RiesgoHistoriales] (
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
    CONSTRAINT [PK_RiesgoHistoriales] PRIMARY KEY CLUSTERED ([RiesgoHistorialId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_RiesgoHistorialesRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgoHistorialesEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgoHistorialesEscalaImpactoId_EscalasImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgoHistorialesUmbralRiesgoId_UmbralesRiesgoId] FOREIGN KEY ([UmbralRiesgoId]) REFERENCES [Cfg].[UmbralesRiesgo]([UmbralRiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgoHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_RiesgoId_NC] ON [App].[RiesgoHistoriales]([RiesgoId], [FechaEvento] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_EscalaProbabilidadId_NC] ON [App].[RiesgoHistoriales]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_EscalaImpactoId_NC] ON [App].[RiesgoHistoriales]([EscalaImpactoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_UmbralRiesgoId_NC] ON [App].[RiesgoHistoriales]([UmbralRiesgoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_RiesgoHistoriales_UsuarioId_NC] ON [App].[RiesgoHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[PlanAcciones] (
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
    CONSTRAINT [FK_PlanAccionesRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_PlanAcciones_AvancePct] CHECK ([AvancePct] BETWEEN 0 AND 100),
    CONSTRAINT [CK_PlanAcciones_EstadoAccion] CHECK ([EstadoAccion] IN (N'Pendiente',N'En curso',N'Atendida')),
    CONSTRAINT [CK_PlanAcciones_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_PlanAcciones_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_PlanAcciones_RiesgoId_NC] ON [App].[PlanAcciones]([RiesgoId]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);

CREATE TABLE [App].[PlanAccionEvidencias] (
    [PlanAccionEvidenciaId] BIGINT IDENTITY(1,1) NOT NULL,
    [PlanAccionId]          BIGINT               NOT NULL,
    [ArchivoId]             BIGINT               NOT NULL,
    [Comentario]            NVARCHAR(300)        NULL,
    [UsuarioId]             BIGINT               NOT NULL,
    [UsuarioCreacion]       BIGINT               NULL,
    [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_PlanAccionEvidencias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion]   BIGINT               NULL,
    [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
    CONSTRAINT [PK_PlanAccionEvidencias] PRIMARY KEY CLUSTERED ([PlanAccionEvidenciaId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [UK_PlanAccionEvidencias_PlanArchivo] UNIQUE ([PlanAccionId], [ArchivoId]),
    CONSTRAINT [FK_PlanAccionEvidenciasPlanAccionId_PlanAccionesPlanAccionId] FOREIGN KEY ([PlanAccionId]) REFERENCES [App].[PlanAcciones]([PlanAccionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PlanAccionEvidenciasArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PlanAccionEvidenciasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_ArchivoId_NC] ON [App].[PlanAccionEvidencias]([ArchivoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_PlanAccionEvidencias_UsuarioId_NC] ON [App].[PlanAccionEvidencias]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[RiesgoSugerencias] (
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
    CONSTRAINT [FK_RiesgoSugerenciasEscalaProbabilidadId_EscalasProbabilidadId] FOREIGN KEY ([EscalaProbabilidadId]) REFERENCES [Cfg].[EscalasProbabilidad]([EscalaProbabilidadId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RiesgoSugerenciasEscalaImpactoId_EscalasImpactoId] FOREIGN KEY ([EscalaImpactoId]) REFERENCES [Cfg].[EscalasImpacto]([EscalaImpactoId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_RiesgoSugerencias_EtapasJson] CHECK (ISJSON([EtapasJson]) = 1),
    CONSTRAINT [CK_RiesgoSugerencias_ZonasJson] CHECK (ISJSON([ZonasJson]) = 1),
    CONSTRAINT [CK_RiesgoSugerencias_CategoriasJson] CHECK (ISJSON([CategoriasJson]) = 1),
    CONSTRAINT [CK_RiesgoSugerencias_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_RiesgoSugerencias_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE UNIQUE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_Codigo_U] ON [App].[RiesgoSugerencias]([Codigo]) WHERE [Codigo] IS NOT NULL WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_EscalaProbabilidadId_NC] ON [App].[RiesgoSugerencias]([EscalaProbabilidadId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_RiesgoSugerencias_EscalaImpactoId_NC] ON [App].[RiesgoSugerencias]([EscalaImpactoId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[Compromisos] (
    [CompromisoId]        BIGINT IDENTITY(1,1) NOT NULL,
    [Codigo]              VARCHAR(20)          NOT NULL,
    [ProyectoGestionId]   BIGINT               NOT NULL,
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
    CONSTRAINT [FK_CompromisosProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CompromisosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Compromisos_EstadoCompromiso] CHECK ([EstadoCompromiso] IN (N'Pendiente',N'En curso',N'Cumplido')),
    CONSTRAINT [CK_Compromisos_Activo] CHECK ([Activo] IN ('S','N')),
    CONSTRAINT [CK_Compromisos_Eliminado] CHECK ([Eliminado] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Compromisos_ProyectoEstadoFecha_NC] ON [App].[Compromisos]([ProyectoGestionId], [EstadoCompromiso], [FechaCompromiso]) WHERE [Eliminado] = 'N' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Compromisos_UsuarioId_NC] ON [App].[Compromisos]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[CompromisoHistoriales] (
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
    CONSTRAINT [PK_CompromisoHistoriales] PRIMARY KEY CLUSTERED ([CompromisoHistorialId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_CompromisoHistorialesCompromisoId_CompromisosCompromisoId] FOREIGN KEY ([CompromisoId]) REFERENCES [App].[Compromisos]([CompromisoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CompromisoHistorialesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_CompromisoHistoriales_CompromisoId_NC] ON [App].[CompromisoHistoriales]([CompromisoId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CompromisoHistoriales_UsuarioId_NC] ON [App].[CompromisoHistoriales]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[CompromisoEvidencias] (
    [CompromisoEvidenciaId] BIGINT IDENTITY(1,1) NOT NULL,
    [CompromisoId]          BIGINT               NOT NULL,
    [ArchivoId]             BIGINT               NOT NULL,
    [UsuarioId]             BIGINT               NOT NULL,
    [UsuarioCreacion]       BIGINT               NULL,
    [FechaCreacion]         DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CompromisoEvidencias_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion]   BIGINT               NULL,
    [FechaModificacion]     DATETIMEOFFSET(0)    NULL,
    CONSTRAINT [PK_CompromisoEvidencias] PRIMARY KEY CLUSTERED ([CompromisoEvidenciaId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [UK_CompromisoEvidencias_CompromisoArchivo] UNIQUE ([CompromisoId], [ArchivoId]),
    CONSTRAINT [FK_CompromisoEvidenciasCompromisoId_CompromisosCompromisoId] FOREIGN KEY ([CompromisoId]) REFERENCES [App].[Compromisos]([CompromisoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CompromisoEvidenciasArchivoId_ArchivosArchivoId] FOREIGN KEY ([ArchivoId]) REFERENCES [App].[Archivos]([ArchivoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_CompromisoEvidenciasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_ArchivoId_NC] ON [App].[CompromisoEvidencias]([ArchivoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_CompromisoEvidencias_UsuarioId_NC] ON [App].[CompromisoEvidencias]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[Alertas] (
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
    [ResueltaEn]          DATETIMEOFFSET(0)    NULL,
    [UsuarioCreacion]     BIGINT               NULL,
    [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Alertas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion] BIGINT               NULL,
    [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
    CONSTRAINT [PK_Alertas] PRIMARY KEY CLUSTERED ([AlertaId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [UK_Alertas_ClaveDeduplicacion] UNIQUE ([ClaveDeduplicacion]),
    CONSTRAINT [FK_AlertasTipoAlertaId_TiposAlertaTipoAlertaId] FOREIGN KEY ([TipoAlertaId]) REFERENCES [Cfg].[TiposAlerta]([TipoAlertaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AlertasProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AlertasRiesgoId_RiesgosRiesgoId] FOREIGN KEY ([RiesgoId]) REFERENCES [App].[Riesgos]([RiesgoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AlertasPlanAccionId_PlanAccionesPlanAccionId] FOREIGN KEY ([PlanAccionId]) REFERENCES [App].[PlanAcciones]([PlanAccionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AlertasHitoId_HitosHitoId] FOREIGN KEY ([HitoId]) REFERENCES [App].[Hitos]([HitoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AlertasContrasteFuenteId_ContrastesFuenteContrasteFuenteId] FOREIGN KEY ([ContrasteFuenteId]) REFERENCES [App].[ContrastesFuente]([ContrasteFuenteId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Alertas_Severidad] CHECK ([Severidad] IN (N'Crítica',N'Alta',N'Media')),
    CONSTRAINT [CK_Alertas_Vigente] CHECK ([Vigente] IN ('S','N'))
);
CREATE NONCLUSTERED INDEX [IDX_Alertas_SeveridadProyecto_NC] ON [App].[Alertas]([Severidad], [ProyectoGestionId]) WHERE [Vigente] = 'S' WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Alertas_TipoAlertaId_NC] ON [App].[Alertas]([TipoAlertaId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Alertas_RiesgoId_NC] ON [App].[Alertas]([RiesgoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Alertas_PlanAccionId_NC] ON [App].[Alertas]([PlanAccionId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Alertas_HitoId_NC] ON [App].[Alertas]([HitoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Alertas_ContrasteFuenteId_NC] ON [App].[Alertas]([ContrasteFuenteId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[Notificaciones] (
    [NotificacionId]      BIGINT IDENTITY(1,1) NOT NULL,
    [AlertaId]            BIGINT               NULL,
    [UsuarioId]           BIGINT               NOT NULL,
    [Canal]               VARCHAR(20)          NOT NULL CONSTRAINT [DK_Notificaciones_Canal] DEFAULT ('IN_APP'),
    [Titulo]              NVARCHAR(200)        NOT NULL,
    [Cuerpo]              NVARCHAR(500)        NOT NULL,
    [EnviadaEn]           DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Notificaciones_EnviadaEn] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioCreacion]     BIGINT               NULL,
    [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_Notificaciones_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion] BIGINT               NULL,
    [FechaModificacion]   DATETIMEOFFSET(0)    NULL,
    CONSTRAINT [PK_Notificaciones] PRIMARY KEY CLUSTERED ([NotificacionId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_NotificacionesAlertaId_AlertasAlertaId] FOREIGN KEY ([AlertaId]) REFERENCES [App].[Alertas]([AlertaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NotificacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Notificaciones_Canal] CHECK ([Canal] IN ('IN_APP','EMAIL'))
);
CREATE NONCLUSTERED INDEX [IDX_Notificaciones_UsuarioIdFecha_NC] ON [App].[Notificaciones]([UsuarioId], [EnviadaEn] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Notificaciones_AlertaId_NC] ON [App].[Notificaciones]([AlertaId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[NotificacionLecturas] (
    [NotificacionId]      BIGINT            NOT NULL,
    [UsuarioId]           BIGINT            NOT NULL,
    [LeidaEn]             DATETIMEOFFSET(0) NOT NULL CONSTRAINT [DK_NotificacionLecturas_LeidaEn] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioCreacion]     BIGINT            NULL,
    [FechaCreacion]       DATETIMEOFFSET(0) NOT NULL CONSTRAINT [DK_NotificacionLecturas_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
    [UsuarioModificacion] BIGINT            NULL,
    [FechaModificacion]   DATETIMEOFFSET(0) NULL,
    CONSTRAINT [PK_NotificacionLecturas] PRIMARY KEY CLUSTERED ([NotificacionId], [UsuarioId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_NotificacionLecturasNotificacionId_NotificacionesId] FOREIGN KEY ([NotificacionId]) REFERENCES [App].[Notificaciones]([NotificacionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NotificacionLecturasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_NotificacionLecturas_UsuarioId_NC] ON [App].[NotificacionLecturas]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[GeneracionesAyudaMemoria] (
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
    CONSTRAINT [UK_GeneracionesAyudaMemoria_CodigoVerificacion] UNIQUE ([CodigoVerificacion]),
    CONSTRAINT [FK_GeneracionesAyudaMemoriaProyectoGestionId_ProyectoGestionesId] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_GeneracionesAyudaMemoriaPlantillaId_PlantillasDocumentoId] FOREIGN KEY ([PlantillaDocumentoId]) REFERENCES [Cfg].[PlantillasDocumento]([PlantillaDocumentoId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_GeneracionesAyudaMemoriaTipoExportacionId_TiposExportacionId] FOREIGN KEY ([TipoExportacionId]) REFERENCES [Cfg].[TiposExportacion]([TipoExportacionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_GeneracionesAyudaMemoriaFormatoReporteId_FormatosReporteId] FOREIGN KEY ([FormatoReporteId]) REFERENCES [Cfg].[FormatosReporte]([FormatoReporteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_GeneracionesAyudaMemoriaUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_ProyectoGestionId_NC] ON [App].[GeneracionesAyudaMemoria]([ProyectoGestionId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_PlantillaDocumentoId_NC] ON [App].[GeneracionesAyudaMemoria]([PlantillaDocumentoId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_TipoExportacionId_NC] ON [App].[GeneracionesAyudaMemoria]([TipoExportacionId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_FormatoReporteId_NC] ON [App].[GeneracionesAyudaMemoria]([FormatoReporteId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_GeneracionesAyudaMemoria_UsuarioId_NC] ON [App].[GeneracionesAyudaMemoria]([UsuarioId]) WITH (FILLFACTOR = 80);

CREATE TABLE [App].[Exportaciones] (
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
    CONSTRAINT [FK_ExportacionesTipoExportacionId_TiposExportacionId] FOREIGN KEY ([TipoExportacionId]) REFERENCES [Cfg].[TiposExportacion]([TipoExportacionId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ExportacionesFormatoReporteId_FormatosReporteId] FOREIGN KEY ([FormatoReporteId]) REFERENCES [Cfg].[FormatosReporte]([FormatoReporteId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ExportacionesUnidadOrganicaId_UnidadesOrganicasId] FOREIGN KEY ([UnidadOrganicaId]) REFERENCES [Sec].[UnidadesOrganicas]([UnidadOrganicaId]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ExportacionesUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Exportaciones_FiltrosJson] CHECK (ISJSON([FiltrosJson]) = 1)
);
CREATE NONCLUSTERED INDEX [IDX_Exportaciones_UsuarioIdFecha_NC] ON [App].[Exportaciones]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Exportaciones_TipoExportacionId_NC] ON [App].[Exportaciones]([TipoExportacionId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Exportaciones_FormatoReporteId_NC] ON [App].[Exportaciones]([FormatoReporteId]) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Exportaciones_UnidadOrganicaId_NC] ON [App].[Exportaciones]([UnidadOrganicaId]) WITH (FILLFACTOR = 80);
GO

-- =============================================================================
-- 5. ESQUEMA [Aud] - AUDITORIA INTEGRAL INMUTABLE (DECISION D6)
-- =============================================================================

CREATE TABLE [Aud].[Eventos] (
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
    CONSTRAINT [FK_EventosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_Eventos_ValoresAntesJson] CHECK ([ValoresAntesJson] IS NULL OR ISJSON([ValoresAntesJson]) = 1),
    CONSTRAINT [CK_Eventos_ValoresDespuesJson] CHECK ([ValoresDespuesJson] IS NULL OR ISJSON([ValoresDespuesJson]) = 1)
);
CREATE NONCLUSTERED INDEX [IDX_Eventos_EntidadFecha_NC] ON [Aud].[Eventos]([NombreEntidad], [EntidadId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Eventos_UsuarioIdFecha_NC] ON [Aud].[Eventos]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
CREATE NONCLUSTERED INDEX [IDX_Eventos_CorrelacionId_NC] ON [Aud].[Eventos]([CorrelacionId]) WITH (FILLFACTOR = 80);

CREATE TABLE [Aud].[SesionAuditorias] (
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
    CONSTRAINT [FK_SesionAuditoriasUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION,
    CONSTRAINT [CK_SesionAuditorias_EventoSesion] CHECK ([EventoSesion] IN ('LOGIN_OK','LOGIN_FAIL','LOGOUT','TOKEN_REFRESH','SESSION_REVOKED'))
);
CREATE NONCLUSTERED INDEX [IDX_SesionAuditorias_UsuarioId_NC] ON [Aud].[SesionAuditorias]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);

CREATE TABLE [Aud].[AccesosDenegados] (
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
    CONSTRAINT [PK_AccesosDenegados] PRIMARY KEY CLUSTERED ([AccesoDenegadoId]) WITH (FILLFACTOR = 80),
    CONSTRAINT [FK_AccesosDenegadosUsuarioId_UsuariosUsuarioId] FOREIGN KEY ([UsuarioId]) REFERENCES [Sec].[Usuarios]([UsuarioId]) ON DELETE NO ACTION
);
CREATE NONCLUSTERED INDEX [IDX_AccesosDenegados_UsuarioId_NC] ON [Aud].[AccesosDenegados]([UsuarioId], [FechaCreacion] DESC) WITH (FILLFACTOR = 80);
GO

-- =============================================================================
-- 6. VISTA CONSOLIDADA DE SOLO LECTURA (LI-OTI.002 vw_<PascalCase>)
-- =============================================================================
/*******************************************************************************
* MVCS - PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR)
* OFICINA DE TECNOLOGIAS DE LA INFORMACION (OTI)
* NOMBRE: [App].[vw_ProyectoConsolidado]
* OBJETIVO: Consolidar la gestion propia del PNSR con los caches oficiales SSP y MEF.
* DESCRIPCION: Vista de lectura que evita duplicar datos maestros externos en [App].
*
* VER. | FECHA      | DESCRIPCION              | DOCUMENTO REFERENCIA          | AUTOR
* 1.0  | 23/11/2026 | Creacion de la vista     | RD 001-2023-VIVIENDA/OGEI     | JBBV
*******************************************************************************/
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
    cmp.[EstadoSsi],
    pg.[CulminaAnioVigente],
    pg.[EsMultianualSiguiente],
    pg.[UsuarioIdResponsable],
    pr.[TipoPriorizacion],
    mp.[Descripcion]           AS [MetaPriorizadaDescripcion],
    pr.[FechaMeta]             AS [PriorizacionFechaMeta]
FROM [App].[ProyectoGestiones] AS pg
INNER JOIN [Ext].[CacheSspProyectos] AS csp
    ON csp.[Cui] = pg.[Cui]
INNER JOIN [Sec].[UnidadesOrganicas] AS uo
    ON uo.[UnidadOrganicaId] = pg.[UnidadOrganicaId]
INNER JOIN [Cfg].[EtapasProyecto] AS ep
    ON ep.[EtapaProyectoId] = csp.[EtapaProyectoId]
INNER JOIN [Cfg].[ModalidadesEjecucion] AS me
    ON me.[ModalidadEjecucionId] = csp.[ModalidadEjecucionId]
INNER JOIN [Cfg].[EstadosProyecto] AS es
    ON es.[EstadoProyectoId] = csp.[EstadoProyectoId]
LEFT JOIN [Cfg].[Ubigeos] AS ub
    ON ub.[UbigeoId] = csp.[UbigeoId] AND ub.[Eliminado] = 'N'
LEFT JOIN [App].[Priorizaciones] AS pr
    ON pr.[ProyectoGestionId] = pg.[ProyectoGestionId] AND pr.[Eliminado] = 'N' AND pr.[Activo] = 'S'
LEFT JOIN [Cfg].[MetasPriorizadas] AS mp
    ON mp.[MetaPriorizadaId] = pr.[MetaPriorizadaId]
OUTER APPLY (
    SELECT TOP (1)
        m.[Anio], m.[Pia], m.[Pim], m.[Certificado], m.[Comprometido], m.[Devengado], m.[EstadoSsi]
    FROM [Ext].[CacheMefPresupuestos] AS m
    WHERE m.[Cui] = pg.[Cui] AND m.[Mes] = 0
    ORDER BY m.[Anio] DESC, m.[FechaCorte] DESC
) AS cmp
WHERE pg.[Eliminado] = 'N' AND pg.[Activo] = 'S';
GO

-- =============================================================================
-- 7. PROPIEDADES EXTENDIDAS DE DOCUMENTACION (MS_Description)
-- =============================================================================
EXEC sys.sp_addextendedproperty N'MS_Description', N'Vista canonica que une gestion propia PNSR con caches SSP y MEF sin duplicar columnas.', N'SCHEMA', N'App', N'VIEW', N'vw_ProyectoConsolidado';
EXEC sys.sp_addextendedproperty N'MS_Description', N'Gestion propia PNSR enlazada por CUI unico; no duplica datos maestros de SSP/MEF/SEACE.', N'SCHEMA', N'App', N'TABLE', N'ProyectoGestiones';
EXEC sys.sp_addextendedproperty N'MS_Description', N'Cache de solo lectura sincronizado desde SSP por CUI; nunca editable desde UI.', N'SCHEMA', N'Ext', N'TABLE', N'CacheSspProyectos';
EXEC sys.sp_addextendedproperty N'MS_Description', N'Cache de ejecucion presupuestal publica MEF (D2) o carga CSV controlada.', N'SCHEMA', N'Ext', N'TABLE', N'CacheMefPresupuestos';
EXEC sys.sp_addextendedproperty N'MS_Description', N'Contraste auditable de avance fisico SSP vs segunda fuente (D3).', N'SCHEMA', N'App', N'TABLE', N'ContrastesFuente';
EXEC sys.sp_addextendedproperty N'MS_Description', N'Metadatos e integridad SHA-256 de archivos en Drive detras de IFileStorage (D7).', N'SCHEMA', N'App', N'TABLE', N'Archivos';
EXEC sys.sp_addextendedproperty N'MS_Description', N'Auditoria inmutable append-only de cambios en negocio, configuracion y seguridad (D6).', N'SCHEMA', N'Aud', N'TABLE', N'Eventos';
GO

/* =============================================================================
   8. ESTANDAR DE SEGURIDAD Y ADMINISTRACION MVCS (LI-OTI.002 Seccion 5)
   =============================================================================
   - Base de datos sugerida: [BD_SSCPI] (Datafiles: D:\DATA\BD_SSCPI_Primary.mdf,
     E:\LOG\BD_SSCPI_Log.ldf; FileGroups: FG_BD_SSCPI_Data, FG_BD_SSCPI_Auditoria).
   - Usuario de aplicacion (prefijo u_ minuscula): [u_sscpi].
   - Permisos de borrado logico estricto (concedidos al usuario de BD, no al login):

     DENY DELETE ON SCHEMA::[Sec] TO [u_sscpi];
     DENY DELETE ON SCHEMA::[Cfg] TO [u_sscpi];
     DENY DELETE ON SCHEMA::[App] TO [u_sscpi];
     DENY DELETE ON SCHEMA::[Aud] TO [u_sscpi];
     DENY INSERT, UPDATE, DELETE ON SCHEMA::[Ext] TO [u_sscpi];
   ============================================================================= */
GO

-- =============================================================================
-- 9. EXTENSION V12 - CALENDARIO DE CORTES, PROYECCION MENSUAL, CARTAS FIANZA,
--    VALORIZACIONES, SALDO DE OBRA Y DELEGACION TEMPORAL DE UNIDADES
-- =============================================================================

IF COL_LENGTH(N'App.ProyectoGestiones', N'EsSaldoObra') IS NULL
BEGIN
    ALTER TABLE [App].[ProyectoGestiones]
        ADD [EsSaldoObra] CHAR(1) NOT NULL
            CONSTRAINT [DK_ProyectoGestiones_EsSaldoObra] DEFAULT ('N')
            CONSTRAINT [CK_ProyectoGestiones_EsSaldoObra] CHECK ([EsSaldoObra] IN ('S','N'));
END;
GO

IF COL_LENGTH(N'App.ProyectoGestiones', N'EsCarteraPriorizadaMvcs') IS NULL
BEGIN
    ALTER TABLE [App].[ProyectoGestiones]
        ADD [EsCarteraPriorizadaMvcs] CHAR(1) NOT NULL
            CONSTRAINT [DK_ProyectoGestiones_EsCarteraPriorizadaMvcs] DEFAULT ('N')
            CONSTRAINT [CK_ProyectoGestiones_EsCarteraPriorizadaMvcs] CHECK ([EsCarteraPriorizadaMvcs] IN ('S','N'));
END;
GO

IF COL_LENGTH(N'Sec.UsuarioUnidades', N'VigenteHasta') IS NULL
BEGIN
    ALTER TABLE [Sec].[UsuarioUnidades]
        ADD [VigenteHasta] DATE NULL,
            [EsSoloLectura] CHAR(1) NOT NULL
                CONSTRAINT [DK_UsuarioUnidades_EsSoloLectura] DEFAULT ('N')
                CONSTRAINT [CK_UsuarioUnidades_EsSoloLectura] CHECK ([EsSoloLectura] IN ('S','N'));
END;
GO

IF OBJECT_ID(N'[Cfg].[CalendarioCortes]', N'U') IS NULL
BEGIN
    CREATE TABLE [Cfg].[CalendarioCortes] (
        [CalendarioCorteId]   BIGINT IDENTITY(1,1) NOT NULL,
        [Codigo]              VARCHAR(30)          NOT NULL,
        [DiaAperturaSemanal]  TINYINT              NOT NULL, -- 1=Lunes .. 5=Viernes
        [HoraAperturaSemanal] CHAR(5)              NOT NULL, -- HH:mm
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
        CONSTRAINT [CK_CalendarioCortes_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_CalendarioCortes_Eliminado] CHECK ([Eliminado] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[App].[CortesCerrados]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[CortesCerrados] (
        [CorteCerradoId]      BIGINT IDENTITY(1,1) NOT NULL,
        [TipoCorte]           VARCHAR(10)          NOT NULL, -- SEMANAL | MENSUAL
        [PeriodoClave]        VARCHAR(10)          NOT NULL, -- YYYY-MM-DD | YYYY-MM
        [FechaHoraApertura]   DATETIMEOFFSET(0)    NOT NULL,
        [FechaHoraCierre]     DATETIMEOFFSET(0)    NOT NULL,
        [CerradoAutomatico]   CHAR(1)              NOT NULL CONSTRAINT [DK_CortesCerrados_CerradoAuto] DEFAULT ('S'),
        [FechaCreacion]       DATETIMEOFFSET(0)    NOT NULL CONSTRAINT [DK_CortesCerrados_FechaCreacion] DEFAULT (SYSDATETIMEOFFSET()),
        CONSTRAINT [PK_CortesCerrados] PRIMARY KEY CLUSTERED ([CorteCerradoId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [UK_CortesCerrados_TipoPeriodo] UNIQUE ([TipoCorte], [PeriodoClave]),
        CONSTRAINT [CK_CortesCerrados_Tipo] CHECK ([TipoCorte] IN ('SEMANAL','MENSUAL'))
    );
END;
GO

IF OBJECT_ID(N'[App].[ProyeccionesMensuales]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[ProyeccionesMensuales] (
        [ProyeccionMensualId]  BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]    BIGINT               NOT NULL,
        [AnioMes]              CHAR(7)              NOT NULL, -- YYYY-MM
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
        CONSTRAINT [FK_ProyeccionesMensuales_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]),
        CONSTRAINT [UK_ProyeccionesMensuales_ProyectoMes] UNIQUE ([ProyectoGestionId], [AnioMes]),
        CONSTRAINT [CK_ProyeccionesMensuales_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_ProyeccionesMensuales_Eliminado] CHECK ([Eliminado] IN ('S','N'))
    );
END;
GO

IF OBJECT_ID(N'[App].[ProyeccionMensualSemanas]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[ProyeccionMensualSemanas] (
        [ProyeccionSemanaId]   BIGINT IDENTITY(1,1) NOT NULL,
        [ProyeccionMensualId]  BIGINT               NOT NULL,
        [FechaCorteSemanal]    DATE                 NOT NULL,
        [AvanceFisicoEsperado] DECIMAL(5,2)         NULL,
        [HitoActividadClave]   NVARCHAR(300)        NOT NULL,
        [OrdenSemana]          TINYINT              NOT NULL,
        CONSTRAINT [PK_ProyeccionMensualSemanas] PRIMARY KEY CLUSTERED ([ProyeccionSemanaId]) WITH (FILLFACTOR = 80),
        CONSTRAINT [FK_ProyeccionMensualSemanas_Proyecciones] FOREIGN KEY ([ProyeccionMensualId]) REFERENCES [App].[ProyeccionesMensuales]([ProyeccionMensualId])
    );
END;
GO

IF OBJECT_ID(N'[App].[CartasFianza]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[CartasFianza] (
        [CartaFianzaId]       BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [TipoCartaFianza]     NVARCHAR(60)         NOT NULL,
        [OrigenGarantia]      NVARCHAR(40)         NOT NULL, -- CONTRATISTA | SUPERVISION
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
        CONSTRAINT [FK_CartasFianza_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]),
        CONSTRAINT [CK_CartasFianza_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_CartasFianza_Eliminado] CHECK ([Eliminado] IN ('S','N'))
    );
    CREATE NONCLUSTERED INDEX [IDX_CartasFianza_ProyectoVencimiento_NC]
        ON [App].[CartasFianza]([ProyectoGestionId], [FechaVencimiento]) WITH (FILLFACTOR = 80);
END;
GO

IF OBJECT_ID(N'[App].[Valorizaciones]', N'U') IS NULL
BEGIN
    CREATE TABLE [App].[Valorizaciones] (
        [ValorizacionId]      BIGINT IDENTITY(1,1) NOT NULL,
        [ProyectoGestionId]   BIGINT               NOT NULL,
        [NumeroValorizacion]  INT                  NOT NULL,
        [PeriodoEtiqueta]     NVARCHAR(30)         NOT NULL,
        [Monto]               DECIMAL(18,2)        NOT NULL,
        [EstadoValorizacion]  VARCHAR(20)          NOT NULL, -- PAGADA | EN_TRAMITE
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
        CONSTRAINT [FK_Valorizaciones_ProyectoGestiones] FOREIGN KEY ([ProyectoGestionId]) REFERENCES [App].[ProyectoGestiones]([ProyectoGestionId]),
        CONSTRAINT [UK_Valorizaciones_ProyectoNum] UNIQUE ([ProyectoGestionId], [NumeroValorizacion]),
        CONSTRAINT [CK_Valorizaciones_Estado] CHECK ([EstadoValorizacion] IN ('PAGADA','EN_TRAMITE')),
        CONSTRAINT [CK_Valorizaciones_Activo] CHECK ([Activo] IN ('S','N')),
        CONSTRAINT [CK_Valorizaciones_Eliminado] CHECK ([Eliminado] IN ('S','N'))
    );
END;
GO
