using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

namespace Masareefy.Helpers
{
    public static class UiText
    {
        public static bool IsArabic { get; private set; } = true;
        public static RightToLeft Direction => IsArabic ? RightToLeft.Yes : RightToLeft.No;
        private static readonly string SettingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Masareefy", "language.txt");
        private static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            { "Masareefy - تسجيل الدخول", "Masareefy - Sign in" },
            { "Masareefy - مصاريفي", "Masareefy" },
            { "أدخل اسم المستخدم وكلمة المرور.", "Enter your username and password." },
            { "أكبر تصنيف", "Top category" },
            { "أهلًا بك في مصاريفي", "Welcome to Masareefy" },
            { "إجراءات", "Actions" },
            { "إجمالي هذا الشهر", "Total this month" },
            { "إخفاء كلمة المرور", "Hide password" },
            { "إدارة التصنيفات", "Manage categories" },
            { "إدارة السيرفر", "Server management" },
            { "إضافة تصنيف جديد", "Add category" },
            { "إضافة مصروف جديد", "Add expense" },
            { "إظهار أو إخفاء نص كلمة المرور", "Show or hide password text" },
            { "إظهار كلمة المرور", "Show password" },
            { "إلغاء", "Cancel" },
            { "إلى", "To" },
            { "إنشاء الحساب", "Create account" },
            { "إنشاء حساب جديد", "Create new account" },
            { "إنشاء حساب", "Sign up" },
            { "إيقاف السيرفر", "Stop server" },
            { "احتفظ بهذا الكود؛ سيُطلب عند نسيان كلمة المرور.", "Keep this code to reset your password." },
            { "اختار التصنيف", "Choose a category" },
            { "اختيار لون", "Choose color" },
            { "استخدام الميزانية الشهرية", "Monthly budget usage" },
            { "استعادة كلمة المرور", "Reset password" },
            { "اسم التصنيف", "Category name" },
            { "اسم الجهاز", "Device name" },
            { "اسم المستخدم أو كلمة المرور غير صحيحة.", "Incorrect username or password." },
            { "اسم المستخدم أو كود الاستعادة غير صحيح.", "Incorrect username or recovery code." },
            { "اسم المستخدم مستخدم بالفعل.", "Username already exists." },
            { "اسم المستخدم يجب أن يكون بين 3 و32 حرفًا.", "Username must be 3 to 32 characters." },
            { "اسم المستخدم", "Username" },
            { "اكتب اسم التصنيف", "Enter a category name" },
            { "اكتب وصف للمصروف", "Enter an expense description" },
            { "الأجهزة المتصلة", "Connected devices" },
            { "الاسم ده موجود قبل كده", "This name already exists" },
            { "التاريخ", "Date" },
            { "التصنيف", "Category" },
            { "التصنيفات", "Categories" },
            { "التقارير", "Reports" },
            { "التنبيهات", "Alerts" },
            { "الحالة", "Status" },
            { "السنة", "Year" },
            { "السيرفر متوقف", "Server stopped" },
            { "السيرفر يعمل", "Server running" },
            { "السيرفر", "Server" },
            { "الشهر", "Month" },
            { "الصفحة الرئيسية", "Dashboard" },
            { "العنوان", "Address" },
            { "اللون", "Color" },
            { "المبلغ (EGP)", "Amount (EGP)" },
            { "المبلغ لازم يكون رقم أكبر من صفر", "Amount must be greater than zero" },
            { "المتبقي", "Remaining" },
            { "المصاريف الشهرية", "Monthly expenses" },
            { "المصاريف", "Expenses" },
            { "المصروف الحالي", "Spent this month" },
            { "المصروف حسب التصنيف", "Spending by category" },
            { "المصروف", "Spent" },
            { "المنفذ", "Port" },
            { "الميزانية الشهرية (EGP)", "Monthly budget (EGP)" },
            { "الميزانية لازم تكون رقم (صفر أو أكتر)", "Budget must be zero or greater" },
            { "الميزانية مقابل المصروف", "Budget vs spending" },
            { "النسبة", "Usage" },
            { "الوصف", "Description" },
            { "بحث في الوصف...", "Search descriptions..." },
            { "تأكيد كلمة المرور الجديدة", "Confirm new password" },
            { "تأكيد كلمة المرور", "Confirm password" },
            { "تجاوز الميزانية", "Over budget" },
            { "تسجيل الدخول", "Sign in" },
            { "تشغيل السيرفر", "Start server" },
            { "تصدير CSV (في الخلفية) هيتعمل في خطوة الـ Threading.", "Background CSV export is reserved for the threading step." },
            { "تصدير إلى CSV", "Export CSV" },
            { "تعديل التصنيف", "Edit category" },
            { "تعديل المصروف", "Edit expense" },
            { "تعذر النسخ. احتفظ بالكود الظاهر.", "Could not copy. Save the displayed code." },
            { "تعذّر إنشاء الحساب في قاعدة البيانات.", "Could not create the account." },
            { "تعذّر الوصول إلى قاعدة الحسابات.", "Could not access the accounts database." },
            { "تعذّر تحديث كلمة المرور في قاعدة البيانات.", "Could not update the password." },
            { "تغيير كلمة المرور", "Change password" },
            { "تم استخدام ", "Used " },
            { "% من الميزانية", "% of budget" },
            { "تم تغيير كلمة المرور. يمكنك تسجيل الدخول الآن.", "Password changed. You can sign in now." },
            { "تم نسخ كود الاستعادة.", "Recovery code copied." },
            { "تنبيه ميزانية", "Budget alert" },
            { "توزيع المصاريف حسب التصنيف", "Spending distribution" },
            { "ج.م", "EGP" },
            { "حالة السيرفر", "Server status" },
            { "حالة الميزانية", "Budget status" },
            { "حذف تصنيف", "Delete category" },
            { "حذف مصروف", "Delete expense" },
            { "حفظ", "Save" },
            { "حفظت الكود", "Done" },
            { "سجّل الدخول لمتابعة مصاريفك", "Sign in to track your expenses" },
            { "شهر ", "Month " },
            { "عدد النتائج: ", "Results: " },
            { "عرض الأجهزة", "View devices" },
            { "عرض التقرير", "Show report" },
            { "غير متصل", "Disconnected" },
            { "كل التصنيفات", "All categories" },
            { "كلمة المرور (8 أحرف على الأقل)", "Password (at least 8 characters)" },
            { "كلمة المرور الجديدة يجب أن تكون بين 8 و128 حرفًا.", "New password must be 8 to 128 characters." },
            { "كلمة المرور الجديدة", "New password" },
            { "كلمة المرور يجب أن تكون بين 8 و128 حرفًا.", "Password must be 8 to 128 characters." },
            { "كلمة المرور", "Password" },
            { "كلمتا المرور غير متطابقتين.", "Passwords do not match." },
            { "كود استعادة الحساب", "Account recovery code" },
            { "كود الاستعادة", "Recovery code" },
            { "لا يوجد", "None" },
            { "متصل الآن", "Connected" },
            { "متوقف", "Stopped" },
            { "مقارنة بالشهر الماضي", "Compared with last month" },
            { "ملاحظات (اختياري)", "Notes (optional)" },
            { "من بيانات قاعدة البيانات", "From database records" },
            { "من", "From" },
            { "منذ", "Since" },
            { "نسخ الكود", "Copy code" },
            { "نسيت كلمة المرور؟", "Forgot password?" },
            { "نوع التقرير", "Report type" },
            { "وقت الاتصال", "Connected at" },
            { "وقت التشغيل", "Uptime" },
            { "يعمل", "Running" },
            { "عرض / نسخ الكود", "Show / copy code" },
            { "الكود القديم محفوظ كهاش. استخدم توليد كود جديد.", "The old code is hashed. Generate a new recovery code." },
            { "توليد كود جديد", "Generate new code" },
            { "الكود الجديد يلغي القديم. متابعة؟", "The new code replaces the old code. Continue?" },
            { "تسجيل الخروج", "Sign out" },
            { "متصل بقاعدة البيانات", "Database connected" },
            { "غير متصل بقاعدة البيانات", "Database disconnected" },
            { "يناير", "January" },
            { "فبراير", "February" },
            { "مارس", "March" },
            { "أبريل", "April" },
            { "مايو", "May" },
            { "يونيو", "June" },
            { "يوليو", "July" },
            { "أغسطس", "August" },
            { "سبتمبر", "September" },
            { "أكتوبر", "October" },
            { "نوفمبر", "November" },
            { "ديسمبر", "December" },
            { "تعذر إضافة التصنيف:\n", "Could not add category:\n" },
            { "تعذر إضافة المصروف:\n", "Could not add expense:\n" },
            { "تعذر تجهيز قاعدة بيانات المصاريف:\n", "Could not initialize expenses database:\n" },
            { "تعذر تعديل التصنيف:\n", "Could not update category:\n" },
            { "تعذر تعديل المصروف:\n", "Could not update expense:\n" },
            { "تعذر حذف المصروف:\n", "Could not delete expense:\n" },
            { "خطأ في قراءة المصاريف من قاعدة البيانات:\n", "Could not load expenses:\n" },
            { "متأكد إنك عايز تحذف التصنيف ده؟\n", "Delete this category?\n" },
            { "متأكد إنك عايز تحذف المصروف ده؟\n", "Delete this expense?\n" },
            { "مينفعش تحذف تصنيف عليه مصاريف أو حدث خطأ:\n", "Category has expenses or a database error occurred:\n" },
        };
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, Original> Originals = new System.Runtime.CompilerServices.ConditionalWeakTable<Control, Original>();
        private sealed class Original { public string Text; public ContentAlignment Align; }
        public static string T(string arabic) => !IsArabic && English.TryGetValue(arabic, out var value) ? value : arabic;
        public static string[] MonthNames => Array.ConvertAll(new[] { "يناير", "فبراير", "مارس", "أبريل", "مايو", "يونيو", "يوليو", "أغسطس", "سبتمبر", "أكتوبر", "نوفمبر", "ديسمبر" }, T);
        public static void Load() { try { IsArabic = !File.Exists(SettingsPath) || File.ReadAllText(SettingsPath) != "en"; } catch (IOException) { } }
        public static void SetLanguage(bool arabic)
        {
            IsArabic = arabic;
            try { Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)); File.WriteAllText(SettingsPath, arabic ? "ar" : "en"); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        public static void Apply(Control root)
        {
            root.SuspendLayout();
            // Text input, stored category names and codes are never translated.
            if (!(root is TextBoxBase) && !(root is ComboBox) && !(root is DateTimePicker))
            {
                var original = Originals.GetValue(root, c => new Original { Text = IsArabic ? c.Text : ToArabic(c.Text), Align = c is Label label ? label.TextAlign : ContentAlignment.MiddleCenter });
                if (English.ContainsKey(original.Text)) root.Text = T(original.Text);
                else if (root is Label && root.Tag as string == "LocalizeDynamic")
                {
                    var current = ToArabic(root.Text);
                    if (English.ContainsKey(current)) root.Text = T(current);
                }
                if (root is Label label)
                {
                    label.TextAlign = original.Align;
                }
            }
            if (!(root is TextBox box && (box.ReadOnly || box.UseSystemPasswordChar)) && !(root is DateTimePicker)) root.RightToLeft = Direction;
            if (root is FlowLayoutPanel flow) { flow.RightToLeft = RightToLeft.No; flow.FlowDirection = IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight; }
            foreach (Control child in root.Controls) Apply(child);
            if (root.Tag as string == "KeepLtr") root.RightToLeft = RightToLeft.No;
            root.ResumeLayout();
            root.Invalidate();
        }
        private static ContentAlignment Mirror(ContentAlignment alignment) => alignment == ContentAlignment.MiddleRight ? ContentAlignment.MiddleLeft : alignment == ContentAlignment.MiddleLeft ? ContentAlignment.MiddleRight : alignment;
        private static string ToArabic(string text)
        {
            foreach (var pair in English) if (pair.Value == text) return pair.Key;
            return text;
        }
    }
}
