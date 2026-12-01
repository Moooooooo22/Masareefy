<div dir="rtl">

# مصاريفي | Masareefy

تطبيق مكتبي لإدارة المصروفات الشخصية والميزانيات الشهرية، طُوّر باستخدام **C# وWindows Forms و.NET 8** ضمن مشروع مقرر **Modern Programming (CS312)** بجامعة مصر للعلوم والتكنولوجيا.

يوفر التطبيق إدارة المصروفات والتصنيفات، وإعداد التقارير، والمصادقة المحلية، وواجهة باللغتين العربية والإنجليزية. يعتمد الوصول إلى البيانات على **ADO.NET** باستخدام SQL Server LocalDB للبيانات المالية وSQLite لحسابات المستخدمين.

## الوظائف

| المكوّن | الوظيفة |
|---|---|
| المصادقة | إنشاء الحسابات، وتسجيل الدخول، واستعادة كلمة المرور |
| لوحة المعلومات | إجمالي مصروفات الشهر الحالي، واستخدام الميزانية، والتوزيع حسب التصنيف |
| المصروفات | الإضافة والتعديل والحذف، والبحث، والتصفية حسب التاريخ والتصنيف |
| التصنيفات | إدارة الأسماء والألوان والميزانيات الشهرية |
| التقارير | عرض الرسوم البيانية وفق الشهر والسنة المحددين |
| الواجهة | دعم العربية والإنجليزية واتجاهي RTL وLTR |
| شريط الحالة | حالة اتصال قاعدة البيانات، والمستخدم، والجهاز، وإدارة رمز الاستعادة والخروج |

صفحة الخادم نموذج واجهة توضيحي ولا تنفذ اتصالًا شبكيًا فعليًا. يتوفر موضع مخصص لتصدير CSV، ولم تُنفذ المعالجة الخلفية الخاصة به في الإصدار الحالي.

## متطلبات التشغيل

- نظام Windows.
- Visual Studio مع حزمة **.NET desktop development**، أو .NET SDK يدعم استهداف `net8.0-windows`.
- .NET 8 Windows Desktop Runtime لتشغيل النسخة المعتمدة على بيئة التنفيذ.
- SQL Server Express LocalDB بالمثيل `MSSQLLocalDB`.
- اتصال بالإنترنت لاستعادة حزم NuGet عند البناء للمرة الأولى.

## التثبيت والتشغيل

```powershell
git clone https://github.com/Moooooooo22/Masareefy.git
cd Masareefy
sqllocaldb start MSSQLLocalDB
dotnet restore Masareefy.sln
dotnet build Masareefy.sln -c Release
dotnet run --project src/Masareefy -c Release
```

يمكن فتح `Masareefy.sln` في Visual Studio وتشغيل مشروع `Masareefy` مباشرة. عند بدء التطبيق تُنشأ قاعدة البيانات والجداول المفقودة تلقائيًا. تُضاف البيانات النموذجية عند إنشاء جدول المصروفات للمرة الأولى.

بعد التشغيل، اختر لغة الواجهة وأنشئ حسابًا. يجب أن يتراوح اسم المستخدم بين 3 و32 حرفًا، وكلمة المرور بين 8 و128 حرفًا. احتفظ برمز الاستعادة لاستعماله عند إعادة تعيين كلمة المرور.

البيانات النموذجية مؤرخة في **أكتوبر 2026**، بينما تعرض لوحة المعلومات الشهر الحالي. لعرض البيانات النموذجية، اختر أكتوبر 2026 في التقارير أو النطاق المناسب في صفحة المصروفات.

## بنية المشروع

