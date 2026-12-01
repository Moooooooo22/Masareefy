<div dir="rtl">

# مصاريفي | Masareefy 💚

### من أول تسجيل الدخول لآخر `transaction.Commit()`

تطبيق Desktop لمتابعة المصاريف والميزانيات، معمول بـ **C# وWindows Forms و.NET 8** لمشروع CS312. الدليل ده خريطة تشغيل وفهم ومناقشة: هتعرف البيانات فين، كل ملف بيعمل إيه، وإزاي تعدّل حاجة وتثبت إنها اشتغلت.

**واجهة عربي / English · RTL / LTR · SQL Server LocalDB · SQLite · ADO.NET**

> الحسابات في SQLite، والمصاريف في SQL Server. المستخدمون يشتركون في نفس دفتر المصاريف على الجهاز؛ تسجيل الدخول لا يعني وجود مصاريف منفصلة لكل حساب.

[ملف واحد لمذاكرة التيم](docs/TEAM_STUDY_AR.html) · [ابدأ التشغيل](#-تشغيل-المشروع) · [خريطة الداتابيز](#-خريطة-الداتابيز) · [ADO.NET عمليًا](#-adonet-جوه-المشروع) · [المناقشة](docs/DATABASE_DISCUSSION_AR.md) · [تمارين التعديل](docs/LIVE_DEMO_AR.md) · [نتائج المراجعة](docs/REVIEW_AR.md)

## 🎯 البرنامج بيعمل إيه؟

| الشاشة | وظيفتها | مصدر بياناتها |
|---|---|---|
| Sign in / Sign up | إنشاء حساب والتحقق من كلمة المرور | SQLite: `Users` |
| Reset password | التحقق من كود الاستعادة وتحديث هاش كلمة المرور | SQLite |
| Dashboard | إجمالي الشهر الحالي، الميزانية، أكبر تصنيف، ورسوم | SQL Server |
| Expenses | إضافة وتعديل وحذف، بحث بالوصف، تاريخ وتصنيف | SQL Server |
| Categories | اسم ولون وميزانية شهرية ونسبة استخدام | SQL Server |
| Reports | اختيار شهر وسنة وعرض أربع رسوم | SQL Server |
| Server | عرض توضيحي ببيانات أجهزة وعداد وزر حالة | محاكاة محلية، بلا sockets |
| Status bar | اتصال قاعدة البيانات، اسمك والجهاز، الاستعادة والخروج | اتصال فعلي بـSQL + الجلسة |

**CSV threading وnetworking متسابين عمدًا.** زر CSV يشرح أن التصدير لم ينفّذ بعد. زر السيرفر يغيّر العرض والعداد فقط، ومش بيشغّل اتصال شبكة.

## 🚀 تشغيل المشروع

### المتطلبات

- Windows؛ المشروع Windows Forms ولا يعمل كواجهة أصلية على Linux/macOS.
- Visual Studio مع **.NET desktop development** أو SDK يدعم بناء `net8.0-windows`.
- .NET 8 Windows Desktop Runtime عند تشغيل نسخة framework-dependent.
- SQL Server Express **LocalDB**، بالـinstance المعتاد `MSSQLLocalDB`.
- اتصال بالإنترنت أول restore لتنزيل NuGet packages.

### من PowerShell

```powershell
git clone https://github.com/Moooooooo22/Masareefy.git
cd Masareefy
sqllocaldb start MSSQLLocalDB
dotnet restore Masareefy.sln
dotnet build Masareefy.sln -c Release
dotnet run --project src/Masareefy -c Release
```

النسخة المعدّلة تُنشر على `main` بعد مراجعتها بفرع وPull Request؛ استخدم clone أو pull للحصول على آخر نسخة.

### من Visual Studio

1. افتح `Masareefy.sln`، ثم اختَر مشروع `Masareefy` كمشروع بداية عند الحاجة.
2. شغّل LocalDB ثم اضغط F5.
3. اختر العربية أو English من شاشة الدخول؛ اختيارك يُحفظ للتشغيل القادم.
4. أنشئ حسابًا: الاسم من 3 إلى 32 حرفًا، وكلمة المرور من 8 إلى 128 حرفًا.
5. احفظ كود الاستعادة، ثم سجّل الدخول.
6. افتح المصاريف. بيانات المثال بتاريخ **أكتوبر 2026**؛ Dashboard يعرض **الشهر الحالي**، لذلك ظهور صفر في شهر آخر طبيعي.

عند البداية: التطبيق ينشئ قاعدة المصاريف والجداول المفقودة، ويملأ بيانات المثال عند إنشاء جدول المصاريف لأول مرة. الحسابات تُجهّز عند أول استخدام لخدمة الحسابات. تشغيل البرنامج لا يحتاج تشغيل ملف SQL يدويًا.

### البناء والتوزيع

```powershell
# نسخة تحتاج .NET 8 Desktop Runtime
dotnet publish src/Masareefy -c Release -o publish

# نسخة تشمل runtime لنظام Windows x64
dotnet publish src/Masareefy -c Release -r win-x64 --self-contained true -o publish-win-x64
```

حتى النسخة التي تشمل .NET تحتاج تثبيت LocalDB. قواعد البيانات ليست جزءًا من exe، ولا ترفع قاعدة حساباتك إلى GitHub.

## 🗂️ خريطة الملفات

```text
Masareefy.sln                  ← الحل يحتوي الآن مشروع التطبيق فعليًا
src/Masareefy/
  Program.cs                   ← تجهيز SQL، الدخول، تشغيل الجلسة والخروج
  Forms/                       ← Login / SignUp / ForgotPassword / Main
                                وExpenseDialog / CategoryDialog
  Views/                       ← Dashboard / Expenses / Categories / Reports / Server
  Controls/                    ← أزرار ورسوم وعناصر GDI+ قابلة لإعادة الاستخدام
  Models/                      ← Expense / Category / ChartSlice
  Helpers/
    DatabaseService.cs         ← SQL Server وعمليات ADO.NET
    UserAccountStore.cs        ← SQLite والتحقق والتشفير
    UiText.cs                  ← قاموس الترجمة والاتجاه وحفظ اللغة
    Session.cs                 ← اسم المستخدم وكود الاستعادة أثناء الجلسة
    Theme.cs                   ← الألوان والخطوط والعناوين والجداول
database/
  Schema.sql                   ← المصدر الفعلي لـDDL وseed؛ مدمج داخل التطبيق
  MasareefyDb.sql              ← نقطة تشغيل يدوي باستخدام sqlcmd
  Users.SQLite.sql            ← تعريف SQLite، لا تنفّذه على SQL Server
  StudyQueries.sql             ← استعلامات قراءة للمذاكرة
  LiveDemo.sql                 ← تعديل تجريبي داخل transaction تنتهي بـROLLBACK
docs/
  DATABASE_DISCUSSION_AR.md     ← أسئلة وإجابات ADO.NET وSQL والحسابات
  LIVE_DEMO_AR.md               ← خطوات تعديل عملية قدام المعيدة
  REVIEW_AR.md                 ← التغييرات، نتائج الفحص، والقيود
tests/Masareefy.Checks/         ← اختبارات تكامل حقيقية على قواعد معزولة
```

ملفات PDF والصورة الأصلية في `docs/` محفوظة كمرجع تاريخي؛ قد تصف خطة أقدم. المصادر الحالية وهذا الدليل هما المرجع للسلوك المعدّل.

## 📸 لقطات من النسخة المعدّلة

لقطات فعلية من نافذة صغيرة، ببيانات مثال واسم عرض وهمي:

![لوحة التحكم بالعربية](docs/screenshots/dashboard-ar-small.jpg)

![المصاريف بالعربية](docs/screenshots/expenses-ar-small.jpg)

![لوحة التحكم بالإنجليزية](docs/screenshots/dashboard-en-small.jpg)

## 🧠 الرحلة جوه الكود

```mermaid
flowchart TD
    Start[Program.Main] --> Init[DatabaseService.Initialize]
    Init --> Login[LoginForm + language picker]
    Login --> Accounts[UserAccountStore / SQLite]
    Accounts --> Session[Session]
    Session --> Main[MainForm.Navigate]
    Main --> Views[Views and dialogs]
    Views --> SQL[DatabaseService / SqlClient]
    SQL --> DB[(SQL Server LocalDB)]
    Main --> Logout[Logout / clear session]
    Logout --> Login
```

مثال الإضافة: `ExpensesView.AddExpense` يفتح `ExpenseDialog`؛ النافذة تتحقق من البيانات وترجع `Expense` في `Result`. الصفحة تستدعي `DatabaseService.AddExpense`، ثم تعيد قراءة الجدول. الواجهة لا تنفّذ SQL بنفسها.

## 🗄️ خريطة الداتابيز

### SQL Server: دفتر المصاريف

الاتصال الافتراضي:

```text
Server=(localdb)\MSSQLLocalDB;Database=MasareefyDb;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3;
```

`Integrated Security` يستخدم هوية Windows الحالية. `TrustServerCertificate` مناسب هنا لبيئة LocalDB التعليمية؛ إعدادات النشر الفعلية تحتاج مراجعة مستقلة.

```mermaid
erDiagram
    Categories ||--o{ Expenses : contains
    Categories {
        int Id PK
        nvarchar Name UK
        decimal MonthlyBudget
        int ColorArgb
    }
    Expenses {
        int Id PK
        date ExpenseDate
        nvarchar Description
        int CategoryId FK
        decimal Amount
        nvarchar Notes
    }
    MonthlySummaries {
        int SummaryYear PK
        int SummaryMonth PK
        decimal TotalAmount
    }
```

| الجدول | المعنى | أهم القيود |
|---|---|---|
| `Categories` | تصنيف مثل الطعام، ميزانية شهرية، ولون | PK تلقائي، اسم UNIQUE، ميزانية ≥ 0 |
| `Expenses` | عملية صرف بتاريخ ووصف وقيمة وتصنيف | PK تلقائي، FK للتصنيف، قيمة > 0 |
| `MonthlySummaries` | إجمالي مشتق لكل شهر وسنة | PK مركب من السنة والشهر |

لا يوجد FK من الملخص للمصاريف؛ الملخص ناتج `GROUP BY`. البيانات الأصلية في `Expenses`، والتقارير تحسب منها مباشرة. `MonthlySummaries` مثال تعليمي على تحديث أكثر من جدول داخل transaction.

**ليه `DECIMAL(18,2)`؟** لحفظ قيم مالية بمنزلتين عشريتين بدل أخطاء تقريب `float`. الباراميترات المالية تحدد `Precision=18` و`Scale=2` صراحةً.

**ليه `NVARCHAR` و`N'الطعام'`؟** لدعم Unicode والعربية.

**ليه مفيش cascade delete؟** عشان حذف تصنيف عليه مصاريف ما يمسحش تاريخ الصرف بالخطأ. غيّر تصنيف المصاريف أو احذفها أولًا.

### SQLite: الحسابات

المسار الافتراضي:

```text
%LOCALAPPDATA%\Masareefy\users.db
```

| العمود | وظيفته |
|---|---|
| `UserName` | مفتاح أساسي، `COLLATE NOCASE` للمقارنة دون حساسية حالة أحرف ASCII |
| `PasswordSalt` / `PasswordHash` | ملح وهاش كلمة المرور |
| `RecoverySalt` / `RecoveryHash` | ملح وهاش التحقق من كود الاستعادة |
| `RecoveryProtected` | نسخة مشفّرة للكود باستخدام Windows DPAPI، أو NULL للحساب القديم |

كلمة المرور **لا تُخزّن كنص ولا كتشفير قابل للفك**؛ تُشتق بـPBKDF2-SHA256، عدد تكرارات 600,000 وsalt عشوائي 16 بايت وhash بطول 32 بايت. المقارنة بـ`FixedTimeEquals`.

كود الاستعادة عشوائي 16 بايت يُعرض كـ32 حرف hexadecimal. هاشه للتحقق، ونسخته المشفّرة للعرض بعد الدخول، مرتبطة بمستخدم Windows الحالي. نقل `users.db` لمستخدم Windows آخر قد يمنع فك عرض الكود؛ يمكن توليد بديل بعد الدخول. الحساب القديم بدون النسخة المشفّرة يحتفظ بهاشه، لكن لا يمكن استخراج الكود الأصلي منه.

اختيار اللغة في `%LOCALAPPDATA%\Masareefy\language.txt`، وهو ملف إعدادات منفصل عن الحسابات.

## 🔌 ADO.NET جوه المشروع

| الأداة | موجودة فين؟ | ليه؟ |
|---|---|---|
| `SqlConnection` | `DatabaseService.OpenConnection` | فتح اتصال SQL Server |
| `SqlCommand` | CRUD والتقارير | تنفيذ نص SQL ومعاملاته |
| `ExecuteNonQuery` | INSERT / UPDATE / DELETE / CREATE | عدد الصفوف المتأثرة، بدون result set |
| `ExecuteScalar` | مجموع المصاريف / Id التصنيف | أول عمود من أول صف |
| `SqlDataReader` | التصنيفات والإحصائيات | قراءة متتابعة أثناء فتح الاتصال |
| `SqlDataAdapter.Fill` | `GetExpenses` | ملء `DataTable` ثم تحويل الصفوف إلى Models |
| `SqlTransaction` | إضافة/تعديل/حذف المصروف | المصروف وملخصاته ينجحوا أو يتراجعوا معًا |
| `SqliteConnection` و`SqliteCommand` | `UserAccountStore` | ADO.NET provider مختلف لقاعدة الحسابات |
| `using` | جميع عمليات الداتا | التخلص من connection/command/reader حتى عند الخطأ |

### مثال parameters من نفس التصميم

```csharp
using (var connection = DatabaseService.OpenConnection())
using (var command = new SqlCommand(
    "SELECT ISNULL(SUM(Amount), 0) FROM Expenses WHERE ExpenseDate BETWEEN @from AND @to", connection))
{
    command.Parameters.Add("@from", SqlDbType.Date).Value = from.Date;
    command.Parameters.Add("@to", SqlDbType.Date).Value = to.Date;
    decimal total = Convert.ToDecimal(command.ExecuteScalar());
}
```

لا تركّب SQL من نص يكتبه المستخدم. النص `' ; DROP TABLE...` يظل **قيمة** عند استخدام parameter، وده متغطّي باختبار فعلي.

### transaction الإضافة

1. فتح اتصال ثم `BeginTransaction`.
2. قراءة Id التصنيف بـ`ExecuteScalar`.
3. INSERT للمصروف.
4. `MERGE` لتحديث أو إنشاء إجمالي الشهر.
5. `Commit` عند نجاح الخطوات، و`Rollback` عند فشلها.

التعديل والحذف يعيدان بناء الملخصات من المصاريف داخل نفس transaction. ده تصميم واضح لمشروع صغير؛ إعادة التجميع لكل البيانات ليست أفضل اختيار لأحجام ضخمة أو كتابة متزامنة كثيفة.

## 🧱 OOP من غير تعقيد زيادة

| المبدأ | المثال الحقيقي |
|---|---|
| Encapsulation | `ExpenseDialog.Result` له `private set`؛ الصفحة تستقبل نتيجة سليمة بدل الوصول للحقول |
| Inheritance | كل صفحة ترث `BaseView` لتشارك الخلفية والتخلص من bitmap |
| Polymorphism | Controls ترسم نفسها بـoverride `OnPaint`، وForm/UserControl يخصص `Dispose` |
| Composition | `MainForm` يجمع الصفحات و`FinanceChartGrid` يجمع كروت الرسوم |
| فصل المسؤوليات | Forms للإدخال، Models للبيانات، DatabaseService للـSQL، UiText للغة |

ده مش Clean Architecture كاملة: الخدمات static والواجهة تعتمد عليها مباشرة، ومفيش dependency injection أو repository interfaces. الفصل الحالي مقصود يناسب حجم المشروع ويسهّل الشرح.

## 🌐 الترجمة وRTL

- اللغة تُختار من Sign in وتطبّق فورًا على نصوصه، ثم كل الشاشات والحوارات اللاحقة.
- في العربي القائمة الجانبية يمين، اتجاه الجداول RTL، والفلاتر من اليمين؛ في English الاتجاه LTR والقائمة شمال.
- أسماء التصنيفات ووصف المصروف والملاحظات **بيانات المستخدم**؛ لا تُترجم أو تتغيّر في قاعدة البيانات.
- كود الاستعادة والحقول الرقمية المناسبة تظل مقروءة من الشمال لليمين.
- النوافذ الرئيسية تتمدد؛ فلاتر CRUD تلف على سطر إضافي، والكروت والرسوم تعيد الترتيب عند المساحات الضيقة. حوارات الإدخال لها مقاسات ثابتة.
- لإضافة عبارة: أضف الزوج عربي/English في `UiText.cs` واستخدم `UiText.T("النص العربي")`. لا تغيّر اسم جدول أو محتوى SQL أثناء الترجمة.

## 🧪 الفحص وإعادة التجربة

الاختبارات تقبل فقط قاعدة SQL اسمها يبدأ بـ`MasareefyCheck`، وتطلب مسار SQLite منفصلًا. لا تختبر على بياناتك الأصلية.

```powershell
$env:MASAREEFY_DATABASE = 'MasareefyCheckStudy'
$env:MASAREEFY_USERS_PATH = Join-Path $PWD 'work/check-users.db'
dotnet run --project tests/Masareefy.Checks -c Release
Remove-Item Env:MASAREEFY_DATABASE
Remove-Item Env:MASAREEFY_USERS_PATH
```

الفحص يغطي الحسابات، الهاش، DPAPI، تدوير كود الاستعادة، CRUD، الفلاتر وparameters، FK، rollback، تحديث الملخص عند نقل مصروف لشهر آخر، وفتح الشاشات باللغتين. تظهر نوافذ قصيرة أثناء فحص الواجهات. الاختبار يترك قواعده المنفصلة لمراجعتها، ويستخدم اسم حساب جديدًا لكل تشغيل.

النسخة المعدّلة اجتازت **33 اختبارًا**. نتائج النسخة دي وتفاصيل حدود الفحص موجودة في [سجل المراجعة](docs/REVIEW_AR.md).

### تشغيل SQL يدويًا

```powershell
# من جذر الريبو، عشان sqlcmd يلاقي Schema.sql
Push-Location database
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -i MasareefyDb.sql
Pop-Location

sqlcmd -S '(localdb)\MSSQLLocalDB' -E -d MasareefyDb -b -i database/StudyQueries.sql
```

في SSMS، فعّل SQLCMD Mode عند تشغيل `MasareefyDb.sql` لأنه يستخدم `:r` لاستدعاء Schema.sql. أما Schema.sql وStudyQueries.sql وLiveDemo.sql فهي T-SQL عادي.

تعديل `Schema.sql` لا يغيّر جدولًا موجودًا تلقائيًا: `CREATE TABLE` محمي بـ`IF OBJECT_ID...`. لتعديل جدول قديم استخدم `ALTER TABLE` واختبر على نسخة من قاعدة البيانات. التطبيق يضمّن السكربت وقت البناء، فلازم تعيد build بعد تغييره.

## 🛠️ لما حاجة ما تشتغلش

| العرض | افحص إيه؟ |
|---|---|
| رسالة فشل تجهيز SQL قبل الدخول | `sqllocaldb info` ثم `sqllocaldb start MSSQLLocalDB`، وتأكد من التثبيت |
| Build نجح لكن مفيش exe | تأكد إن الحل يحتوي المشروع؛ اتصلحت المشكلة في النسخة المعدّلة |
| المصاريف صفر في الهوم | الهوم للشهر الحالي؛ الداتا التجريبية أكتوبر 2026 |
| كود الاستعادة القديم مش ظاهر | هاشه غير قابل للفك؛ استخدم توليد كود جديد من شريط الحالة بعد الدخول |
| خطأ حذف تصنيف | غالبًا له مصاريف؛ علاقة FK تحميها |
| نسيت أين الحسابات | `users.db` في LocalAppData، وليس داخل SQL Server |
| لون تصنيف جديد غير ظاهر | الألوان تقرأ من Categories، لا توجد قائمة ألوان ديمو ثابتة الآن |
| زر CSV أو Server لا يعمل كميزة مكتملة | الجزئان متروكان عمدًا، وليسا تنفيذًا للتصدير أو الشبكة |

## 🎓 خطة مذاكرة قبل المناقشة

1. اقرأ خريطة الداتابيز والفرق بين القاعدتين.
2. افتح `GetExpenses`: اقرأ SQL ثم parameters ثم adapter ثم DataTable.
3. تتبّع `AddExpense` خطوة بخطوة، وافهم مكان Commit/Rollback.
4. افتح `UserAccountStore`: فرّق بين hashing كلمة المرور وتشفير الكود للعرض.
5. حل أسئلة [المناقشة](docs/DATABASE_DISCUSSION_AR.md) بصوتك، من غير حفظ أعمى.
6. جرّب [عرض التعديل المباشر](docs/LIVE_DEMO_AR.md)، وابدأ بالاستعلامات قبل الـALTER.

## 📌 حدود النسخة الحالية

- لا فصل بيانات مصاريف حسب المستخدم، ولا أدوار وصلاحيات داخل التطبيق.
- العمليات المالية وPBKDF2 تعمل حاليًا على UI thread وقد تسبب انتظارًا ملحوظًا.
- لا background CSV ولا networking حقيقي، حسب نطاق المشروع المطلوب.
- لا نظام logging مركزي ولا backup/restore من الواجهة.
- النص التفصيلي لأخطاء SQL يظهر في بعض رسائل الواجهة لأغراض التشخيص.
- `MonthlySummaries` يحتاج تطويرًا إضافيًا عند دعم كتابة كثيفة ومتزامنة.
- أسلوب static services مناسب للتعليم، لكنه ليس نهاية التصميم عند توسع المشروع.

## 🤝 العمل على Git

التعديلات تُراجع على فرع feature ثم تُدمج في main عبر Pull Request. راجع `git diff` قبل كل commit جديد. الريبو المستنسخ وقت المراجعة كان فيه `main` فقط؛ أنشئ `develop` باتفاق الفريق إن كنتم محتاجينه، ولا تفترض إنه موجود.

```powershell
git status
git diff --stat
# بعد المراجعة اختر الملفات ثم commit وpush بالطريقة المتفق عليها مع الفريق
```

**الهدف من الدليل:** تقدر تفتح أي جزء، تشرح سبب وجوده، تغيّره بأمان على قاعدة تجريبية، وتثبت النتيجة باستعلام أو تجربة واضحة.

</div>
