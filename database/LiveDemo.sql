-- Isolated test databases only. All changes are rolled back.
IF DB_NAME() NOT LIKE N'MasareefyCheck%' THROW 50001,'Use an isolated MasareefyCheck database.',1;
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 DECLARE @UserId UNIQUEIDENTIFIER=NEWID(),@CategoryId INT,@ExpenseId INT;
 INSERT INTO dbo.FinancialUsers(UserId,UserName) VALUES(@UserId,N'SQL demonstration');
 INSERT INTO dbo.Categories(UserId,Name,MonthlyBudget,ColorArgb) VALUES(@UserId,N'Demonstration',1000,-16711936);
 SET @CategoryId=CONVERT(INT,SCOPE_IDENTITY());
 INSERT INTO dbo.Expenses(UserId,ExpenseDate,Description,CategoryId,Amount,Notes)
 VALUES(@UserId,CONVERT(DATE,GETDATE()),N'ADO.NET example',@CategoryId,120.50,NULL);
 SET @ExpenseId=CONVERT(INT,SCOPE_IDENTITY());
 UPDATE dbo.Expenses SET Amount=200.25 WHERE Id=@ExpenseId AND UserId=@UserId;
 INSERT INTO dbo.MonthlySummaries(UserId,SummaryYear,SummaryMonth,TotalAmount)
 SELECT UserId,YEAR(ExpenseDate),MONTH(ExpenseDate),SUM(Amount) FROM dbo.Expenses WHERE UserId=@UserId
 GROUP BY UserId,YEAR(ExpenseDate),MONTH(ExpenseDate);
 SELECT e.Id,c.Name,e.Description,e.Amount FROM dbo.Expenses e JOIN dbo.Categories c ON c.Id=e.CategoryId AND c.UserId=e.UserId WHERE e.UserId=@UserId;
 SELECT * FROM dbo.MonthlySummaries WHERE UserId=@UserId;
 ROLLBACK TRANSACTION;
 PRINT 'Demonstration rolled back.';
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
