using Masareefy.Helpers;
using Masareefy.Forms;
using Masareefy.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using System.Drawing;
using System.Windows.Forms;

class Checks
{
    static int count;
    static void Check(bool ok, string name) { if (!ok) throw new Exception(name); Console.WriteLine("PASS " + name); count++; }
    static decimal Scalar(string sql) { using var c = DatabaseService.OpenConnection(); using var cmd = new SqlCommand(sql, c); return Convert.ToDecimal(cmd.ExecuteScalar()); }
    [STAThread]
    static void Main(string[] args)
    {
        if (!(Environment.GetEnvironmentVariable("MASAREEFY_DATABASE") ?? "").StartsWith("MasareefyCheck")) throw new Exception("Set MASAREEFY_DATABASE to an isolated MasareefyCheck... database.");
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("MASAREEFY_USERS_PATH"))) throw new Exception("Set an isolated MASAREEFY_USERS_PATH.");
        var accountPath = Environment.GetEnvironmentVariable("MASAREEFY_USERS_PATH");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(accountPath)));
        if (!File.Exists(accountPath))
        {
            using var legacy = new SqliteConnection("Data Source=" + accountPath); legacy.Open();
            using var create = legacy.CreateCommand();
            create.CommandText = "CREATE TABLE Users (UserName TEXT NOT NULL COLLATE NOCASE PRIMARY KEY, PasswordSalt TEXT NOT NULL, PasswordHash TEXT NOT NULL, RecoverySalt TEXT NOT NULL, RecoveryHash TEXT NOT NULL);";
            create.ExecuteNonQuery();
        }
        DatabaseService.Initialize();
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        if (args.Contains("--preview"))
        {
            UiText.SetLanguage(!args.Contains("--english"));
            Session.UserName = "Preview student";
            var preview = new MainForm();
            if (args.Contains("--small")) preview.Load += (s,e) => { preview.WindowState=FormWindowState.Normal; preview.Size=new Size(1024,700); };
            Application.Run(preview); return;
        }
        var suffix = Guid.NewGuid().ToString("N")[..8];
        string user = "check_" + suffix;
        Check(UserAccountStore.Register(user, "StudyPass!123", out var code, out _), "register");
        Check(!UserAccountStore.Register(user.ToUpperInvariant(), "StudyPass!123", out _, out _), "duplicate username case insensitive");
        Check(UserAccountStore.VerifyCredentials(user, "StudyPass!123"), "password verification");
        Check(!UserAccountStore.VerifyCredentials(user, "wrong"), "reject wrong password");
        Check(UserAccountStore.GetRecoveryCode(user) == code, "DPAPI recovery round trip");
        Check(!UserAccountStore.ResetPassword(user, "bad", "NewPass!123", out _), "reject wrong recovery code");
        Check(UserAccountStore.ResetPassword(user, code.ToLowerInvariant(), "NewPass!123", out _), "reset password");
        Check(!UserAccountStore.VerifyCredentials(user, "StudyPass!123") && UserAccountStore.VerifyCredentials(user, "NewPass!123"), "old password invalid after reset");
        Session.UserName = user;
        var replacement = UserAccountStore.RegenerateRecoveryCode(user);
        Check(replacement != code && UserAccountStore.GetRecoveryCode(user) == replacement, "rotate recovery code");
        Check(!UserAccountStore.ResetPassword(user, code, "Another!123", out _), "old recovery code invalid after rotation");
        // Apostrophe and SQL-like content must round-trip as data.
        var category = new Category { Name = "Study ' " + suffix, MonthlyBudget = 1000.25m, ColorValue = Color.Teal };
        DatabaseService.AddCategory(category);
        category = DatabaseService.GetCategories().Single(c => c.Name == category.Name);
        Check(category.MonthlyBudget == 1000.25m, "category create and decimal precision");
        var expense = new Expense { CategoryName = category.Name, Date = new DateTime(2035, 1, 12), Description = "Lunch '; DROP TABLE Expenses; --", Amount = 123.45m, Notes = "اختبار" };
        DatabaseService.AddExpense(expense);
        expense = DatabaseService.GetExpenses(new DateTime(2035,1,1), new DateTime(2035,12,31), category.Name, "DROP TABLE").Single();
        Check(expense.Amount == 123.45m, "expense create, filter, parameter safety");
        Check(Scalar("SELECT TotalAmount FROM MonthlySummaries WHERE SummaryYear=2035 AND SummaryMonth=1") == 123.45m, "summary on insert");
        expense.Date = new DateTime(2035,2,4); expense.Amount = 200.02m;
        DatabaseService.UpdateExpense(expense);
        Check(Scalar("SELECT COUNT(*) FROM MonthlySummaries WHERE SummaryYear=2035 AND SummaryMonth=1") == 0 && Scalar("SELECT TotalAmount FROM MonthlySummaries WHERE SummaryYear=2035 AND SummaryMonth=2") == 200.02m, "move expense across months updates both summaries");
        bool blocked = false; try { DatabaseService.DeleteCategory(category.Id); } catch (SqlException) { blocked = true; }
        Check(blocked, "foreign key prevents deleting a used category");
        decimal before = Scalar("SELECT COUNT(*) FROM Expenses");
        blocked = false; try { DatabaseService.AddExpense(new Expense { CategoryName = category.Name, Date = DateTime.Today, Description = "rollback", Amount = -1 }); } catch (Exception) { blocked = true; }
        Check(blocked && Scalar("SELECT COUNT(*) FROM Expenses") == before, "failed write rolls back");
        category.Name += " edited"; DatabaseService.UpdateCategory(category);
        Check(DatabaseService.GetExpenses(new DateTime(2035,1,1), new DateTime(2035,12,31), category.Name, "").Count == 1, "category rename preserves foreign key relationship");
        DatabaseService.DeleteExpense(expense.Id);
        Check(Scalar("SELECT COUNT(*) FROM MonthlySummaries WHERE SummaryYear=2035 AND SummaryMonth=2") == 0, "delete last expense removes stale summary");
        DatabaseService.DeleteCategory(category.Id);
        Check(!DatabaseService.GetCategories().Any(c=>c.Id == category.Id), "category delete");
        foreach (bool arabic in new[] {true, false})
        {
            UiText.SetLanguage(arabic);
            using var login = new LoginForm(); login.Show(); Application.DoEvents();
            Check(login.RightToLeft == UiText.Direction, "login direction " + (arabic ? "AR" : "EN")); var picker = login.Controls.OfType<ComboBox>().Single();
            picker.SelectedIndex = arabic ? 1 : 0; Application.DoEvents();
            Check(login.RightToLeft == UiText.Direction && login.Controls.OfType<Button>().Any(b=>b.Text == UiText.T("تسجيل الدخول")), "instant language toggle " + (arabic ? "AR to EN" : "EN to AR"));
            UiText.SetLanguage(arabic); login.Close();
            using var main = new MainForm(); main.Show();
            Check(main.Controls.OfType<Panel>().SelectMany(p=>p.Controls.OfType<Label>()).Any(label=>label.Text == "Masareefy"), "brand remains unchanged " + (arabic ? "AR" : "EN"));
            main.WindowState = FormWindowState.Normal; main.Size = new Size(1024, 700);
            foreach (var page in new[]{"dashboard","expenses","categories","reports","server"}) { main.Navigate(page); Application.DoEvents(); }
            Check(main.Controls.OfType<StatusStrip>().Any(), "all pages render and status bar exists " + (arabic ? "AR" : "EN")); var status = main.Controls.OfType<StatusStrip>().Single();
            status.Items.OfType<ToolStripButton>().Last().PerformClick(); Application.DoEvents();
            Check(main.LogoutRequested && !main.Visible, "logout closes authenticated window " + (arabic ? "AR" : "EN"));
            using var ed = new ExpenseDialog(); ed.Show(); Application.DoEvents(); ed.Close();
            using var cd = new CategoryDialog(); cd.Show(); Application.DoEvents(); cd.Close();
            using var signup = new SignUpForm(); signup.Show(); Application.DoEvents(); signup.Close();
            using var reset = new ForgotPasswordForm(); reset.Show(); Application.DoEvents(); reset.Close();
        }
        using (var db = new SqliteConnection("Data Source=" + accountPath))
        {
            db.Open(); using var columns = db.CreateCommand();
            columns.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Users') WHERE name='RecoveryProtected'";
            Check(Convert.ToInt32(columns.ExecuteScalar()) == 1, "SQLite legacy schema upgraded");
        }
        Check(Scalar("SELECT COUNT(*) FROM Categories") > 0, "seed data preserved");
        Session.Clear(); Check(Session.UserName == "" && Session.RecoveryCode == null, "session clear");
        // Reinitializing an empty expense table must not resurrect deleted demo records.
        using (var db = DatabaseService.OpenConnection())
        using (var clear = new SqlCommand("DELETE FROM Expenses; DELETE FROM MonthlySummaries",db)) clear.ExecuteNonQuery();
        DatabaseService.Initialize();
        Check(Scalar("SELECT COUNT(*) FROM Expenses") == 0, "deleted expenses are not reseeded on restart");
        UiText.SetLanguage(true);
        Console.WriteLine($"ALL {count} CHECKS PASSED");
    }
}
