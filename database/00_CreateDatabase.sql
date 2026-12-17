-- 00_CreateDatabase.sql | BD_SIGEPIR — Sistema Georreferenciado de Seguimiento de Proyectos de Inversión y Riesgos
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

USE [master];
GO

IF DB_ID(N'BD_SIGEPIR') IS NULL
BEGIN
    CREATE DATABASE [BD_SIGEPIR]
    COLLATE Modern_Spanish_CI_AS;
END;
GO

IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'BD_SIGEPIR' AND is_read_committed_snapshot_on = 0)
    ALTER DATABASE [BD_SIGEPIR] SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;
GO

IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'BD_SIGEPIR' AND recovery_model_desc <> N'FULL')
    ALTER DATABASE [BD_SIGEPIR] SET RECOVERY FULL;
GO

IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'BD_SIGEPIR' AND is_query_store_on = 0)
    ALTER DATABASE [BD_SIGEPIR] SET QUERY_STORE = ON;
GO
