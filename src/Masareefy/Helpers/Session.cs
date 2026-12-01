using System;
namespace Masareefy.Helpers
{
    /// <summary>هوية الحساب المصادق عليه؛ لا تُستقبل ملكية السجلات من الواجهة.</summary>
    public static class Session
    {
        public static Guid UserId { get; private set; }
        public static string UserName { get; private set; } = string.Empty;
        public static string RecoveryCode;
        internal static void Start(Guid userId, string userName, string recoveryCode)
        {
            if (userId == Guid.Empty) throw new ArgumentException(nameof(userId));
            UserId = userId; UserName = userName; RecoveryCode = recoveryCode;
        }
        public static Guid RequireUserId()
        {
            if (UserId == Guid.Empty) throw new InvalidOperationException(UiText.IsArabic ? "يلزم تسجيل الدخول للوصول إلى البيانات." : "Sign in to access financial data.");
            return UserId;
        }
        public static void Clear() { UserId = Guid.Empty; UserName = string.Empty; RecoveryCode = null; }
    }
}
