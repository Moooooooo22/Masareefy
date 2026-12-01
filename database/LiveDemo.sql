-- Training database only. Everything is rolled back on success or error.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @CategoryId INT, @ExpenseId INT;
 INSERT INTO dbo.Categories(Name,MonthlyBudget,ColorArgb) VALUES (N'Demo_'+CONVERT(NVARCHAR(36),NEWID()),1000,-16711936);
 SET @CategoryId=CONVERT(INT,SCOPE_IDENTITY());
 INSERT INTO dbo.Expenses(ExpenseDate,Description,CategoryId,Amount,Notes)
 VALUES(CONVERT(DATE,GETDATE()),N'ADO.NET demo',@CategoryId,120.50,NULL);
 SET @ExpenseId=CONVERT(INT,SCOPE_IDENTITY());
 UPDATE dbo.Expenses SET Amount=200.25 WHERE Id=@ExpenseId;
 SELECT e.Id,c.Name,e.Description,e.Amount FROM dbo.Expenses e JOIN dbo.Categories c ON c.Id=e.CategoryId WHERE e.Id=@ExpenseId;
 -- Direct SQL bypasses the application summary code, so explicitly rebuild here.
 DELETE FROM dbo.MonthlySummaries;
 INSERT INTO dbo.MonthlySummaries SELECT YEAR(ExpenseDate),MONTH(ExpenseDate),SUM(Amount)
 FROM dbo.Expenses GROUP BY YEAR(ExpenseDate),MONTH(ExpenseDate);
 SELECT * FROM dbo.MonthlySummaries;
 ROLLBACK TRANSACTION;
 PRINT 'Demo rolled back; no demo rows saved.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
