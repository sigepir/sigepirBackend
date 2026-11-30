/*******************************************************************************
* MVCS - PROGRAMA NACIONAL DE SANEAMIENTO RURAL (PNSR)
* OFICINA DE TECNOLOGIAS DE LA INFORMACION (OTI) / OGEI
* NOMBRE: 00-crear-bd-sscpi.sql
* OBJETIVO: Crear la base de datos [BD_SSCPI] limpia en SQL Server 2019/2022+
*           (Docker o instancia local) conforme a RD N. 001-2023-VIVIENDA/OGEI.
*******************************************************************************/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE [master];
GO

IF DB_ID(N'BD_SSCPI') IS NULL
BEGIN
    CREATE DATABASE [BD_SSCPI]
    COLLATE Modern_Spanish_CI_AS;
END
GO

ALTER DATABASE [BD_SSCPI] SET READ_COMMITTED_SNAPSHOT ON;
GO

USE [BD_SSCPI];
GO

PRINT N'Base de datos [BD_SSCPI] lista. Ejecute a continuacion:';
PRINT N'  1) 01-modelo-datos.sql';
PRINT N'  2) 02-semillas-iniciales.sql';
PRINT N'  3) 03-semillas-operativas-demo.sql (opcional para data operativa inicial)';
GO
