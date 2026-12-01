using Masareefy.Helpers;
using Masareefy.Forms;
using Masareefy.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;

class Checks
{
    static int count;
    const string Password="Isolation!123";
    static readonly DateTime From=new DateTime(2037,1,1), To=new DateTime(2037,12,31);
    static void Check(bool ok,string name) { if(!ok) throw new Exception(name);Console.WriteLine("PASS "+name);count++; }
    static decimal Scalar(string sql) {using var db=DatabaseService.OpenConnection();using var command=new SqlCommand(sql,db);return Convert.ToDecimal(command.ExecuteScalar());}
    static void Blocked(Action action,string name) {bool blocked=false;try{action();}catch(InvalidOperationException){blocked=true;}catch(SqlException){blocked=true;}Check(blocked,name);}
    static void SignIn(string user) {Check(UserAccountStore.SignIn(user,Password),"sign in "+user);}
    static void LegacyAccount(SqliteConnection connection,string name)
    {
        var salt=RandomNumberGenerator.GetBytes(16);
        var hash=Rfc2898DeriveBytes.Pbkdf2(Password,salt,600000,HashAlgorithmName.SHA256,32);
        using var command=connection.CreateCommand();
        command.CommandText="INSERT INTO Users VALUES($name,$salt,$hash,$salt,$hash)";
        command.Parameters.AddWithValue("$name",name);command.Parameters.AddWithValue("$salt",Convert.ToBase64String(salt));command.Parameters.AddWithValue("$hash",Convert.ToBase64String(hash));command.ExecuteNonQuery();
    }
    static void SeedLegacy(string path,bool ambiguous,bool noOwner)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        if(File.Exists(path)) throw new Exception("Use a new SQLite path for each migration test run.");
        using(var sqlite=new SqliteConnection("Data Source="+path))
        {
            sqlite.Open();using var create=sqlite.CreateCommand();
            create.CommandText="CREATE TABLE Users(UserName TEXT NOT NULL COLLATE NOCASE PRIMARY KEY,PasswordSalt TEXT NOT NULL,PasswordHash TEXT NOT NULL,RecoverySalt TEXT NOT NULL,RecoveryHash TEXT NOT NULL);";create.ExecuteNonQuery();
            if(!noOwner)LegacyAccount(sqlite,"owner_a");if(ambiguous)LegacyAccount(sqlite,"owner_b");
        }
        string database=Environment.GetEnvironmentVariable("MASAREEFY_DATABASE");
        using(var master=new SqlConnection(@"Server=(localdb)\MSSQLLocalDB;Integrated Security=True;TrustServerCertificate=True;"))
        {master.Open();using var create=new SqlCommand($"IF DB_ID(N'{database}') IS NOT NULL THROW 50000,'Use a new test database.',1; CREATE DATABASE [{database}];",master);create.ExecuteNonQuery();}
        using(var db=DatabaseService.OpenConnection())
        using(var create=new SqlCommand(@"CREATE TABLE Categories(Id INT IDENTITY PRIMARY KEY,Name NVARCHAR(100) NOT NULL UNIQUE,MonthlyBudget DECIMAL(18,2) NOT NULL CHECK(MonthlyBudget>=0),ColorArgb INT NOT NULL);
CREATE TABLE Expenses(Id INT IDENTITY PRIMARY KEY,ExpenseDate DATE NOT NULL,Description NVARCHAR(250) NOT NULL,CategoryId INT NOT NULL REFERENCES Categories(Id),Amount DECIMAL(18,2) NOT NULL CHECK(Amount>0),Notes NVARCHAR(1000));
CREATE TABLE MonthlySummaries(SummaryYear INT NOT NULL,SummaryMonth INT NOT NULL,TotalAmount DECIMAL(18,2) NOT NULL,CONSTRAINT PK_MonthlySummaries PRIMARY KEY(SummaryYear,SummaryMonth));
INSERT INTO Categories VALUES(N'تصنيف قديم',1234.56,-16711936);
INSERT INTO Expenses VALUES('20370312',N'مصروف قديم',1,77.65,N'ملاحظات محفوظة');
INSERT INTO MonthlySummaries VALUES(2037,3,77.65);",db))create.ExecuteNonQuery();
    }
    [STAThread]
    static void Main(string[] args)
    {
        string database=Environment.GetEnvironmentVariable("MASAREEFY_DATABASE")??"";
        string path=Environment.GetEnvironmentVariable("MASAREEFY_USERS_PATH");
        if(!System.Text.RegularExpressions.Regex.IsMatch(database,@"^MasareefyCheck[A-Za-z0-9_]+$")||string.IsNullOrEmpty(path))throw new Exception("Use isolated MasareefyCheck... SQL and SQLite paths.");
        bool ambiguous=args.Contains("--ambiguous"),noOwner=args.Contains("--no-owner");
        if(args.Contains("--fresh"))
        {
            DatabaseService.Initialize();
            Check(Scalar("SELECT COUNT(*) FROM Categories")==0&&Scalar("SELECT COUNT(*) FROM Expenses")==0,"fresh install contains no shared seed data");
            Check(UserAccountStore.Register("fresh_a",Password,out _,out _)&&UserAccountStore.Register("fresh_b",Password,out _,out _),"two accounts register on fresh install");
            SignIn("fresh_a");DatabaseService.AddCategory(new Category{Name="Private",MonthlyBudget=5,ColorValue=Color.Teal});
            SignIn("fresh_b");Check(DatabaseService.GetCategories().Count==0,"fresh second account has independent empty ledger");
            Application.SetHighDpiMode(HighDpiMode.SystemAware);Application.EnableVisualStyles();
            using var empty=new ExpenseDialog();empty.Show();Application.DoEvents();Check(empty.Visible,"empty-account expense dialog opens without selected-category failure");empty.Close();
            Finish();return;
        }
        SeedLegacy(path,ambiguous,noOwner);
        DatabaseService.Initialize();
        Check(File.Exists(DatabaseService.LastMigrationBackupPath),"SQL backup created before legacy migration");
        Check(Scalar("SELECT COUNT(*) FROM Categories")==1&&Scalar("SELECT COUNT(*) FROM Expenses")==1&&Scalar("SELECT SUM(Amount) FROM Expenses")==77.65m,"legacy record counts and amounts preserved");
        Check(Scalar("SELECT COUNT(*) FROM Expenses WHERE Id=1 AND CategoryId=1 AND Description=N'مصروف قديم' AND Notes=N'ملاحظات محفوظة' AND ExpenseDate='20370312'")==1,"legacy IDs, date, text and relationship preserved");
        Check(Scalar("SELECT SUM(TotalAmount) FROM LegacyMonthlySummaries")==77.65m,"old summary snapshot retained");
        Blocked(()=>DatabaseService.GetCategories(),"financial reads reject signed-out session");
        if(ambiguous||noOwner)
        {
            Check(Scalar("SELECT COUNT(*) FROM Categories WHERE UserId IS NULL")==1&&Scalar("SELECT COUNT(*) FROM Expenses WHERE UserId IS NULL")==1,"ambiguous legacy ownership retained without disclosure");
            if(noOwner)Check(UserAccountStore.Register("owner_a",Password,out _,out _),"new account after ownerless migration");
            SignIn("owner_a");Check(DatabaseService.GetCategories().Count==0&&DatabaseService.GetExpenses(From,To,"","").Count==0,"legacy data not silently claimed by account");
            DatabaseService.Initialize();Check(Scalar("SELECT COUNT(*) FROM Expenses WHERE UserId IS NULL")==1,"restart never assigns preserved ownerless records to first new account");
            if(ambiguous){SignIn("owner_b");Check(DatabaseService.GetTotalExpenses(From,To)==0,"second account cannot see unassigned legacy amounts");}
            Finish();return;
        }
        Check(UserAccountStore.VerifyCredentials("OWNER_A",Password),"old password still validates after SQLite identity migration");
        var id=UserAccountStore.GetAccountIdentities().Single().UserId;
        Check(id!=Guid.Empty,"legacy account receives stable nonempty GUID");
        SignIn("OWNER_A");Check(Session.UserId==id&&Session.UserName=="owner_a","case-insensitive login retains canonical identity");
        Check(DatabaseService.GetCategories().Single().MonthlyBudget==1234.56m&&DatabaseService.GetExpenses(From,To,"","").Single().Amount==77.65m,"sole legacy owner retains its records");
        Check(DatabaseService.GetTotalExpenses(From,To)==77.65m&&DatabaseService.GetTotalBudget()==1234.56m,"legacy totals scoped to original owner");
        DatabaseService.Initialize();Check(UserAccountStore.GetAccountIdentities().Single().UserId==id&&Scalar("SELECT COUNT(*) FROM Expenses")==1,"migration rerun is idempotent and identity stable");
        Check(UserAccountStore.Register("owner_b",Password,out var recovery,out _),"register second account");
        Check(!UserAccountStore.Register("OWNER_B",Password,out _,out _),"duplicate name rejected case-insensitively");
        Check(UserAccountStore.GetRecoveryCode("owner_b")==recovery,"DPAPI recovery code round trip");
        Check(!UserAccountStore.SignIn("owner_b","wrong")&&Session.UserId==Guid.Empty,"failed sign-in clears previous identity");
        SignIn("owner_a");
        var categoryA=new Category{Name="Shared ' label",MonthlyBudget=1000.25m,ColorValue=Color.Teal};DatabaseService.AddCategory(categoryA);
        categoryA=DatabaseService.GetCategories().Single(c=>c.Name==categoryA.Name);
        var expenseA=new Expense{Date=new DateTime(2037,1,2),Description="A '; DROP TABLE Expenses; --",Amount=123.45m,CategoryName=categoryA.Name,Notes="A"};DatabaseService.AddExpense(expenseA);
        expenseA=DatabaseService.GetExpenses(From,To,categoryA.Name,"DROP TABLE").Single();
        Check(expenseA.Amount==123.45m,"A create and parameterized search preserve decimals");
        Guid ownerA=Session.UserId;
        SignIn("owner_b");Guid ownerB=Session.UserId;
        Check(ownerA!=ownerB,"two accounts have distinct persistent IDs");
        Check(DatabaseService.GetCategories().Count==0&&DatabaseService.GetExpenses(From,To,"","").Count==0,"new B ledger contains no A categories or expenses");
        Check(DatabaseService.GetTotalBudget()==0&&DatabaseService.GetTotalExpenses(From,To)==0,"B totals exclude A data");
        Check(DatabaseService.GetCategorySpending(From,To).Count==0&&DatabaseService.GetMonthlySpending(2037,12).All(x=>x.Amount==0),"B category and monthly reports exclude A data");
        Blocked(()=>DatabaseService.UpdateExpense(expenseA),"B cannot update A expense by ID");
        Blocked(()=>DatabaseService.DeleteExpense(expenseA.Id),"B cannot delete A expense by ID");
        Blocked(()=>DatabaseService.UpdateCategory(categoryA),"B cannot update A category by ID");
        Blocked(()=>DatabaseService.DeleteCategory(categoryA.Id),"B cannot delete A category by ID");
        Blocked(()=>DatabaseService.AddExpense(new Expense{CategoryName="تصنيف قديم",Description="Cross account",Date=From,Amount=1}),"B cannot insert into an A-only category name");
        var categoryB=new Category{Name=categoryA.Name,MonthlyBudget=500.50m,ColorValue=Color.Blue};DatabaseService.AddCategory(categoryB);
        categoryB=DatabaseService.GetCategories().Single();
        Check(categoryB.Id!=categoryA.Id&&categoryB.MonthlyBudget==500.50m,"same category name allowed in separate accounts");
        Blocked(()=>DatabaseService.AddCategory(categoryB),"duplicate category rejected within same account");
        var expenseB=new Expense{Date=new DateTime(2037,1,3),Description="B only",Amount=50.25m,CategoryName=categoryB.Name,Notes="B"};DatabaseService.AddExpense(expenseB);
        expenseB=DatabaseService.GetExpenses(From,To,"","").Single();
        Check(DatabaseService.GetTotalExpenses(From,To)==50.25m&&DatabaseService.GetTotalBudget()==500.50m,"B financial totals contain only B data");
        Check(DatabaseService.GetCategorySpending(From,To).Single().Amount==50.25m&&DatabaseService.GetMonthlySpending(2037,12)[0].Amount==50.25m,"B report charts contain only B amounts");
        using(var db=DatabaseService.OpenConnection())using(var bad=new SqlCommand("INSERT INTO Expenses(UserId,ExpenseDate,Description,CategoryId,Amount) VALUES(@owner,'20370101',N'forged',@category,1)",db))
        {bad.Parameters.AddWithValue("@owner",ownerB);bad.Parameters.AddWithValue("@category",categoryA.Id);Blocked(()=>bad.ExecuteNonQuery(),"SQL composite FK rejects foreign-owned category even outside service");}
        expenseB.Date=new DateTime(2037,2,4);expenseB.Amount=200.02m;DatabaseService.UpdateExpense(expenseB);
        Check(DatabaseService.GetMonthlySpending(2037,12)[0].Amount==0&&DatabaseService.GetMonthlySpending(2037,12)[1].Amount==200.02m,"B cross-month update refreshes only B reports");
        Check(Scalar($"SELECT TotalAmount FROM MonthlySummaries WHERE UserId='{ownerA}' AND SummaryYear=2037 AND SummaryMonth=1")==123.45m,"B update preserves A stored summary");
        Blocked(()=>DatabaseService.DeleteCategory(categoryB.Id),"FK prevents deletion of own used category");
        var before=Scalar("SELECT COUNT(*) FROM Expenses");Blocked(()=>DatabaseService.AddExpense(new Expense{Date=From,CategoryName=categoryB.Name,Description="bad",Amount=0}),"invalid expense rolls back");Check(Scalar("SELECT COUNT(*) FROM Expenses")==before,"failed insert leaves all accounts unchanged");
        categoryB.Name="B renamed";DatabaseService.UpdateCategory(categoryB);
        Check(DatabaseService.GetExpenses(From,To,categoryB.Name,"").Single().Id==expenseB.Id,"own category rename preserves expense relationship");
        SignIn("owner_a");Check(DatabaseService.GetExpenses(From,To,categoryA.Name,"").Single().Amount==123.45m&&DatabaseService.GetCategories().Any(c=>c.Name==categoryA.Name),"A values unchanged after all B mutation attempts");
        Blocked(()=>DatabaseService.DeleteExpense(expenseB.Id),"A cannot delete B expense by ID");Blocked(()=>DatabaseService.UpdateCategory(categoryB),"A cannot edit B category by ID");
        Check(DatabaseService.GetTotalExpenses(From,To)==201.10m&&DatabaseService.GetCategorySpending(From,To).Sum(x=>x.Amount)==201.10m,"A reports include own legacy and new amounts only");
        SignIn("owner_b");var newCode=UserAccountStore.RegenerateRecoveryCode("owner_b");Check(newCode!=recovery,"authenticated user rotates recovery code");Check(!UserAccountStore.ResetPassword("owner_b",recovery,"Changed!123",out _),"old recovery code rejected");Check(UserAccountStore.ResetPassword("owner_b",newCode,Password,out _),"reset retains account ID and password verification");
        Application.SetHighDpiMode(HighDpiMode.SystemAware);Application.EnableVisualStyles();
        foreach(bool arabic in new[]{true,false})
        {
            UiText.SetLanguage(arabic);
            foreach(string user in new[]{"owner_a","owner_b"})
            {
                SignIn(user);using var main=new MainForm();main.Show();main.WindowState=FormWindowState.Normal;main.Size=new Size(1024,700);
                foreach(var page in new[]{"dashboard","expenses","categories","reports","server"}) {main.Navigate(page);Application.DoEvents();}
                Check(main.Controls.OfType<StatusStrip>().Any(),"all views render for "+user+(arabic?" AR":" EN"));
                main.Controls.OfType<StatusStrip>().Single().Items.OfType<ToolStripButton>().Last().PerformClick();Application.DoEvents();Check(main.LogoutRequested&&!main.Visible,"logout closes account views "+user+(arabic?" AR":" EN"));Session.Clear();
            }
            using var login=new LoginForm();login.Show();Application.DoEvents();login.Controls.OfType<ComboBox>().Single().SelectedIndex=arabic?1:0;Application.DoEvents();Check(login.RightToLeft==UiText.Direction,"instant login language toggle");login.Close();
        }
        SignIn("owner_b");DatabaseService.DeleteExpense(expenseB.Id);DatabaseService.DeleteCategory(categoryB.Id);
        Check(DatabaseService.GetExpenses(From,To,"","").Count==0&&DatabaseService.GetCategories().Count==0,"B deletes only own ledger");
        Check(Scalar($"SELECT COUNT(*) FROM MonthlySummaries WHERE UserId='{ownerB}'")==0,"B deletion removes only B summaries");
        SignIn("owner_a");Check(DatabaseService.GetExpenses(From,To,"","").Count==2,"A legacy and new rows survive B deletion");
        Session.Clear();Check(Session.UserId==Guid.Empty&&Session.UserName==""&&Session.RecoveryCode==null,"logout clears all identity state");Blocked(()=>DatabaseService.GetTotalExpenses(From,To),"signed-out reports rejected");
        Finish();
    }
    static void Finish(){UiText.SetLanguage(true);Session.Clear();Console.WriteLine($"ALL {count} CHECKS PASSED");}
}
