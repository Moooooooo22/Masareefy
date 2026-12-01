using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using Microsoft.Data.SqlClient;
using Masareefy.Models;

namespace Masareefy.Helpers
{
    /// <summary>خدمة الوصول إلى بيانات المصروفات والتصنيفات والتقارير في SQL Server.</summary>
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

        public static void Initialize()
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(Database, @"^[A-Za-z][A-Za-z0-9_]{0,127}$"))
                throw new InvalidOperationException("Invalid database name.");
            using (var master = new SqlConnection(MasterConnectionString))
            {
                master.Open();
                using (var command = master.CreateCommand())
                {
                    command.CommandText = $"IF DB_ID(N'{Database}') IS NULL CREATE DATABASE [{Database}];";
                    command.ExecuteNonQuery();
                }
            }

            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                using (var stream = typeof(DatabaseService).Assembly.GetManifestResourceStream("Masareefy.Schema.sql"))
                using (var reader = new System.IO.StreamReader(stream))
                    command.CommandText = reader.ReadToEnd();
                command.ExecuteNonQuery();
            }

            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = @"MERGE MonthlySummaries AS target
                    USING (SELECT YEAR(ExpenseDate) AS SummaryYear, MONTH(ExpenseDate) AS SummaryMonth, SUM(Amount) AS TotalAmount
                           FROM Expenses GROUP BY YEAR(ExpenseDate), MONTH(ExpenseDate)) AS source
                    ON target.SummaryYear = source.SummaryYear AND target.SummaryMonth = source.SummaryMonth
                    WHEN MATCHED THEN UPDATE SET TotalAmount = source.TotalAmount
                    WHEN NOT MATCHED THEN INSERT (SummaryYear, SummaryMonth, TotalAmount)
                    VALUES (source.SummaryYear, source.SummaryMonth, source.TotalAmount)
                    WHEN NOT MATCHED BY SOURCE THEN DELETE;";
                command.ExecuteNonQuery();
            }
        }

        public static SqlConnection OpenConnection()
        {
            var connection = new SqlConnection(ConnectionString);
            try { connection.Open(); return connection; }
            catch { connection.Dispose(); throw; }
        }

        public static List<Category> GetCategories()
        {
            var result = new List<Category>();
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(@"SELECT c.Id, c.Name, c.MonthlyBudget, c.ColorArgb,
                ISNULL(SUM(e.Amount), 0) AS Spent FROM Categories c LEFT JOIN Expenses e ON e.CategoryId = c.Id
                AND e.ExpenseDate >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)
                AND e.ExpenseDate < DATEADD(MONTH, 1, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1))
                GROUP BY c.Id, c.Name, c.MonthlyBudget, c.ColorArgb ORDER BY c.Name", connection))
            using (var reader = command.ExecuteReader())
                while (reader.Read())
                    result.Add(new Category { Id = reader.GetInt32(0), Name = reader.GetString(1), MonthlyBudget = reader.GetDecimal(2), ColorValue = Color.FromArgb(reader.GetInt32(3)), Spent = reader.GetDecimal(4) });
            return result;
        }

        public static List<Expense> GetExpenses(DateTime from, DateTime to, string category, string search)
        {
            var result = new List<Expense>();
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(@"SELECT e.Id, e.ExpenseDate, e.Description, c.Name, e.Amount, ISNULL(e.Notes, '')
                FROM Expenses e INNER JOIN Categories c ON c.Id = e.CategoryId
                WHERE e.ExpenseDate >= @from AND e.ExpenseDate <= @to
                  AND (@category = N'' OR c.Name = @category)
                  AND (@search = N'' OR e.Description LIKE N'%' + @search + N'%')
                ORDER BY e.ExpenseDate DESC, e.Id DESC", connection))
            {
                command.Parameters.Add("@from", SqlDbType.Date).Value = from.Date;
                command.Parameters.Add("@to", SqlDbType.Date).Value = to.Date;
                command.Parameters.Add("@category", SqlDbType.NVarChar, 100).Value = category ?? string.Empty;
                command.Parameters.Add("@search", SqlDbType.NVarChar, 250).Value = search ?? string.Empty;
                var table = new DataTable();
                using (var adapter = new SqlDataAdapter(command))
                    adapter.Fill(table);
                foreach (DataRow row in table.Rows)
                    result.Add(new Expense { Id = (int)row[0], Date = (DateTime)row[1], Description = (string)row[2], CategoryName = (string)row[3], Amount = (decimal)row[4], Notes = (string)row[5] });
            }
            return result;
        }

        public static void AddExpense(Expense expense)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    int categoryId;
                    using (var categoryCommand = new SqlCommand("SELECT Id FROM Categories WHERE Name=@category", connection, transaction))
                    {
                        categoryCommand.Parameters.Add("@category", SqlDbType.NVarChar, 100).Value = expense.CategoryName;
                        var value = categoryCommand.ExecuteScalar();
                        if (value == null) throw new InvalidOperationException("التصنيف المختار غير موجود.");
                        categoryId = (int)value;
                    }

                    using (var insert = new SqlCommand("INSERT INTO Expenses (ExpenseDate, Description, CategoryId, Amount, Notes) VALUES (@date, @description, @categoryId, @amount, @notes)", connection, transaction))
                    {
                        AddExpenseParameters(insert, expense);
                        insert.Parameters.Add("@categoryId", SqlDbType.Int).Value = categoryId;
                        insert.ExecuteNonQuery();
                    }

                    using (var summary = new SqlCommand(@"MERGE MonthlySummaries AS target
                        USING (SELECT @year AS SummaryYear, @month AS SummaryMonth, @amount AS TotalAmount) AS source
                        ON target.SummaryYear = source.SummaryYear AND target.SummaryMonth = source.SummaryMonth
                        WHEN MATCHED THEN UPDATE SET TotalAmount = target.TotalAmount + source.TotalAmount
                        WHEN NOT MATCHED THEN INSERT (SummaryYear, SummaryMonth, TotalAmount)
                        VALUES (source.SummaryYear, source.SummaryMonth, source.TotalAmount);", connection, transaction))
                    {
                        summary.Parameters.Add("@year", SqlDbType.Int).Value = expense.Date.Year;
                        summary.Parameters.Add("@month", SqlDbType.Int).Value = expense.Date.Month;
                        AddMoney(summary, "@amount", expense.Amount);
                        summary.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
                catch { transaction.Rollback(); throw; }
            }
        }

        private static void RebuildSummaries(SqlConnection connection, SqlTransaction transaction)
        {
            using (var command = new SqlCommand(@"DELETE FROM MonthlySummaries;
                INSERT INTO MonthlySummaries (SummaryYear, SummaryMonth, TotalAmount)
                SELECT YEAR(ExpenseDate), MONTH(ExpenseDate), SUM(Amount)
                FROM Expenses GROUP BY YEAR(ExpenseDate), MONTH(ExpenseDate);", connection, transaction))
                command.ExecuteNonQuery();
        }

        private static void AddMoney(SqlCommand command, string name, decimal value)
        {
            if (value < 0 || value > 9999999999999999.99m || decimal.Round(value, 2) != value)
                throw new ArgumentOutOfRangeException(name, "Use a non-negative amount with at most two decimal places.");
            var parameter = command.Parameters.Add(name, SqlDbType.Decimal);
            parameter.Precision = 18;
            parameter.Scale = 2;
            parameter.Value = value;
        }

        private static void AddExpenseParameters(SqlCommand command, Expense expense)
        {
            command.Parameters.Add("@date", SqlDbType.Date).Value = expense.Date.Date;
            command.Parameters.Add("@description", SqlDbType.NVarChar, 250).Value = expense.Description;
            AddMoney(command, "@amount", expense.Amount);
            command.Parameters.Add("@notes", SqlDbType.NVarChar, 1000).Value = expense.Notes ?? string.Empty;
        }

        public static void UpdateExpense(Expense expense)
        {
            ExecuteExpense("UPDATE e SET ExpenseDate=@date, Description=@description, CategoryId=c.Id, Amount=@amount, Notes=@notes FROM Expenses e INNER JOIN Categories c ON c.Name=@category WHERE e.Id=@id", expense, true);
        }

        public static decimal GetTotalExpenses(DateTime from, DateTime to)
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand("SELECT ISNULL(SUM(Amount), 0) FROM Expenses WHERE ExpenseDate BETWEEN @from AND @to", connection))
            {
                command.Parameters.Add("@from", SqlDbType.Date).Value = from.Date;
                command.Parameters.Add("@to", SqlDbType.Date).Value = to.Date;
                return Convert.ToDecimal(command.ExecuteScalar());
            }
        }

        public static decimal GetTotalBudget()
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand("SELECT ISNULL(SUM(MonthlyBudget), 0) FROM Categories", connection))
                return Convert.ToDecimal(command.ExecuteScalar());
        }

        public static List<CategorySpending> GetCategorySpending(DateTime? from = null, DateTime? to = null)
        {
            var result = new List<CategorySpending>();
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(@"SELECT c.Name, c.MonthlyBudget, c.ColorArgb, ISNULL(SUM(e.Amount), 0)
                FROM Categories c LEFT JOIN Expenses e ON e.CategoryId = c.Id
                AND (@from IS NULL OR e.ExpenseDate >= @from) AND (@to IS NULL OR e.ExpenseDate <= @to)
                GROUP BY c.Name, c.MonthlyBudget, c.ColorArgb ORDER BY SUM(e.Amount) DESC", connection))
            {
                command.Parameters.Add("@from", SqlDbType.Date).Value = (object)from?.Date ?? DBNull.Value;
                command.Parameters.Add("@to", SqlDbType.Date).Value = (object)to?.Date ?? DBNull.Value;
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                        result.Add(new CategorySpending { Name = reader.GetString(0), Budget = reader.GetDecimal(1), Color = Color.FromArgb(reader.GetInt32(2)), Amount = reader.GetDecimal(3) });
            }
            return result;
        }

        public static List<MonthlySpending> GetMonthlySpending(int year, int monthCount)
        {
            var result = new List<MonthlySpending>();
            var start = new DateTime(year, 1, 1);
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(@"SELECT MONTH(ExpenseDate), ISNULL(SUM(Amount), 0) FROM Expenses
                WHERE ExpenseDate >= @start AND ExpenseDate < DATEADD(MONTH, @count, @start)
                GROUP BY MONTH(ExpenseDate) ORDER BY MONTH(ExpenseDate)", connection))
            {
                command.Parameters.Add("@start", SqlDbType.Date).Value = start;
                command.Parameters.Add("@count", SqlDbType.Int).Value = monthCount;
                using (var reader = command.ExecuteReader())
                    while (reader.Read())
                        result.Add(new MonthlySpending { Label = UiText.MonthNames[reader.GetInt32(0) - 1], Amount = reader.GetDecimal(1) });
            }
            var filled = new List<MonthlySpending>();
            for (int month = 0; month < Math.Min(12, monthCount); month++)
            {
                string label = UiText.MonthNames[month];
                filled.Add(result.Find(item => item.Label == label) ?? new MonthlySpending { Label = label, Amount = 0 });
            }
            return filled;
        }

        private static void ExecuteExpense(string sql, Expense expense, bool includeId)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add("@date", SqlDbType.Date).Value = expense.Date.Date;
                command.Parameters.Add("@description", SqlDbType.NVarChar, 250).Value = expense.Description;
                command.Parameters.Add("@category", SqlDbType.NVarChar, 100).Value = expense.CategoryName;
                AddMoney(command, "@amount", expense.Amount);
                command.Parameters.Add("@notes", SqlDbType.NVarChar, 1000).Value = expense.Notes ?? string.Empty;
                if (includeId) command.Parameters.Add("@id", SqlDbType.Int).Value = expense.Id;
                if (command.ExecuteNonQuery() != 1) throw new InvalidOperationException("Expense or category no longer exists.");
                RebuildSummaries(connection, transaction);
                transaction.Commit();
            }
        }

        public static void DeleteExpense(int id)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction())
            using (var command = new SqlCommand("DELETE FROM Expenses WHERE Id=@id", connection, transaction))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                command.ExecuteNonQuery();
                RebuildSummaries(connection, transaction);
                transaction.Commit();
            }
        }

        public static void AddCategory(Category category)
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand("INSERT INTO Categories (Name, MonthlyBudget, ColorArgb) VALUES (@name, @budget, @color)", connection))
            {
                command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = category.Name;
                AddMoney(command, "@budget", category.MonthlyBudget);
                command.Parameters.Add("@color", SqlDbType.Int).Value = category.ColorValue.ToArgb();
                command.ExecuteNonQuery();
            }
        }

        public static void UpdateCategory(Category category)
        {
            using (var connection = OpenConnection())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    using (var command = new SqlCommand("UPDATE Categories SET Name=@name, MonthlyBudget=@budget, ColorArgb=@color WHERE Id=@id", connection, transaction))
                    {
                        command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = category.Name;
                        AddMoney(command, "@budget", category.MonthlyBudget);
                        command.Parameters.Add("@color", SqlDbType.Int).Value = category.ColorValue.ToArgb();
                        command.Parameters.Add("@id", SqlDbType.Int).Value = category.Id;
                        command.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
                catch { transaction.Rollback(); throw; }
            }
        }

        public static void DeleteCategory(int id)
        {
            ExecuteNonQuery("DELETE FROM Categories WHERE Id=@id", id);
        }

        private static void ExecuteNonQuery(string sql, int id)
        {
            using (var connection = OpenConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                command.ExecuteNonQuery();
            }
        }
    }
}
