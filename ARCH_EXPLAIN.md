# معمارية Masareefy الحالية

الدليل الشامل في [README](README.md)، وأسئلة ADO.NET في [ملف المناقشة](docs/DATABASE_DISCUSSION_AR.md).

## المسؤوليات

| الطبقة | الملفات | دورها |
|---|---|---|
| بداية وعمر التطبيق | Program، Session | تهيئة SQL، دورة دخول/خروج، مسح الجلسة |
| نوافذ الإدخال | Forms | حقول وتحقق وحوارات، وإرجاع Model عبر Result |
| صفحات العرض | Views | قوائم وفلاتر ورسوم واستدعاء خدمة البيانات |
| SQL Server | DatabaseService + database/Schema.sql | CRUD، queries، DataTable، reader، scalar، transactions |
| حسابات SQLite | UserAccountStore | تسجيل وhash/reset وDPAPI للكود |
| لغة | UiText | قاموس عربي/English واتجاه وعرض اللغة |
| شكل | Theme وControls | تنسيق مشترك وعناصر GDI+ |
| Models | Expense وCategory وChartSlice | نقل بيانات بدون تنفيذ SQL |

## حدود الاعتماديات

الصفحات تعتمد مباشرة على static DatabaseService. ده فصل مسؤوليات عملي وليس Clean Architecture كاملة. لا repository interfaces ولا DI؛ لا داعي لإضافة طبقات بلا احتياج لمجرد زيادة عدد الملفات.

BaseView أصل UserControl مشترك. Controls تخصص الرسم في OnPaint، وتستخدم GfxPath وIconPainter. النوافذ تتخلص من الموارد، والتايمر الخاص بالسيرفر يُغلق مع الصفحة.

## لماذا اتحذفت SampleData؟

كانت تحتوي قوائم مصاريف وتصنيفات ديمو غير مستخدمة في التخزين، وبعض التحقق والألوان كان يقرأ منها بالخطأ. الآن التحقق والألوان من SQL، وأسماء الشهور في UiText. بيانات المثال الفعلية موجودة في Schema.sql.

## نقاط مقصودة

- CSV مجرد placeholder؛ لم يُنفّذ threading.
- ServerView محاكاة؛ لم يُنفّذ networking.
- الحسابات منفصلة تقنيًا عن دفتر المصاريف المشترك؛ لا عزل بيانات حسب المستخدم.
- بيانات المستخدم لا تُترجم، وإنما عناوين الواجهة فقط.
- لا بنية موافقات أو صلاحيات أو log مركزي مستحدثة في هذه النسخة.
