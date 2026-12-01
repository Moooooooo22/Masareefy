-- Read-only study queries. Choose your database with sqlcmd -d or SSMS first.
SELECT DB_NAME() AS CurrentDatabase;
SELECT Id, Name, MonthlyBudget, ColorArgb FROM dbo.Categories ORDER BY Id;
SELECT e.Id, e.ExpenseDate, e.Description, c.Name AS Category, e.Amount, e.Notes
FROM dbo.Expenses e INNER JOIN dbo.Categories c ON c.Id=e.CategoryId
ORDER BY e.ExpenseDate DESC, e.Id DESC;

DECLARE @From DATE = '2026-01-01', @To DATE = '2026-12-31';
SELECT ISNULL(SUM(Amount),0) AS Total FROM dbo.Expenses WHERE ExpenseDate BETWEEN @From AND @To;
SELECT c.Name, ISNULL(SUM(e.Amount),0) AS Spent
FROM dbo.Categories c LEFT JOIN dbo.Expenses e ON e.CategoryId=c.Id AND e.ExpenseDate BETWEEN @From AND @To
GROUP BY c.Id,c.Name;

-- Returns rows only if a stored summary differs from the source of truth.
WITH Actual AS (
 SELECT YEAR(ExpenseDate) AS Y, MONTH(ExpenseDate) AS M, SUM(Amount) AS Total
 FROM dbo.Expenses GROUP BY YEAR(ExpenseDate),MONTH(ExpenseDate)
)
SELECT a.Y,a.M,a.Total AS ActualTotal,s.SummaryYear,s.SummaryMonth,s.TotalAmount AS StoredTotal
FROM Actual a FULL OUTER JOIN dbo.MonthlySummaries s ON s.SummaryYear=a.Y AND s.SummaryMonth=a.M
WHERE a.Y IS NULL OR s.SummaryYear IS NULL OR a.Total<>s.TotalAmount;

-- Inspect column types, nullability and constraints.
SELECT TABLE_NAME,COLUMN_NAME,DATA_TYPE,CHARACTER_MAXIMUM_LENGTH,NUMERIC_PRECISION,NUMERIC_SCALE,IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA='dbo' ORDER BY TABLE_NAME,ORDINAL_POSITION;
SELECT name,type_desc FROM sys.objects WHERE parent_object_id IN (OBJECT_ID('dbo.Expenses'),OBJECT_ID('dbo.Categories'));
