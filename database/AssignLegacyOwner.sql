-- Local administrator only, after verifying the owner of retained legacy rows.
-- The app never assigns ambiguous legacy data to the first user who signs in.
SET XACT_ABORT ON;
DECLARE @OwnerId UNIQUEIDENTIFIER=NULL; -- Explicit FinancialUsers.UserId chosen by the data owner.
IF @OwnerId IS NULL OR NOT EXISTS(SELECT 1 FROM dbo.FinancialUsers WHERE UserId=@OwnerId)
 THROW 50001,'Select a verified existing owner before running this migration.',1;
BEGIN TRY
 BEGIN TRANSACTION;
 UPDATE dbo.Categories SET UserId=@OwnerId WHERE UserId IS NULL;
 UPDATE e SET UserId=c.UserId FROM dbo.Expenses e JOIN dbo.Categories c ON c.Id=e.CategoryId
 WHERE e.UserId IS NULL AND c.UserId=@OwnerId;
 DELETE FROM dbo.MonthlySummaries WHERE UserId=@OwnerId;
 INSERT INTO dbo.MonthlySummaries(UserId,SummaryYear,SummaryMonth,TotalAmount)
 SELECT UserId,YEAR(ExpenseDate),MONTH(ExpenseDate),SUM(Amount) FROM dbo.Expenses WHERE UserId=@OwnerId
 GROUP BY UserId,YEAR(ExpenseDate),MONTH(ExpenseDate);
 COMMIT TRANSACTION;
END TRY
BEGIN CATCH
 IF @@TRANCOUNT>0 ROLLBACK TRANSACTION;
 THROW;
END CATCH;
-- A duplicate category-name conflict aborts the whole assignment without deleting rows.
