-- Administrative read-only examples. Select an account explicitly before execution.
DECLARE @UserId UNIQUEIDENTIFIER=NULL; -- Set to a FinancialUsers.UserId.
IF @UserId IS NULL THROW 50001,'Choose an explicit UserId before running these queries.',1;
SELECT DB_NAME() AS CurrentDatabase;
SELECT Id,Name,MonthlyBudget,ColorArgb FROM dbo.Categories WHERE UserId=@UserId ORDER BY Id;
SELECT e.Id,e.ExpenseDate,e.Description,c.Name AS Category,e.Amount,e.Notes
FROM dbo.Expenses e JOIN dbo.Categories c ON c.Id=e.CategoryId AND c.UserId=e.UserId
WHERE e.UserId=@UserId ORDER BY e.ExpenseDate DESC,e.Id DESC;
DECLARE @From DATE='2037-01-01',@To DATE='2037-12-31';
SELECT ISNULL(SUM(Amount),0) AS Total FROM dbo.Expenses WHERE UserId=@UserId AND ExpenseDate BETWEEN @From AND @To;
SELECT c.Name,ISNULL(SUM(e.Amount),0) AS Spent
FROM dbo.Categories c LEFT JOIN dbo.Expenses e ON e.CategoryId=c.Id AND e.UserId=c.UserId
AND e.ExpenseDate BETWEEN @From AND @To WHERE c.UserId=@UserId GROUP BY c.Id,c.Name;
WITH Actual AS (
 SELECT UserId,YEAR(ExpenseDate) AS Y,MONTH(ExpenseDate) AS M,SUM(Amount) AS Total
 FROM dbo.Expenses WHERE UserId=@UserId GROUP BY UserId,YEAR(ExpenseDate),MONTH(ExpenseDate)
), Stored AS (SELECT * FROM dbo.MonthlySummaries WHERE UserId=@UserId)
SELECT a.Y,a.M,a.Total AS ActualTotal,s.TotalAmount AS StoredTotal
FROM Actual a FULL OUTER JOIN Stored s ON s.UserId=a.UserId AND s.SummaryYear=a.Y AND s.SummaryMonth=a.M
WHERE a.Y IS NULL OR s.SummaryYear IS NULL OR a.Total<>s.TotalAmount;
