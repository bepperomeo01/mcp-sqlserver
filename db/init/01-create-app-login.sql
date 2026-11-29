-- Creates the project database and a dedicated login with full rights on that database only.
-- Least privilege: the login is never sysadmin and has no access to other databases
-- (the MCP server refuses to start with a sysadmin login).
-- Normally run by `db/sqlserver.ps1 setup`, which passes the values as sqlcmd variables and both passwords
-- as environment variables (SQLCMDPASSWORD for sa, AppPassword for the new login): never on the command line.

IF DB_ID(N'$(DatabaseName)') IS NULL
    CREATE DATABASE [$(DatabaseName)];
GO

IF SUSER_ID(N'$(AppLogin)') IS NULL
    CREATE LOGIN [$(AppLogin)]
        WITH PASSWORD = N'$(AppPassword)', CHECK_POLICY = ON, DEFAULT_DATABASE = [$(DatabaseName)];
GO

USE [$(DatabaseName)];
GO

IF USER_ID(N'$(AppLogin)') IS NULL
    CREATE USER [$(AppLogin)] FOR LOGIN [$(AppLogin)];
GO

ALTER ROLE db_owner ADD MEMBER [$(AppLogin)];
GO
