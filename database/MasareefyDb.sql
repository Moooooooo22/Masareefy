IF DB_ID(N'MasareefyDb') IS NULL CREATE DATABASE MasareefyDb;
GO
USE MasareefyDb;
GO
IF OBJECT_ID('dbo.Categories', 'U') IS NULL CREATE TABLE Categories (Id INT IDENTITY PRIMARY KEY, Name NVARCHAR(100) NOT NULL UNIQUE, MonthlyBudget DECIMAL(18,2) NOT NULL CHECK (MonthlyBudget >= 0), ColorArgb INT NOT NULL);
GO
IF OBJECT_ID('dbo.Expenses', 'U') IS NULL CREATE TABLE Expenses (Id INT IDENTITY PRIMARY KEY, ExpenseDate DATE NOT NULL, Description NVARCHAR(250) NOT NULL, CategoryId INT NOT NULL REFERENCES Categories(Id), Amount DECIMAL(18,2) NOT NULL CHECK (Amount > 0), Notes NVARCHAR(1000));
GO
IF OBJECT_ID('dbo.MonthlySummaries', 'U') IS NULL CREATE TABLE MonthlySummaries (SummaryYear INT NOT NULL, SummaryMonth INT NOT NULL, TotalAmount DECIMAL(18,2) NOT NULL, CONSTRAINT PK_MonthlySummaries PRIMARY KEY (SummaryYear, SummaryMonth));
GO
IF NOT EXISTS (SELECT 1 FROM Categories) INSERT INTO Categories (Name, MonthlyBudget, ColorArgb) VALUES (N'الطعام', 1000, -16711936), (N'المواصلات', 600, -16776961), (N'الفواتير', 400, -23296), (N'التسوق', 800, -65281), (N'أخرى', 300, -8355712);
GO
IF NOT EXISTS (SELECT 1 FROM Expenses) BEGIN INSERT INTO Expenses (ExpenseDate, Description, CategoryId, Amount, Notes) SELECT DATEFROMPARTS(2026, 10, 16), N'غداء مع الأصدقاء', Id, 250, N'' FROM Categories WHERE Name = N'الطعام'; INSERT INTO Expenses (ExpenseDate, Description, CategoryId, Amount, Notes) SELECT DATEFROMPARTS(2026, 10, 15), N'مواصلات عمل', Id, 80, N'' FROM Categories WHERE Name = N'المواصلات'; INSERT INTO Expenses (ExpenseDate, Description, CategoryId, Amount, Notes) SELECT DATEFROMPARTS(2026, 10, 14), N'شراء ملابس', Id, 600, N'' FROM Categories WHERE Name = N'التسوق'; END;
GO