```text
Masareefy.sln
src/Masareefy/
  Program.cs             نقطة بدء التطبيق وإدارة دورة الدخول والخروج
  Forms/                 النوافذ وحوارات إدخال البيانات
  Views/                 صفحات الواجهة الرئيسية
  Controls/              عناصر الواجهة والرسوم المخصصة
  Models/                نماذج المصروف والتصنيف وشرائح الرسوم
  Helpers/               خدمات البيانات والحسابات واللغة والتنسيق
database/
  Schema.sql             تعريف جداول SQL Server والبيانات النموذجية
  MasareefyDb.sql         إعداد قاعدة SQL Server باستخدام sqlcmd
  Users.SQLite.sql       تعريف جدول حسابات SQLite
  StudyQueries.sql        استعلامات الاستعراض والتحقق من الاتساق
  LiveDemo.sql            مثال تعديل ضمن معاملة تنتهي بالتراجع
docs/
  DATABASE.md            توثيق التخزين والوصول إلى البيانات
  VALIDATION.md          نطاق الاختبارات ونتائجها
  screenshots/           صور الواجهة
tests/Masareefy.Checks/   اختبارات التكامل والواجهات
```

يرد تفصيل توزيع المسؤوليات في [توثيق المعمارية](ARCH_EXPLAIN.md)، وتفصيل الجداول والمعاملات في [توثيق قاعدة البيانات](docs/DATABASE.md).

## المعمارية

```mermaid
flowchart TD
    Entry[Program] --> Auth[LoginForm]
    Auth --> Accounts[UserAccountStore]
    Accounts --> Users[(SQLite: Users)]
    Auth --> Session[Session]
    Session --> Main[MainForm]
    Main --> Views[Views and Dialogs]
    Views --> Service[DatabaseService]
    Service --> Finance[(SQL Server LocalDB)]
```

تفصل البنية بين إدخال البيانات، وعرضها، ونماذجها، وخدمات الوصول إليها. ترث صفحات العرض من `BaseView`، وتخصص عناصر الواجهة الرسم من خلال `OnPaint`. تعتمد الواجهات مباشرة على خدمات ثابتة؛ لا يتضمن التصميم الحالي حاوية لحقن الاعتماديات أو طبقة مستودعات مستقلة.

## قاعدة البيانات

### SQL Server LocalDB

يستخدم التطبيق قاعدة `MasareefyDb` عبر الاتصال التالي:

```text
Server=(localdb)\MSSQLLocalDB;Database=MasareefyDb;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3;
```

| الجدول | البيانات | القيود الأساسية |
|---|---|---|
| `Categories` | الاسم والميزانية الشهرية واللون | مفتاح أساسي تلقائي، واسم فريد، وميزانية غير سالبة |
| `Expenses` | التاريخ والوصف والتصنيف والقيمة والملاحظات | مفتاح أساسي، ومفتاح أجنبي للتصنيف، وقيمة موجبة |
| `MonthlySummaries` | إجمالي المصروفات لكل شهر | مفتاح مركب من السنة والشهر |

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

جدول `Expenses` هو المصدر الأصلي للبيانات المالية. تُحدّث الملخصات الشهرية ضمن المعاملات المرتبطة بعمليات المصروفات، وتُحسب التقارير من البيانات الأصلية. تُخزّن القيم المالية بالنوع `DECIMAL(18,2)`، وتُحدد دقة معاملات الأوامر صراحةً.

### SQLite

تُخزّن حسابات المستخدمين في:

```text
%LOCALAPPDATA%\Masareefy\users.db
```

تُشتق قيم التحقق من كلمات المرور باستخدام `PBKDF2-SHA256` مع أملاح عشوائية و600,000 تكرار. لا تُخزّن كلمات المرور بصورتها الأصلية. يُحفظ رمز الاستعادة كقيمة تحقق مشتقة، وتُحفظ نسخة منه مشفرة باستخدام Windows DPAPI لإتاحته بعد تسجيل الدخول. يرتبط فك التشفير بحساب Windows الحالي.

تُحفظ لغة الواجهة في `%LOCALAPPDATA%\Masareefy\language.txt`.

## الوصول إلى البيانات باستخدام ADO.NET

| الواجهة البرمجية | الاستخدام |
|---|---|
| `SqlConnection` و`SqlCommand` | الاتصال بـSQL Server وتنفيذ الأوامر |
| `ExecuteNonQuery` | إنشاء الجداول والإضافة والتعديل والحذف |
| `ExecuteScalar` | استرجاع إجمالي أو قيمة مفردة |
| `SqlDataReader` | قراءة التصنيفات والبيانات الإحصائية |
| `SqlDataAdapter` و`DataTable` | تحميل قائمة المصروفات إلى الذاكرة |
| `SqlTransaction` | ضمان اتساق المصروفات والملخصات الشهرية |
| `SqliteConnection` و`SqliteCommand` | إدارة بيانات الحسابات المحلية |

