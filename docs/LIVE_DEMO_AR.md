# خطة تعديل مباشر قدام المعيدة

## قبل العرض

افتح Solution وSQL Server Management Studio أو sqlcmd. استخدم قاعدة تجربة باسم يبدأ بـMasareefyCheck، وSQLite منفصلة. لا تعمل DROP أو ALTER على بياناتك الأصلية أثناء التدريب.

```powershell
$env:MASAREEFY_DATABASE = 'MasareefyCheckDemo'
$env:MASAREEFY_USERS_PATH = Join-Path $PWD 'work/demo-users.db'
dotnet run --project src/Masareefy -c Release
```

أي أمر SQL يدوي خلال العرض لازم تختار له `MasareefyCheckDemo` أيضًا. المتغير يخص التطبيق فقط، ولا يغيّر قاعدة نافذة SSMS تلقائيًا.

## تجربة 1 — علاقة التصنيف بالمصروف (3 دقائق)

1. أنشئ تصنيفًا اسمه «مناقشة» وميزانية 1000.
2. أضف مصروفًا اليوم بقيمة 120.50 وتصنيف مناقشة.
3. افتح `StudyQueries.sql` وشاهد الـJOIN والمبلغ.
4. غيّر اسم التصنيف إلى «مناقشة ADO»؛ المصروف يظهر بالاسم الجديد لأن الربط بالـId.
5. حاول حذف التصنيف؛ FK يمنع ذلك. اشرح الفرق بين منع الحذف وcascade.

## تجربة 2 — transaction وتحديث الشهر (4 دقائق)

1. شاهد MonthlySummaries قبل التعديل.
2. عدّل نفس المصروف إلى الشهر السابق وغير القيمة إلى 200.25.
3. شغّل مقارنة SUM بالملخص؛ الشهران يجب أن يتطابقا.
4. احذف المصروف ثم التصنيف. افهم أن الملخص الفارغ يختفي.
5. افتح `DatabaseService.UpdateExpense` ثم `ExecuteExpense` و`RebuildSummaries`، واشرح نفس connection/transaction.

## تجربة 3 — تعديل Query بسيط (دقيقتان)

في `GetExpenses` غيّر فقط `ORDER BY e.ExpenseDate DESC, e.Id DESC` إلى ASC، وأعد build والتشغيل، ثم أعده إلى الأصل. ده تعديل واضح، لا يحتاج ALTER، ويثبت إنك عارف مكان query.

لتجربة الفلتر بدون تعديل كود: اكتب وصفًا يحتوي apostrophe مثل `Student's lunch`، ثم ابحث عنه. افتح سطر `@search` واشرح لماذا القيمة لا تُدمج في SQL.

## تجربة 4 — إضافة عمود اختياري (مثال تذاكره، غير مطبق في النسخة)

المطلوب الافتراضي: `PaymentMethod` طريقة الدفع، بدون فرض قيمة على السجلات القديمة.

1. على قاعدة التدريب نفّذ:

```sql
ALTER TABLE dbo.Expenses ADD PaymentMethod NVARCHAR(30) NULL;
```

2. أضف نفس العمود إلى CREATE TABLE في `database/Schema.sql` لتجهيز قواعد جديدة. مجرد تغيير CREATE لن يغيّر قاعدة موجودة.
3. أضف `public string PaymentMethod { get; set; }` إلى `Models/Expense.cs`.
4. في `GetExpenses`: أضف العمود في نهاية SELECT، واقرأه مع معالجة NULL، ثم ضعه في الـModel.
5. في INSERT وUPDATE أضف العمود و`@paymentMethod` وحدد `SqlDbType.NVarChar, 30`؛ اربط القيمة أو `DBNull.Value` في مساري الإضافة والتعديل.
6. في ExpenseDialog أضف الحقل واجعله اختياريًا، واملأه عند التعديل، وأرجعه في Result. عدّل حجم الحوار ومواضع أزراره إذا لزم.
7. أضف عنوانه للترجمة لو هيظهر في الواجهة، وعمودًا للجدول إن كان مطلوبًا.
8. ابنِ، أضف مصروفًا، أعد فتحه، عدّل طريقة الدفع، وتأكد من SELECT أنها اتخزنت. اختبر سجلًا قديمًا بقيمة NULL.

**الجزء المهم:** التعديل مش في SQL فقط؛ الرحلة كاملة Schema → Model → Query/Parameters → Dialog → العرض والتحقق.

## تجربة 5 — SQL من غير حفظ تغييرات

`database/LiveDemo.sql` يعمل BEGIN TRAN ثم INSERT/UPDATE/SELECT وينتهي ROLLBACK. نفّذه على قاعدة التدريب مع `sqlcmd -b` أو في SSMS كاملًا. لا تغيّر ROLLBACK إلى COMMIT إلا لو قاصد تحفظ بيانات التجربة.

## إزاي أرجع بعد التجارب؟

استعمل git diff للمقارنة وأعد التعديلات المحددة التي عملتها أنت فقط. لا تستخدم reset --hard وأنت عندك شغل غير محفوظ. متغيرات البيئة تُزال من جلسة PowerShell عند الانتهاء:

```powershell
Remove-Item Env:MASAREEFY_DATABASE
Remove-Item Env:MASAREEFY_USERS_PATH
```
