namespace Masareefy.Helpers
{
    /// <summary>بيانات المستخدم النشط طوال الجلسة.</summary>
    public static class Session
    {
        public static string UserName = string.Empty;
        public static string RecoveryCode;
        public static void Clear() { UserName = string.Empty; RecoveryCode = null; }
    }
}