تستخدم الأوامر معاملات ذات أنواع محددة لتمرير القيم. تُدار الاتصالات والأوامر والقارئات باستخدام `using` لضمان تحرير الموارد.

## إعداد قاعدة البيانات يدويًا

لا يلزم تنفيذ السكربت يدويًا للتشغيل المعتاد. عند الحاجة، نفّذ الأوامر التالية من جذر المستودع:

```powershell
Push-Location database
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -i MasareefyDb.sql
Pop-Location
```

يستخدم `MasareefyDb.sql` الأمر `:r` لاستدعاء `Schema.sql`؛ لذلك يتطلب `sqlcmd` أو تفعيل **SQLCMD Mode** في SQL Server Management Studio. ملف `Schema.sql` مضمّن في التطبيق عند البناء ولا يحتوي على فواصل `GO`، لأن `GO` توجيه لأدوات التنفيذ وليس أمر SQL يقبله `SqlCommand`.

لا يؤدي تعديل تعريف `CREATE TABLE` إلى ترقية جدول موجود. تتطلب تغييرات البنية الحالية أوامر `ALTER TABLE` مناسبة وإعادة بناء التطبيق إذا تغير السكربت المضمّن.

## الاختبارات

أُجريت **33 حالة تحقق** على قواعد SQL Server وSQLite معزولة، تشمل الحسابات وعمليات CRUD والقيود والمعاملات والتبديل بين اللغتين والخروج. نجح بناء Release ونشر التطبيق دون تحذيرات أو أخطاء. يوضح [توثيق التحقق](docs/VALIDATION.md) نطاق الاختبارات وحدودها.

```powershell
$env:MASAREEFY_DATABASE = 'MasareefyCheckValidation'
$env:MASAREEFY_USERS_PATH = Join-Path $PWD 'work/check-users.db'
dotnet run --project tests/Masareefy.Checks -c Release
Remove-Item Env:MASAREEFY_DATABASE
Remove-Item Env:MASAREEFY_USERS_PATH
```

تقبل الاختبارات اسم قاعدة يبدأ بـ`MasareefyCheck` فقط، وتتطلب مسارًا مستقلًا لقاعدة الحسابات. تظهر بعض النوافذ أثناء التحقق من الواجهات، وتبقى قواعد الاختبار متاحة للفحص بعد الانتهاء.

## الواجهة

![لوحة المعلومات باللغة العربية](docs/screenshots/dashboard-ar-small.jpg)

![إدارة المصروفات](docs/screenshots/expenses-ar-small.jpg)

![لوحة المعلومات باللغة الإنجليزية](docs/screenshots/dashboard-en-small.jpg)

## النشر

```powershell
dotnet publish src/Masareefy -c Release -o publish
```

لإنشاء نسخة تتضمن بيئة تنفيذ .NET على Windows x64:

```powershell
dotnet publish src/Masareefy -c Release -r win-x64 --self-contained true -o publish-win-x64
```

يلزم تثبيت SQL Server LocalDB في الحالتين. يجب الاحتفاظ بجميع ملفات مجلد النشر معًا.

## حدود الإصدار الحالي

- دفتر المصروفات مشترك بين الحسابات؛ لا يتضمن المخطط الحالي ربط المصروفات بمعرّف مستخدم أو أدوارًا للصلاحيات.
- تُنفذ عمليات قاعدة البيانات واشتقاق كلمات المرور تزامنيًا على مسار الواجهة.
- تصدير CSV في الخلفية والاتصال الشبكي للخادم غير منفذين.
- لا تتوفر واجهة للنسخ الاحتياطي والاستعادة أو منظومة تسجيل أخطاء مركزية.
- إعادة بناء الملخصات مناسبة لحجم التطبيق الحالي؛ تتطلب الأحجام الكبيرة والكتابة المتزامنة تقييمًا إضافيًا.

</div>
