-- Run with sqlcmd -S '(localdb)\MSSQLLocalDB' -E -i MasareefyDb.sql (run from database/)
IF DB_ID(N'MasareefyDb') IS NULL CREATE DATABASE MasareefyDb;
GO
USE MasareefyDb;
GO
:r Schema.sql
GO
DELETE FROM dbo.MonthlySummaries;
INSERT INTO dbo.MonthlySummaries SELECT YEAR(ExpenseDate), MONTH(ExpenseDate), SUM(Amount) FROM dbo.Expenses GROUP BY YEAR(ExpenseDate), MONTH(ExpenseDate);
GO
