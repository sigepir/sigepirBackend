-- 05_Security_u_sigepir.sql | BD_SIGEPIR — SIGEPIR (PNSR / MVCS)
-- Crea el login [u_sigepir] en master (si no existe), el usuario en [BD_SIGEPIR]
-- y asigna privilegios mínimos MVCS (sin DELETE en tablas de negocio ni UPDATE en auditoría).
-- IMPORTANTE: Cambiar la contraseña antes de ejecutar en Producción.

USE [master];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'u_sigepir')
BEGIN
    CREATE LOGIN [u_sigepir]
        WITH PASSWORD = N'TuPasswordFuerte123!',
             DEFAULT_DATABASE = [BD_SIGEPIR],
             CHECK_EXPIRATION = OFF,
             CHECK_POLICY = ON;
    PRINT N'Login [u_sigepir] creado en master.';
END
ELSE
BEGIN
    PRINT N'Login [u_sigepir] ya existe en master.';
END;
GO

USE [BD_SIGEPIR];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'u_sigepir')
BEGIN
    CREATE USER [u_sigepir] FOR LOGIN [u_sigepir] WITH DEFAULT_SCHEMA = [App];
    PRINT N'Usuario [u_sigepir] creado en [BD_SIGEPIR].';
END
ELSE
BEGIN
    ALTER USER [u_sigepir] WITH LOGIN = [u_sigepir], DEFAULT_SCHEMA = [App];
END;
GO

IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'u_sigepir')
BEGIN
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[Sec] TO [u_sigepir];
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[Cfg] TO [u_sigepir];
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[App] TO [u_sigepir];
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[Ext] TO [u_sigepir];
    GRANT SELECT, INSERT ON SCHEMA::[Aud] TO [u_sigepir];

    DENY DELETE ON SCHEMA::[Sec] TO [u_sigepir];
    DENY DELETE ON SCHEMA::[Cfg] TO [u_sigepir];
    DENY DELETE ON SCHEMA::[App] TO [u_sigepir];
    DENY DELETE ON SCHEMA::[Ext] TO [u_sigepir];
    DENY UPDATE, DELETE ON SCHEMA::[Aud] TO [u_sigepir];

    IF OBJECT_ID(N'[Cfg].[HST_Parametros]', N'U') IS NOT NULL     DENY UPDATE ON OBJECT::[Cfg].[HST_Parametros] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[HST_Hitos]', N'U') IS NOT NULL     DENY UPDATE ON OBJECT::[App].[HST_Hitos] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[HST_Priorizaciones]', N'U') IS NOT NULL  DENY UPDATE ON OBJECT::[App].[HST_Priorizaciones] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[HST_Riesgos]', N'U') IS NOT NULL        DENY UPDATE ON OBJECT::[App].[HST_Riesgos] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[HST_Compromisos]', N'U') IS NOT NULL    DENY UPDATE ON OBJECT::[App].[HST_Compromisos] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[TRS_GeneracionesAyudaMemoria]', N'U') IS NOT NULL DENY UPDATE ON OBJECT::[App].[TRS_GeneracionesAyudaMemoria] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[TRS_Exportaciones]', N'U') IS NOT NULL            DENY UPDATE ON OBJECT::[App].[TRS_Exportaciones] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[TRS_CortesCerrados]', N'U') IS NOT NULL           DENY UPDATE ON OBJECT::[App].[TRS_CortesCerrados] TO [u_sigepir];

    PRINT N'Permisos MVCS asignados correctamente a [u_sigepir] en [BD_SIGEPIR].';
END;
GO
