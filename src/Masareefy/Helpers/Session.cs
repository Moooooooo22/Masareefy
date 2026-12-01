namespace Masareefy.Helpers
{
    /// <summary>بيحتفظ باسم المستخدم طول ما البرنامج شغال.</summary>
    public static class Session
    {
        // الاسم بيتغير بعد نجاح تسجيل الدخول.
        public static string UserName = string.Empty;
        public static string RecoveryCode;
        public static void Clear() { UserName = string.Empty; RecoveryCode = null; }
    }
}
