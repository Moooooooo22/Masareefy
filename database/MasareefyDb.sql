-- SQLCMD mode is required. Run from database/ using sqlcmd -E -b -i MasareefyDb.sql.
:ON ERROR EXIT
IF DB_ID(N'MasareefyDb') IS NULL CREATE DATABASE MasareefyDb;
GO
USE MasareefyDb;
GO
-- Existing shared databases must be migrated by the app: it backs up SQL/SQLite
-- and identifies the existing account before assigning ownership.
IF OBJECT_ID('dbo.Categories','U') IS NOT NULL AND COL_LENGTH('dbo.Categories','UserId') IS NULL
 THROW 50001,'Start the application first to back up and migrate the legacy database.',1;
GO
BEGIN TRANSACTION;
:r Schema.sql
:r AccountIsolation.sql
COMMIT TRANSACTION;
GO
