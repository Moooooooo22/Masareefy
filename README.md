<div dir="rtl">

# مصاريفي | Masareefy

**نظام مكتبي متكامل لإدارة المصروفات الشخصية والميزانيات الشهرية**

مشروع مقرر **Modern Development Tools — CS312** بجامعة مصر للعلوم والتكنولوجيا، مطوّر باستخدام **C# وWindows Forms و.NET 8**.

**حالة المشروع: الإصدار النهائي المتكامل ضمن نطاق المشروع الأكاديمي.** يجمع التطبيق إدارة البيانات باستخدام ADO.NET، وعزل الحسابات، والتقارير والرسوم باستخدام GDI+، وتصدير CSV في الخلفية، والاتصال الفعلي بين خادم TCP وعملاء متعددين في تطبيق واحد.

[الوظائف](#features) · [التشغيل](#getting-started) · [المعمارية](#architecture) · [قاعدة البيانات](#database) · [التزامن والشبكة](#concurrency-networking) · [الاختبارات](#verification) · [التوثيق](#documentation)

![لوحة المعلومات باللغة العربية](docs/screenshots/dashboard-ar-small.jpg)

<a id="features"></a>

## الوظائف المنفذة

| المجال | الوظائف |
|---|---|
| الحسابات | إنشاء حساب، وتسجيل الدخول والخروج، وإعادة تعيين كلمة المرور باستخدام رمز الاستعادة |
| عزل البيانات | دفتر مستقل لكل حساب يشمل المصروفات والتصنيفات والميزانيات والتقارير |
| المصروفات | إضافة وقراءة وتعديل وحذف، مع التحقق من القيم والتصنيف والوصف |
| البحث والتصفية | البحث بالكلمات، والتصفية حسب التاريخ والتصنيف، وعرض عدد النتائج وإجمالي قيمتها |
| التصنيفات والميزانيات | إدارة الأسماء والألوان والميزانيات الشهرية، ومؤشرات التحذير والتجاوز |
| لوحة المعلومات | إجمالي الشهر الحالي، وأكبر تصنيف، واستخدام الميزانية، والملخصات والرسوم |
| التقارير وGDI+ | عرض بيانات الفترات المحددة في رسوم حلقية وأعمدة وعناصر رسم مخصصة |
| تصدير CSV | تصدير النتائج المصفاة في الخلفية مع شريط تقدم وإلغاء، ودعم العربية والاقتباس الصحيح |
| TCP Server وClients | اتصالات فعلية مستمرة، وعملاء متعددون، وتبادل الرسائل والبث، والفصل وإعادة الاتصال |
| إشعارات المصروفات | إرسال إشعار عام بعد نجاح إضافة مصروف عند اتصال التطبيق بالخادم |
| اللغات والواجهة | العربية والإنجليزية، واتجاها RTL وLTR، وعناصر تتمدد أو تلتف بحسب المساحة |
| الحالة والتشخيص | حالة اتصال قاعدة البيانات، واسم المستخدم والجهاز، وإدارة رمز الاستعادة، وسجل أخطاء محلي |
| البيانات القديمة | ترحيل البنية مع نسخ احتياطية، والحفاظ على السجلات والعلاقات، ومعالجة الملكية الملتبسة |

## التقنيات المستخدمة

| المكوّن | التقنية |
|---|---|
| التطبيق | C#، .NET 8، Windows Forms |
| البيانات المالية | SQL Server Express LocalDB و`Microsoft.Data.SqlClient` |
| حسابات المستخدمين | SQLite و`Microsoft.Data.Sqlite` |
| الوصول إلى البيانات | ADO.NET، وأوامر بمعاملات، ومعاملات SQL صريحة |
| الرسوم | GDI+ عبر `System.Drawing` و`OnPaint` |
| العمل في الخلفية | `Task.Run`، و`async/await`، و`Progress<int>`، و`CancellationToken` |
| الشبكة | `TcpListener`، و`TcpClient`، و`NetworkStream`، ورسائل UTF-8 |
| التزامن وتحديث الواجهة | `lock`، و`SemaphoreSlim`، و`InvokeRequired`، و`BeginInvoke` |
| حماية بيانات المصادقة | PBKDF2-SHA256، وأملاح عشوائية، وWindows DPAPI لنسخة رمز الاستعادة المعروضة |

<a id="getting-started"></a>

## متطلبات التشغيل

- نظام Windows 10 أو Windows 11.
- **للبناء:** .NET 8 SDK، أو Visual Studio مع حزمة **.NET desktop development** ودعم استهداف `net8.0-windows`.
- **لتشغيل نسخة تعتمد على بيئة التنفيذ:** .NET 8 Windows Desktop Runtime.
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

في Visual Studio، افتح `Masareefy.sln`، وحدد مشروع **Masareefy** كمشروع بدء التشغيل عند الحاجة، ثم اضغط **F5**. تُنشأ قاعدة البيانات والجداول المفقودة تلقائيًا، ولا يلزم تنفيذ سكربتات SQL يدويًا للتشغيل المعتاد.

عند أول استخدام:

1. اختر لغة الواجهة من شاشة تسجيل الدخول.
2. أنشئ حسابًا باسم يتراوح بين 3 و32 حرفًا، وكلمة مرور بين 8 و128 حرفًا، واحتفظ برمز الاستعادة.
3. أضف تصنيفًا وحدد لونه وميزانيته، ثم أضف مصروفًا.
4. راجع النتائج في لوحة المعلومات والتقارير، واستخدم الفلاتر أو التصدير حسب الحاجة.

تبدأ الحسابات الجديدة دون بيانات مشتركة. تعرض لوحة المعلومات الشهر الحالي، بينما تتيح التقارير اختيار فترة مختلفة. تبقى أسماء التصنيفات والأوصاف والملاحظات كما أدخلها المستخدم عند تغيير لغة الواجهة.

<a id="architecture"></a>

## المعمارية وتنظيم الملفات

```mermaid
flowchart TD
    Entry[Program] --> Login[LoginForm]
    Login --> Accounts[UserAccountStore]
    Accounts --> SQLite[(SQLite: Users)]
    Login --> Session[Session: UserId]
    Session --> Main[MainForm]
    Main --> Views[Views and Dialogs]
    Views --> Data[DatabaseService]
    Data --> SQL[(SQL Server LocalDB)]
    Views --> CSV[CsvExportService]
    CSV --> File[CSV File]
    Views --> Network[AppNetwork and TCP Services]
    Network <--> Clients[TCP Clients]
    Views --> Graphics[GDI+ Controls]
```

تُفصل مسؤوليات إدخال البيانات وعرضها عن نماذجها وخدمات الوصول إليها وخدمات التصدير والشبكة. ترث الصفحات من `BaseView`، وتخصص عناصر الرسم `OnPaint`، وتُحرر الموارد عند الإغلاق. تعتمد الواجهات مباشرة على خدمات ثابتة، بما يتناسب مع حجم التطبيق.

```text
Masareefy.sln
src/Masareefy/
  Program.cs           Application startup and authentication lifecycle
  Forms/               Authentication, main window and data-entry dialogs
  Views/               Dashboard, Expenses, Categories, Reports and Server
  Models/              Expense, Category and chart data
  Helpers/             Database, accounts, session, localization and logging
  Controls/            Custom Windows Forms controls and GDI+ graphics
  Multithreading/      Background CSV export and safe UI dispatch
  Networking/          TCP framing, server, clients and notifications
database/              Schema, migrations, setup and inspection queries
docs/                  Architecture references, validation and screenshots
tests/
  Masareefy.Checks/       Account isolation, migration, CRUD and UI checks
  Masareefy.Phase3Checks/ CSV, networking and responsive GUI checks
```

تظهر مجموعات **Database** و**Multithreading** و**Networking** في Solution Explorer لتسهيل الوصول إلى الملفات المرتبطة بكل مجال. تشير المجموعات إلى الملفات الأصلية، وتبقى أحداث الصفحات في مجلد `Views`.

يرد تفصيل تدفق التنفيذ ومبادئ التغليف والوراثة وتعدد الأشكال والتركيب في [توثيق المعمارية](ARCH_EXPLAIN.md).

<a id="database"></a>

## قاعدة البيانات وعزل الحسابات

تُخزّن البيانات المالية في قاعدة **MasareefyDb** على SQL Server LocalDB، وتُخزّن بيانات الحسابات في ملف SQLite مستقل. يربط معرّف GUID ثابت هوية الحساب في المخزنين.

```text
Server=(localdb)\MSSQLLocalDB;Database=MasareefyDb;Integrated Security=True;TrustServerCertificate=True;Connect Timeout=3;
```

| الجدول | الغرض والقيود الأساسية |
|---|---|
| `FinancialUsers` | معرّف الحساب واسمه داخل SQL Server، دون كلمات المرور |
| `Categories` | المالك والاسم واللون والميزانية؛ اسم فريد داخل الحساب وميزانية غير سالبة |
| `Expenses` | المالك والتاريخ والوصف والتصنيف والقيمة والملاحظات؛ قيمة موجبة وعلاقة مقيدة بالمالك |
| `MonthlySummaries` | إجمالي كل شهر لكل حساب؛ مفتاح مركب من الحساب والسنة والشهر |
| `Users` في SQLite | هوية الحساب وبيانات التحقق من كلمة المرور والاستعادة |

```mermaid
erDiagram
    FinancialUsers ||--o{ Categories : owns
    FinancialUsers ||--o{ Expenses : owns
    FinancialUsers ||--o{ MonthlySummaries : owns
    Categories ||--o{ Expenses : contains
```

تستمد خدمة البيانات الملكية من `Session.UserId`. تجمع أوامر التعديل والحذف بين معرّف السجل ومالكه، ويمنع المفتاح الأجنبي المركب `(CategoryId, UserId)` إسناد مصروف إلى تصنيف حساب آخر. يسمح القيد `(UserId, Name)` بتكرار اسم التصنيف بين الحسابات فقط.

المصروفات هي المصدر الأصلي للبيانات المالية، وتُحدّث ملخصات الحساب داخل معاملة عمليات المصروفات نفسها. تُخزّن القيم المالية بالنوع `DECIMAL(18,2)`، مع تحديد دقة معاملات الأوامر صراحةً.

### ADO.NET وعمليات CRUD

| الواجهة البرمجية | الاستخدام الفعلي |
|---|---|
| `SqlConnection` و`SqlCommand` | فتح اتصال SQL Server وإعداد الأوامر |
| `ExecuteNonQuery` | إنشاء البنية والإضافة والتعديل والحذف |
| `ExecuteScalar` | استرجاع إجمالي أو قيمة مفردة |
| `SqlDataReader` | قراءة التصنيفات والبيانات الإحصائية |
| `SqlDataAdapter` و`DataTable` | تحميل قائمة المصروفات إلى الذاكرة |
| `SqlTransaction` | الحفاظ على اتساق المصروفات والملخصات |
| `SqliteConnection` و`SqliteCommand` | قراءة بيانات الحسابات وتحديثها |

تُمرر القيم باستخدام معاملات محددة النوع، وتُدار الاتصالات والأوامر والقارئات باستخدام `using`. تُنفذ عمليات CRUD المالية في `Helpers/DatabaseService.cs`، وتُدار المصادقة في `Helpers/UserAccountStore.cs`.

### ملفات SQL والترحيل

| الملف داخل `database/` | المسؤولية |
|---|---|
| `Schema.sql` | تعريف الجداول الحالية للتثبيت الجديد |
| `AccountIsolation.sql` | ترقية البنية القديمة وإضافة قيود ملكية الحسابات |
| `AssignLegacyOwner.sql` | تعيين مالك موثق للسجلات القديمة غير المسندة |
| `MasareefyDb.sql` | إعداد يدوي باستخدام SQLCMD |
| `Users.SQLite.sql` | تعريف بنية حسابات SQLite |
| `StudyQueries.sql` | استعلامات القراءة والتحقق من الاتساق |
| `LiveDemo.sql` | مثال تعديل في قاعدة اختبار داخل معاملة تنتهي بـ`ROLLBACK` |

قبل ترحيل البيانات القديمة، ينشئ التطبيق نسخًا احتياطية من SQL Server وSQLite. تُحفظ المعرفات والقيم والتواريخ والعلاقات، وتبقى نسخة الملخصات السابقة في `LegacyMonthlySummaries`. إذا كانت الملكية القديمة ملتبسة، تُحفظ السجلات دون إظهارها لحساب جديد حتى تعيين المالك بعد التحقق منه.

للإعداد اليدوي الاختياري، نفّذ من جذر المستودع:

```powershell
Push-Location database
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -i MasareefyDb.sql
Pop-Location
```

يتطلب السكربت `sqlcmd` أو SQLCMD Mode لاستدعاء الملفات باستخدام `:r`. ملفا `Schema.sql` و`AccountIsolation.sql` مضمّنان في التطبيق دون فواصل `GO`. تعديل `CREATE TABLE` وحده لا يرقّي جدولًا موجودًا؛ تفاصيل الإعداد والترحيل متاحة في [توثيق قاعدة البيانات](docs/DATABASE.md).

<a id="concurrency-networking"></a>

## العمل في الخلفية والاتصال الشبكي

### تصدير CSV

تنسخ صفحة المصروفات النتائج المصفاة على مسار الواجهة، ثم تستدعي `CsvExportService.ExportAsync`. يستخدم العامل `Task.Run` للكتابة و`Progress<int>` للإبلاغ عن التقدم و`CancellationToken` للإلغاء، دون الوصول المباشر إلى عناصر الواجهة أو مشاركة اتصال SQL.

يُكتب الملف بترميز UTF-8 مع BOM، مع اقتباس صحيح للفواصل والأسطر وعلامات الاقتباس، وتنسيق ثابت للأرقام، وتحييد بدايات صيغ الجداول في النصوص. تُنشر النسخة المكتملة من ملف مؤقت؛ عند الإلغاء أو الفشل يُحذف المؤقت وتبقى الوجهة السابقة محفوظة. قد تنتهي النتائج الصغيرة قبل ظهور تقدم ملحوظ.

### خادم TCP وعملاء متعددون

يقبل الخادم الاتصالات باستخدام `AcceptTcpClientAsync`، ويشغّل معالجًا مستقلًا لكل عميل. تستمر حلقات الاستقبال طوال الاتصال، وتُرسل رسائل العميل إلى العملاء المتصلين، مع إمكانية بث رسالة مباشرة من الخادم.

- رسالة UTF-8 واحدة لكل سطر، بحد أقصى **4096 محرفًا**.
- حماية مجموعة العملاء بـ`lock`، وأخذ نسخة منها قبل عمليات الشبكة.
- تسلسل الكتابة على الاتصال الواحد باستخدام `SemaphoreSlim`.
- تحديث الواجهة بأمان عبر `UiDispatch.Post` و`BeginInvoke`.
- إلغاء العمليات وإغلاق المقابس وانتظار المهام عند الإيقاف أو الخروج.

عند اتصال التطبيق، يُرسل إشعار `EXPENSE_ADDED` بعد نجاح حفظ مصروف. يتضمن الإشعار اسم المستخدم ووصفًا عامًا للعملية، دون القيمة أو التصنيف أو معرّف السجل. تظل دفاتر الحسابات مستقلة، وفشل الإشعار لا يتراجع عن مصروف حُفظ بنجاح.

### تجربة عميلين من التطبيق

1. افتح صفحة **السيرفر** وشغّل الخادم على المنفذ `5050`.
2. اضغط **فتح نافذة عميل** مرتين، ثم اتصل من النافذتين بالعنوان `127.0.0.1` والمنفذ نفسه.
3. أرسل رسالة من كل عميل، وتحقق من سجل الخادم وسجلي العميلين.
4. جرّب **بث من السيرفر**، ثم فصل أحد العميلين مع استمرار الآخر.
5. اختر **اتصال التطبيق**، ثم أضف مصروفًا من صفحته وتحقق من وصول إشعاره.
6. أوقف الخادم وأعد تشغيله، ثم أعد اتصال العملاء.

للاتصال من جهاز آخر على شبكة خاصة موثوقة، فعّل خيار LAN قبل تشغيل الخادم، واستخدم عنوان IPv4 لجهاز الخادم بدل `127.0.0.1`. يلزم توافق إعدادات الشبكة وجدار الحماية. تبقى قواعد بيانات الأجهزة مستقلة.

تتوفر خريطة ملفات التنفيذ وتفاصيل تدفق الرسائل والتزامن في [توثيق العمل في الخلفية والشبكة](docs/PHASE3.md).

<a id="verification"></a>

## التحقق والاختبارات

| مجموعة التحقق | النتيجة المسجلة |
|---|---|
| عزل الحسابات والترحيل والتثبيت الجديد | **96 حالة ناجحة** على قواعد منفصلة عن بيانات الاستخدام |
| إعادة التحقق بعد دمج التزامن والشبكة | **69 حالة أساسية أُعيدت ونجحت** للحسابين وCRUD والترحيل والواجهات |
| CSV والشبكة والواجهة غير المتزامنة | **35 حالة ناجحة**، تشمل أزرار العملاء والخادم بالعربية والإنجليزية |
| البناء والنشر | نجاح بناء Debug وRelease والنشر، دون أخطاء أو تحذيرات في التحقق المسجل |

حالات إعادة التحقق الـ69 جزء من المجموعة السابقة، وليست عددًا إضافيًا من الاختبارات المستقلة. تتضمن اختبارات الشبكة اتصالات TCP محلية فعلية، وعميلين متزامنين، و100 رسالة بكتابات متزامنة، والبث، والانقطاع، وإعادة الاتصال، وأخطاء المنفذ والخادم. تشمل اختبارات CSV الإلغاء أثناء الكتابة وحماية الملف السابق، واستمرار أحداث نافذة Windows Forms أثناء تصدير **500000 سجل اصطناعي**.

تشغيل اختبارات التزامن والشبكة من جذر المستودع:

```powershell
dotnet run --project tests/Masareefy.Phase3Checks -c Release
```

تشغيل اختبارات الحسابات باستخدام قاعدة SQL Server ومسار SQLite جديدين لكل تنفيذ:

```powershell
$runId = Get-Date -Format 'yyyyMMddHHmmssfff'
$env:MASAREEFY_DATABASE = "MasareefyCheckValidation$runId"
$env:MASAREEFY_USERS_PATH = Join-Path $env:TEMP "Masareefy-check-users-$runId.db"
$env:MASAREEFY_BACKUP_DIR = Join-Path $env:TEMP "Masareefy-check-backups-$runId"
try {
    dotnet run --project tests/Masareefy.Checks -c Release
}
finally {
    Remove-Item Env:MASAREEFY_DATABASE
    Remove-Item Env:MASAREEFY_USERS_PATH
    Remove-Item Env:MASAREEFY_BACKUP_DIR
}
```

تقبل اختبارات البيانات اسم قاعدة يبدأ بـ`MasareefyCheck` فقط. لاختبار الحالات الأخرى، أضف `-- --ambiguous` أو `-- --no-owner` أو `-- --fresh` بعد إعداد مسارات جديدة. تظهر نوافذ أثناء فحوص الواجهة، وتبقى قواعد الاختبار متاحة للفحص.

السجلات: [التحقق من البيانات](docs/CHECK_RESULTS.txt) · [التحقق من CSV والشبكة](docs/PHASE3_CHECK_RESULTS.txt) · [النطاق والنتائج](docs/VALIDATION.md).

## التخزين المحلي وحماية الحسابات

| المسار | المحتوى |
|---|---|
| `%LOCALAPPDATA%\Masareefy\users.db` | حسابات SQLite |
| `%LOCALAPPDATA%\Masareefy\language.txt` | لغة الواجهة المختارة |
| `%LOCALAPPDATA%\Masareefy\Backups` | النسخ المحلية السابقة للترحيل |
| `%LOCALAPPDATA%\Masareefy\Logs\errors.log` | سجل أخطاء التشغيل المعالجة |

تُشتق قيم التحقق من كلمات المرور باستخدام **PBKDF2-SHA256** مع أملاح عشوائية و**600000 تكرار**. يُحفظ رمز الاستعادة كقيمة تحقق مشتقة، وتُحمى نسخته القابلة للعرض باستخدام Windows DPAPI المرتبط بحساب Windows الحالي. لا يتضمن المستودع بيانات الحسابات أو المصروفات الفعلية.

## صور الواجهة

**إدارة المصروفات**

![إدارة المصروفات باللغة العربية](docs/screenshots/expenses-ar-small.jpg)

**لوحة المعلومات باللغة الإنجليزية**

![لوحة المعلومات باللغة الإنجليزية](docs/screenshots/dashboard-en-small.jpg)

## النشر

نسخة تعتمد على بيئة .NET المثبتة:

```powershell
dotnet publish src/Masareefy -c Release -o publish
```

نسخة تتضمن بيئة تنفيذ .NET لنظام Windows x64:

```powershell
dotnet publish src/Masareefy -c Release -r win-x64 --self-contained true -o publish-win-x64
```

يلزم SQL Server LocalDB في الحالتين. احتفظ بجميع ملفات مجلد النشر معًا.

## نطاق التشغيل

الإصدار مكتمل لوظائفه الأكاديمية المحددة. الاتصال الشبكي مخصص للجهاز نفسه أو شبكة محلية موثوقة، دون TLS أو مصادقة للرسائل أو مزامنة مالية أو إعادة إرسال للإشعارات الفائتة. نُفذ التحقق الشبكي محليًا؛ لا يتضمن السجل تجربة على جهازين ماديين.

تُنفذ عمليات قاعدة البيانات واشتقاق كلمات المرور تزامنيًا، بينما يعمل تصدير CSV وانتظار الشبكة بصورة غير حاجزة للواجهة. عزل الحسابات لا يمنع مسؤول Windows المحلي من الوصول المباشر إلى LocalDB. لا يتضمن التطبيق أدوارًا إدارية أو واجهة لاستعادة النسخ الاحتياطية، وتحتاج أحمال الاستخدام الإنتاجي إلى تقييم مستقل.

<a id="documentation"></a>

## التوثيق المرجعي

| الوثيقة | المحتوى |
|---|---|
| [المعمارية](ARCH_EXPLAIN.md) | توزيع المسؤوليات وتدفق البيانات ومبادئ OOP |
| [قاعدة البيانات](docs/DATABASE.md) | التخزين والعلاقات وADO.NET والمعاملات والترحيل |
| [العمل في الخلفية والشبكة](docs/PHASE3.md) | ملفات التنفيذ والتقدم والإلغاء وTCP والتزامن والتجربة |
| [التحقق](docs/VALIDATION.md) | سيناريوهات الاختبارات ونتائجها ونطاقها |

</div>
