using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using Microsoft.Data.SqlClient;
using Masareefy.Models;

namespace Masareefy.Helpers
{
    /// <summary>خدمة البيانات المالية المقيدة بهوية الحساب المصادق عليه.</summary>
    public static class DatabaseService
    {
        public sealed class CategorySpending
        {
            public string Name { get; set; }
            public decimal Amount { get; set; }
            public decimal Budget { get; set; }
            public Color Color { get; set; }
        }
        public sealed class MonthlySpending
        {
            public string Label { get; set; }
            public decimal Amount { get; set; }
        }
        private const string Server = @"(localdb)\MSSQLLocalDB";
        private static readonly string Database = Environment.GetEnvironmentVariable("MASAREEFY_DATABASE") ?? "MasareefyDb";
        private static readonly string MasterConnectionString = $"Server={Server};Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3;";
        private static readonly string ConnectionString = $"Server={Server};Database={Database};Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3;";
        public static string LastMigrationBackupPath { get; private set; }

        public static void Initialize()
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(Database, @"^[A-Za-z][A-Za-z0-9_]{0,127}$"))
                throw new InvalidOperationException("Invalid database name.");
            var accounts = UserAccountStore.GetAccountIdentities();
            using (var master = new SqlConnection(MasterConnectionString))
            {
                master.Open();
                using (var command = master.CreateCommand())
                { command.CommandText = $"IF DB_ID(N'{Database}') IS NULL CREATE DATABASE [{Database}];"; command.ExecuteNonQuery(); }
            }
            using (var connection = OpenConnection())
            {
                bool legacy;
                using (var check = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.Categories','U') IS NOT NULL AND COL_LENGTH('dbo.Categories','UserId') IS NULL THEN 1 ELSE 0 END", connection))
                    legacy = Convert.ToInt32(check.ExecuteScalar()) == 1;
                if (legacy)
                {
                    LastMigrationBackupPath = LocalBackup.NewPath("finance-before-isolation", ".bak");
                    using (var backup = new SqlCommand($"BACKUP DATABASE [{Database}] TO DISK=@path WITH COPY_ONLY, CHECKSUM", connection))
                    { backup.CommandTimeout = 120; backup.Parameters.Add("@path", SqlDbType.NVarChar, 4000).Value = LastMigrationBackupPath; backup.ExecuteNonQuery(); }
                }
                using (var transaction = connection.BeginTransaction())
                {
                    using (var gate = new SqlCommand("DECLARE @result INT; EXEC @result=sys.sp_getapplock @Resource=N'Masareefy.Schema',@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=30000; IF @result<0 THROW 50001,'Schema lock unavailable.',1;", connection, transaction)) gate.ExecuteNonQuery();
                    ExecuteResource(connection, transaction, "Masareefy.Schema.sql");
                    ExecuteResource(connection, transaction, "Masareefy.AccountIsolation.sql");
                    foreach (var account in accounts) EnsureAccount(connection, transaction, account);
                    using (var migrate = new SqlCommand(@"IF NOT EXISTS(SELECT 1 FROM dbo.SchemaVersions WHERE Version=2)
BEGIN
 IF @soleUser IS NOT NULL
 BEGIN
  UPDATE dbo.Categories SET UserId=@soleUser WHERE UserId IS NULL;
  UPDATE e SET UserId=c.UserId FROM dbo.Expenses e JOIN dbo.Categories c ON c.Id=e.CategoryId WHERE e.UserId IS NULL AND c.UserId=@soleUser;
 END;
 INSERT INTO dbo.SchemaVersions(Version) VALUES(2);
END;", connection, transaction))
                    {
                        migrate.Parameters.Add("@soleUser", SqlDbType.UniqueIdentifier).Value = accounts.Count == 1 ? (object)accounts[0].UserId : DBNull.Value;
                        migrate.ExecuteNonQuery();
                    }
                    using (var summaries = new SqlCommand(@"DELETE FROM dbo.MonthlySummaries;
INSERT INTO dbo.MonthlySummaries(UserId,SummaryYear,SummaryMonth,TotalAmount)
SELECT UserId,YEAR(ExpenseDate),MONTH(ExpenseDate),SUM(Amount) FROM dbo.Expenses WHERE UserId IS NOT NULL
GROUP BY UserId,YEAR(ExpenseDate),MONTH(ExpenseDate);", connection, transaction)) summaries.ExecuteNonQuery();
                    transaction.Commit();
                }
            }
        }
        private static void ExecuteResource(SqlConnection connection, SqlTransaction transaction, string resource)
        {
            using (var stream = typeof(DatabaseService).Assembly.GetManifestResourceStream(resource))
            using (var reader = new StreamReader(stream))
            using (var command = new SqlCommand(reader.ReadToEnd(), connection, transaction)) command.ExecuteNonQuery();
        }
        public static SqlConnection OpenConnection()
        {
            var connection = new SqlConnection(ConnectionString);
            try { connection.Open(); return connection; } catch { connection.Dispose(); throw; }
        }
        public static void EnsureAccount(UserAccountStore.AccountIdentity account)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            { EnsureAccount(connection, transaction, account); transaction.Commit(); }
        }
        private static void EnsureAccount(SqlConnection connection, SqlTransaction transaction, UserAccountStore.AccountIdentity account)
        {
            if (account.UserId == Guid.Empty) throw new ArgumentException("Invalid account identity.");
            using (var command = new SqlCommand(@"IF NOT EXISTS(SELECT 1 FROM dbo.FinancialUsers WHERE UserId=@id)
INSERT INTO dbo.FinancialUsers(UserId,UserName) VALUES(@id,@name);
ELSE UPDATE dbo.FinancialUsers SET UserName=@name WHERE UserId=@id;", connection, transaction))
            { command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = account.UserId; command.Parameters.Add("@name", SqlDbType.NVarChar, 32).Value = account.UserName; command.ExecuteNonQuery(); }
        }
        private static SqlCommand Scoped(string sql, SqlConnection connection, SqlTransaction transaction = null)
        {
            var userId = Session.RequireUserId();
            var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.Add("@userId", SqlDbType.UniqueIdentifier).Value = userId;
            return command;
        }
        private static void Money(SqlCommand command, string name, decimal value)
        {
            if (value < 0 || value > 9999999999999999.99m || decimal.Round(value, 2) != value) throw new ArgumentOutOfRangeException(name, "Use a non-negative amount with at most two decimal places.");
            var parameter = command.Parameters.Add(name, SqlDbType.Decimal); parameter.Precision = 18; parameter.Scale = 2; parameter.Value = value;
        }
        private static void OneRow(int affected)
        {
            if (affected != 1) throw new InvalidOperationException(UiText.IsArabic ? "السجل غير موجود أو لا ينتمي إلى الحساب الحالي." : "The record does not exist or belongs to another account.");
        }
        private static void RebuildSummaries(SqlConnection connection, SqlTransaction transaction)
        {
            using (var command = Scoped(@"DELETE FROM dbo.MonthlySummaries WHERE UserId=@userId;
INSERT INTO dbo.MonthlySummaries(UserId,SummaryYear,SummaryMonth,TotalAmount)
SELECT UserId,YEAR(ExpenseDate),MONTH(ExpenseDate),SUM(Amount) FROM dbo.Expenses WHERE UserId=@userId
GROUP BY UserId,YEAR(ExpenseDate),MONTH(ExpenseDate);", connection, transaction)) command.ExecuteNonQuery();
        }
        public static List<Category> GetCategories()
        {
            var result = new List<Category>();
            using (var connection = OpenConnection())
            using (var command = Scoped(@"SELECT c.Id,c.Name,c.MonthlyBudget,c.ColorArgb,ISNULL(SUM(e.Amount),0)
FROM dbo.Categories c LEFT JOIN dbo.Expenses e ON e.CategoryId=c.Id AND e.UserId=c.UserId
AND e.ExpenseDate>=DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1)
AND e.ExpenseDate<DATEADD(MONTH,1,DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1))
WHERE c.UserId=@userId GROUP BY c.Id,c.Name,c.MonthlyBudget,c.ColorArgb ORDER BY c.Name", connection))
            using (var reader = command.ExecuteReader())
                while (reader.Read()) result.Add(new Category { Id = reader.GetInt32(0), Name = reader.GetString(1), MonthlyBudget = reader.GetDecimal(2), ColorValue = Color.FromArgb(reader.GetInt32(3)), Spent = reader.GetDecimal(4) });
            return result;
        }
        public static List<Expense> GetExpenses(DateTime from, DateTime to, string category, string search)
        {
            var result = new List<Expense>();
            using (var connection = OpenConnection())
            using (var command = Scoped(@"SELECT e.Id,e.ExpenseDate,e.Description,c.Name,e.Amount,ISNULL(e.Notes,'')
FROM dbo.Expenses e JOIN dbo.Categories c ON c.Id=e.CategoryId AND c.UserId=e.UserId
WHERE e.UserId=@userId AND e.ExpenseDate>=@from AND e.ExpenseDate<=@to
AND (@category=N'' OR c.Name=@category) AND (@search=N'' OR e.Description LIKE N'%'+@search+N'%')
ORDER BY e.ExpenseDate DESC,e.Id DESC", connection))
            {
                Dates(command, from, to); command.Parameters.Add("@category", SqlDbType.NVarChar, 100).Value = category ?? string.Empty;
                command.Parameters.Add("@search", SqlDbType.NVarChar, 250).Value = search ?? string.Empty;
                var table = new DataTable(); using (var adapter = new SqlDataAdapter(command)) adapter.Fill(table);
                foreach (DataRow row in table.Rows) result.Add(new Expense { Id = (int)row[0], Date = (DateTime)row[1], Description = (string)row[2], CategoryName = (string)row[3], Amount = (decimal)row[4], Notes = (string)row[5] });
            }
            return result;
        }
        private static void Dates(SqlCommand command, DateTime from, DateTime to)
        { command.Parameters.Add("@from", SqlDbType.Date).Value = from.Date; command.Parameters.Add("@to", SqlDbType.Date).Value = to.Date; }
        private static void ExpenseParameters(SqlCommand command, Expense expense)
        {
            command.Parameters.Add("@date", SqlDbType.Date).Value = expense.Date.Date;
            command.Parameters.Add("@description", SqlDbType.NVarChar, 250).Value = expense.Description;
            command.Parameters.Add("@category", SqlDbType.NVarChar, 100).Value = expense.CategoryName;
            command.Parameters.Add("@notes", SqlDbType.NVarChar, 1000).Value = expense.Notes ?? string.Empty; Money(command, "@amount", expense.Amount);
        }
        public static void AddExpense(Expense expense)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                using (var command = Scoped(@"INSERT INTO dbo.Expenses(UserId,ExpenseDate,Description,CategoryId,Amount,Notes)
SELECT @userId,@date,@description,c.Id,@amount,@notes FROM dbo.Categories c WHERE c.UserId=@userId AND c.Name=@category", connection, transaction))
                { ExpenseParameters(command, expense); OneRow(command.ExecuteNonQuery()); }
                RebuildSummaries(connection, transaction); transaction.Commit();
            }
        }
        public static void UpdateExpense(Expense expense)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                using (var command = Scoped(@"UPDATE e SET ExpenseDate=@date,Description=@description,CategoryId=c.Id,Amount=@amount,Notes=@notes
FROM dbo.Expenses e JOIN dbo.Categories c ON c.UserId=e.UserId AND c.Name=@category
WHERE e.Id=@id AND e.UserId=@userId", connection, transaction))
                { ExpenseParameters(command, expense); command.Parameters.Add("@id", SqlDbType.Int).Value = expense.Id; OneRow(command.ExecuteNonQuery()); }
                RebuildSummaries(connection, transaction); transaction.Commit();
            }
        }
        public static void DeleteExpense(int id)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction(IsolationLevel.Serializable))
            {
                using (var command = Scoped("DELETE FROM dbo.Expenses WHERE Id=@id AND UserId=@userId", connection, transaction))
                { command.Parameters.Add("@id", SqlDbType.Int).Value = id; OneRow(command.ExecuteNonQuery()); }
                RebuildSummaries(connection, transaction); transaction.Commit();
            }
        }
        public static void AddCategory(Category category)
        {
            using (var connection = OpenConnection())
            using (var command = Scoped("INSERT INTO dbo.Categories(UserId,Name,MonthlyBudget,ColorArgb) VALUES(@userId,@name,@budget,@color)", connection))
            { CategoryParameters(command, category); command.ExecuteNonQuery(); }
        }
        private static void CategoryParameters(SqlCommand command, Category category)
        { command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = category.Name; Money(command, "@budget", category.MonthlyBudget); command.Parameters.Add("@color", SqlDbType.Int).Value = category.ColorValue.ToArgb(); }
        public static void UpdateCategory(Category category)
        {
            using (var connection = OpenConnection())
            using (var command = Scoped("UPDATE dbo.Categories SET Name=@name,MonthlyBudget=@budget,ColorArgb=@color WHERE Id=@id AND UserId=@userId", connection))
            { CategoryParameters(command, category); command.Parameters.Add("@id", SqlDbType.Int).Value = category.Id; OneRow(command.ExecuteNonQuery()); }
        }
        public static void DeleteCategory(int id)
        {
            using (var connection = OpenConnection())
            using (var command = Scoped("DELETE FROM dbo.Categories WHERE Id=@id AND UserId=@userId", connection))
            { command.Parameters.Add("@id", SqlDbType.Int).Value = id; OneRow(command.ExecuteNonQuery()); }
        }
        public static decimal GetTotalExpenses(DateTime from, DateTime to)
        {
            using (var connection = OpenConnection())
            using (var command = Scoped("SELECT ISNULL(SUM(Amount),0) FROM dbo.Expenses WHERE UserId=@userId AND ExpenseDate BETWEEN @from AND @to", connection))
            { Dates(command, from, to); return Convert.ToDecimal(command.ExecuteScalar()); }
        }
        public static decimal GetTotalBudget()
        {
            using (var connection = OpenConnection())
            using (var command = Scoped("SELECT ISNULL(SUM(MonthlyBudget),0) FROM dbo.Categories WHERE UserId=@userId", connection)) return Convert.ToDecimal(command.ExecuteScalar());
        }
        public static List<CategorySpending> GetCategorySpending(DateTime? from = null, DateTime? to = null)
        {
            var result = new List<CategorySpending>();
            using (var connection = OpenConnection())
            using (var command = Scoped(@"SELECT c.Name,c.MonthlyBudget,c.ColorArgb,ISNULL(SUM(e.Amount),0)
FROM dbo.Categories c LEFT JOIN dbo.Expenses e ON e.CategoryId=c.Id AND e.UserId=c.UserId
AND (@from IS NULL OR e.ExpenseDate>=@from) AND (@to IS NULL OR e.ExpenseDate<=@to)
WHERE c.UserId=@userId GROUP BY c.Name,c.MonthlyBudget,c.ColorArgb ORDER BY SUM(e.Amount) DESC", connection))
            {
                command.Parameters.Add("@from", SqlDbType.Date).Value = (object)from?.Date ?? DBNull.Value;
                command.Parameters.Add("@to", SqlDbType.Date).Value = (object)to?.Date ?? DBNull.Value;
                using (var reader = command.ExecuteReader()) while (reader.Read()) result.Add(new CategorySpending { Name = reader.GetString(0), Budget = reader.GetDecimal(1), Color = Color.FromArgb(reader.GetInt32(2)), Amount = reader.GetDecimal(3) });
            }
            return result;
        }
        public static List<MonthlySpending> GetMonthlySpending(int year, int monthCount)
        {
            var values = new Dictionary<int, decimal>(); var start = new DateTime(year, 1, 1);
            using (var connection = OpenConnection())
            using (var command = Scoped(@"SELECT MONTH(ExpenseDate),SUM(Amount) FROM dbo.Expenses
WHERE UserId=@userId AND ExpenseDate>=@start AND ExpenseDate<DATEADD(MONTH,@count,@start)
GROUP BY MONTH(ExpenseDate) ORDER BY MONTH(ExpenseDate)", connection))
            {
                command.Parameters.Add("@start", SqlDbType.Date).Value = start;
                command.Parameters.Add("@count", SqlDbType.Int).Value = Math.Min(12, Math.Max(0, monthCount));
                using (var reader = command.ExecuteReader()) while (reader.Read()) values[reader.GetInt32(0)] = reader.GetDecimal(1);
            }
            var result = new List<MonthlySpending>();
            for (int month = 1; month <= Math.Min(12, monthCount); month++) result.Add(new MonthlySpending { Label = UiText.MonthNames[month - 1], Amount = values.TryGetValue(month, out var amount) ? amount : 0 });
            return result;
        }
    }
}
