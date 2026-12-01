-- Current financial schema for new installations. No shared seed data is inserted.
IF OBJECT_ID('dbo.FinancialUsers','U') IS NULL
 CREATE TABLE dbo.FinancialUsers(UserId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,UserName NVARCHAR(32) NOT NULL);
IF OBJECT_ID('dbo.Categories','U') IS NULL
 CREATE TABLE dbo.Categories(
  Id INT IDENTITY(1,1) PRIMARY KEY,
  UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Categories_User REFERENCES dbo.FinancialUsers(UserId),
  Name NVARCHAR(100) NOT NULL,
  MonthlyBudget DECIMAL(18,2) NOT NULL CHECK(MonthlyBudget>=0),ColorArgb INT NOT NULL,
  CONSTRAINT UQ_Categories_Id_User UNIQUE(Id,UserId)
 );
IF OBJECT_ID('dbo.Expenses','U') IS NULL
 CREATE TABLE dbo.Expenses(
  Id INT IDENTITY(1,1) PRIMARY KEY,
  UserId UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_Expenses_User REFERENCES dbo.FinancialUsers(UserId),
  ExpenseDate DATE NOT NULL,Description NVARCHAR(250) NOT NULL,
  CategoryId INT NOT NULL,Amount DECIMAL(18,2) NOT NULL CHECK(Amount>0),Notes NVARCHAR(1000) NULL,
  CONSTRAINT FK_Expenses_Category_User FOREIGN KEY(CategoryId,UserId) REFERENCES dbo.Categories(Id,UserId)
 );
IF OBJECT_ID('dbo.MonthlySummaries','U') IS NULL
 CREATE TABLE dbo.MonthlySummaries(
  UserId UNIQUEIDENTIFIER NOT NULL REFERENCES dbo.FinancialUsers(UserId),
  SummaryYear INT NOT NULL,SummaryMonth INT NOT NULL CHECK(SummaryMonth BETWEEN 1 AND 12),TotalAmount DECIMAL(18,2) NOT NULL,
  CONSTRAINT PK_AccountMonthlySummaries PRIMARY KEY(UserId,SummaryYear,SummaryMonth)
 );
