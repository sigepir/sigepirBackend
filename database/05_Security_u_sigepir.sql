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

    IF OBJECT_ID(N'[Cfg].[ParametroHistoriales]', N'U') IS NOT NULL     DENY UPDATE ON OBJECT::[Cfg].[ParametroHistoriales] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[HitoReprogramaciones]', N'U') IS NOT NULL     DENY UPDATE ON OBJECT::[App].[HitoReprogramaciones] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[PriorizacionHistoriales]', N'U') IS NOT NULL  DENY UPDATE ON OBJECT::[App].[PriorizacionHistoriales] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[RiesgoHistoriales]', N'U') IS NOT NULL        DENY UPDATE ON OBJECT::[App].[RiesgoHistoriales] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[CompromisoHistoriales]', N'U') IS NOT NULL    DENY UPDATE ON OBJECT::[App].[CompromisoHistoriales] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[GeneracionesAyudaMemoria]', N'U') IS NOT NULL DENY UPDATE ON OBJECT::[App].[GeneracionesAyudaMemoria] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[Exportaciones]', N'U') IS NOT NULL            DENY UPDATE ON OBJECT::[App].[Exportaciones] TO [u_sigepir];
    IF OBJECT_ID(N'[App].[CortesCerrados]', N'U') IS NOT NULL           DENY UPDATE ON OBJECT::[App].[CortesCerrados] TO [u_sigepir];

    PRINT N'Permisos MVCS asignados correctamente a [u_sigepir] en [BD_SIGEPIR].';
END;
GO
