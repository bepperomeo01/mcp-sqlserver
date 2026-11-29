-- Creates the project database and a dedicated login with full rights on that database only.
-- Least privilege: the login is never sysadmin and has no access to other databases
-- (the MCP server refuses to start with a sysadmin login).
-- Run as sa, passing the values as sqlcmd variables (the password is typed by the maintainer, never stored here):
--   docker exec -it <PROJECT_NAME> /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C
--     -i /scripts/01-create-app-login.sql -v DatabaseName="<db>" AppLogin="<login>" AppPassword="<password>"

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
