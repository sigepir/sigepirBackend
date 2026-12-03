-- 05_Security_u_sscpi.sql | BD_SSCPI | Autor: JBBV
USE [BD_SSCPI];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'u_sscpi')
   AND NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'u_sscpi')
BEGIN
    CREATE USER [u_sscpi] FOR LOGIN [u_sscpi] WITH DEFAULT_SCHEMA = [App];
END;
GO

IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'u_sscpi')
BEGIN
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[Sec] TO [u_sscpi];
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[Cfg] TO [u_sscpi];
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[App] TO [u_sscpi];
    GRANT SELECT, INSERT, UPDATE ON SCHEMA::[Ext] TO [u_sscpi];
    GRANT SELECT, INSERT ON SCHEMA::[Aud] TO [u_sscpi];

    DENY DELETE ON SCHEMA::[Sec] TO [u_sscpi];
    DENY DELETE ON SCHEMA::[Cfg] TO [u_sscpi];
    DENY DELETE ON SCHEMA::[App] TO [u_sscpi];
    DENY DELETE ON SCHEMA::[Ext] TO [u_sscpi];
    DENY UPDATE, DELETE ON SCHEMA::[Aud] TO [u_sscpi];
END;
GO
