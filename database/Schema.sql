-- SQL Server schema and seed data. Also embedded by the application.
DECLARE @NewExpenses BIT = 0;
IF OBJECT_ID('dbo.Categories', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL UNIQUE,
        MonthlyBudget DECIMAL(18,2) NOT NULL CHECK (MonthlyBudget >= 0),
        ColorArgb INT NOT NULL
    );
END;
IF OBJECT_ID('dbo.MonthlySummaries', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.MonthlySummaries
    (
        SummaryYear INT NOT NULL,
        SummaryMonth INT NOT NULL,
        TotalAmount DECIMAL(18,2) NOT NULL,
        CONSTRAINT PK_MonthlySummaries PRIMARY KEY (SummaryYear, SummaryMonth)
    );
END;
IF OBJECT_ID('dbo.Expenses', 'U') IS NULL
BEGIN
    SET @NewExpenses = 1;
    CREATE TABLE dbo.Expenses
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ExpenseDate DATE NOT NULL,
        Description NVARCHAR(250) NOT NULL,
        CategoryId INT NOT NULL,
        Amount DECIMAL(18,2) NOT NULL CHECK (Amount > 0),
        Notes NVARCHAR(1000) NULL,
        CONSTRAINT FK_Expenses_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(Id)
    );
END;
IF NOT EXISTS (SELECT 1 FROM dbo.Categories)
BEGIN
    INSERT INTO dbo.Categories (Name, MonthlyBudget, ColorArgb) VALUES
    (N'الطعام', 1000, -16711936), (N'المواصلات', 600, -16776961),
    (N'الفواتير', 400, -23296), (N'التسوق', 800, -65281), (N'أخرى', 300, -8355712);
END;
IF @NewExpenses = 1
BEGIN
    INSERT INTO dbo.Expenses (ExpenseDate, Description, CategoryId, Amount, Notes)
    SELECT DATEFROMPARTS(2026, 10, 16), N'غداء مع الأصدقاء', Id, 250, N'' FROM dbo.Categories WHERE Name = N'الطعام';
    INSERT INTO dbo.Expenses (ExpenseDate, Description, CategoryId, Amount, Notes)
    SELECT DATEFROMPARTS(2026, 10, 15), N'مواصلات عمل', Id, 80, N'' FROM dbo.Categories WHERE Name = N'المواصلات';
    INSERT INTO dbo.Expenses (ExpenseDate, Description, CategoryId, Amount, Notes)
    SELECT DATEFROMPARTS(2026, 10, 14), N'شراء ملابس', Id, 600, N'' FROM dbo.Categories WHERE Name = N'التسوق';
END;
