-- Run in the same transaction as Schema.sql. Existing identifiers and values are retained.
IF OBJECT_ID('dbo.FinancialUsers','U') IS NULL
 CREATE TABLE dbo.FinancialUsers(UserId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY, UserName NVARCHAR(32) NOT NULL);
IF COL_LENGTH('dbo.Categories','UserId') IS NULL ALTER TABLE dbo.Categories ADD UserId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('dbo.Expenses','UserId') IS NULL ALTER TABLE dbo.Expenses ADD UserId UNIQUEIDENTIFIER NULL;

-- Replace the old global category-name uniqueness with per-account uniqueness.
DECLARE @constraint SYSNAME;
SELECT @constraint=kc.name FROM sys.key_constraints kc
JOIN sys.index_columns ic ON ic.object_id=kc.parent_object_id AND ic.index_id=kc.unique_index_id
JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id
WHERE kc.parent_object_id=OBJECT_ID('dbo.Categories') AND kc.type='UQ' AND c.name='Name'
 AND (SELECT COUNT(*) FROM sys.index_columns x WHERE x.object_id=ic.object_id AND x.index_id=ic.index_id)=1;
IF @constraint IS NOT NULL BEGIN DECLARE @drop NVARCHAR(MAX)='ALTER TABLE dbo.Categories DROP CONSTRAINT '+QUOTENAME(@constraint); EXEC sys.sp_executesql @drop; END;
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Categories') AND name='UX_Categories_User_Name')
 CREATE UNIQUE INDEX UX_Categories_User_Name ON dbo.Categories(UserId,Name);
IF NOT EXISTS(SELECT 1 FROM sys.key_constraints WHERE name='UQ_Categories_Id_User')
 ALTER TABLE dbo.Categories ADD CONSTRAINT UQ_Categories_Id_User UNIQUE(Id,UserId);
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name='FK_Categories_User')
 ALTER TABLE dbo.Categories ADD CONSTRAINT FK_Categories_User FOREIGN KEY(UserId) REFERENCES dbo.FinancialUsers(UserId);
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name='FK_Expenses_User')
 ALTER TABLE dbo.Expenses ADD CONSTRAINT FK_Expenses_User FOREIGN KEY(UserId) REFERENCES dbo.FinancialUsers(UserId);
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name='FK_Expenses_Category_User')
 ALTER TABLE dbo.Expenses ADD CONSTRAINT FK_Expenses_Category_User FOREIGN KEY(CategoryId,UserId) REFERENCES dbo.Categories(Id,UserId);

-- Preserve the previous shared summaries as a historical snapshot.
IF OBJECT_ID('dbo.MonthlySummaries','U') IS NOT NULL AND COL_LENGTH('dbo.MonthlySummaries','UserId') IS NULL
 EXEC sp_rename 'dbo.MonthlySummaries','LegacyMonthlySummaries';
IF OBJECT_ID('dbo.MonthlySummaries','U') IS NULL
 CREATE TABLE dbo.MonthlySummaries(
  UserId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.FinancialUsers(UserId),
  SummaryYear INT NOT NULL, SummaryMonth INT NOT NULL CHECK(SummaryMonth BETWEEN 1 AND 12),
  TotalAmount DECIMAL(18,2) NOT NULL,
  CONSTRAINT PK_AccountMonthlySummaries PRIMARY KEY(UserId,SummaryYear,SummaryMonth)
 );
IF OBJECT_ID('dbo.SchemaVersions','U') IS NULL
 CREATE TABLE dbo.SchemaVersions(Version INT NOT NULL PRIMARY KEY, AppliedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());

