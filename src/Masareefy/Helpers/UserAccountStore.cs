using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace Masareefy.Helpers
{
    /// <summary>إدارة حسابات SQLite والتحقق من كلمات المرور ورموز الاستعادة.</summary>
    public static class UserAccountStore
    {
        private const int HashIterations = 600000;
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private static readonly string DatabasePath = Environment.GetEnvironmentVariable("MASAREEFY_USERS_PATH") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Masareefy", "users.db");

        public static bool Register(string userName, string password, out string recoveryCode, out string error)
        {
            recoveryCode = null;
            error = null;
            userName = (userName ?? string.Empty).Trim();
            if (userName.Length < 3 || userName.Length > 32)
            {
                error = UiText.T("اسم المستخدم يجب أن يكون بين 3 و32 حرفًا.");
                return false;
            }
            if (password == null || password.Length < 8 || password.Length > 128)
            {
                error = UiText.T("كلمة المرور يجب أن تكون بين 8 و128 حرفًا.");
                return false;
            }

            var passwordSalt = RandomNumberGenerator.GetBytes(SaltSize);
            var passwordHash = Hash(password, passwordSalt);
            recoveryCode = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            var recoverySalt = RandomNumberGenerator.GetBytes(SaltSize);
            var recoveryHash = Hash(recoveryCode, recoverySalt);

            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Users (UserName, PasswordSalt, PasswordHash, RecoverySalt, RecoveryHash, RecoveryProtected, UserId) VALUES ($name, $passwordSalt, $passwordHash, $recoverySalt, $recoveryHash, $protected, $userId);";
                command.Parameters.AddWithValue("$userId", Guid.NewGuid().ToString("D"));
                command.Parameters.AddWithValue("$protected", Protect(recoveryCode));
                command.Parameters.AddWithValue("$name", userName);
                command.Parameters.AddWithValue("$passwordSalt", Convert.ToBase64String(passwordSalt));
                command.Parameters.AddWithValue("$passwordHash", Convert.ToBase64String(passwordHash));
                command.Parameters.AddWithValue("$recoverySalt", Convert.ToBase64String(recoverySalt));
                command.Parameters.AddWithValue("$recoveryHash", Convert.ToBase64String(recoveryHash));
                try
                {
                    command.ExecuteNonQuery();
                    return true;
                }
                catch (SqliteException exception) when (exception.SqliteErrorCode == 19)
                {
                    recoveryCode = null;
                    error = UiText.T("اسم المستخدم مستخدم بالفعل.");
                    return false;
                }
            }
        }

        public sealed class AccountIdentity
        {
            public Guid UserId { get; set; }
            public string UserName { get; set; }
        }

        public static List<AccountIdentity> GetAccountIdentities()
        {
            var accounts = new List<AccountIdentity>();
            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT UserId, UserName FROM Users ORDER BY UserName;";
                using (var reader = command.ExecuteReader())
                    while (reader.Read()) accounts.Add(new AccountIdentity { UserId = Guid.Parse(reader.GetString(0)), UserName = reader.GetString(1) });
            }
            return accounts;
        }

        public static bool SignIn(string userName, string password)
        {
            Session.Clear();
            if (!VerifyCredentials(userName, password)) return false;
            AccountIdentity account;
            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT UserId, UserName FROM Users WHERE UserName=$name COLLATE NOCASE";
                command.Parameters.AddWithValue("$name", userName.Trim());
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) return false;
                    account = new AccountIdentity { UserId = Guid.Parse(reader.GetString(0)), UserName = reader.GetString(1) };
                }
            }
            DatabaseService.EnsureAccount(account);
            Session.Start(account.UserId, account.UserName, GetRecoveryCode(account.UserName));
            return true;
        }

        public static bool VerifyCredentials(string userName, string password)
        {
            if (string.IsNullOrWhiteSpace(userName) || password == null)
                return false;

            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT PasswordSalt, PasswordHash FROM Users WHERE UserName = $name COLLATE NOCASE;";
                command.Parameters.AddWithValue("$name", userName.Trim());
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        return false;
                    var salt = Convert.FromBase64String(reader.GetString(0));
                    var expectedHash = Convert.FromBase64String(reader.GetString(1));
                    return CryptographicOperations.FixedTimeEquals(Hash(password, salt), expectedHash);
                }
            }
        }

        public static bool ResetPassword(string userName, string recoveryCode, string newPassword, out string error)
        {
            error = null;
            if (newPassword == null || newPassword.Length < 8 || newPassword.Length > 128)
            {
                error = UiText.T("كلمة المرور الجديدة يجب أن تكون بين 8 و128 حرفًا.");
                return false;
            }

            using (var connection = OpenConnection())
            using (var select = connection.CreateCommand())
            {
                select.CommandText = "SELECT RecoverySalt, RecoveryHash FROM Users WHERE UserName = $name COLLATE NOCASE;";
                select.Parameters.AddWithValue("$name", (userName ?? string.Empty).Trim());
                using (var reader = select.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        error = UiText.T("اسم المستخدم أو كود الاستعادة غير صحيح.");
                        return false;
                    }
                    var salt = Convert.FromBase64String(reader.GetString(0));
                    var expectedHash = Convert.FromBase64String(reader.GetString(1));
                    if (!CryptographicOperations.FixedTimeEquals(Hash(NormalizeRecoveryCode(recoveryCode), salt), expectedHash))
                    {
                        error = UiText.T("اسم المستخدم أو كود الاستعادة غير صحيح.");
                        return false;
                    }
                }
            }

            var newSalt = RandomNumberGenerator.GetBytes(SaltSize);
            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE Users SET PasswordSalt = $salt, PasswordHash = $hash WHERE UserName = $name COLLATE NOCASE;";
                command.Parameters.AddWithValue("$salt", Convert.ToBase64String(newSalt));
                command.Parameters.AddWithValue("$hash", Convert.ToBase64String(Hash(newPassword, newSalt)));
                command.Parameters.AddWithValue("$name", (userName ?? string.Empty).Trim());
                return command.ExecuteNonQuery() == 1;
            }
        }

        private static SqliteConnection OpenConnection()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath));
            var connection = new SqliteConnection("Data Source=" + DatabasePath);
            try
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "CREATE TABLE IF NOT EXISTS Users (UserName TEXT NOT NULL COLLATE NOCASE PRIMARY KEY, PasswordSalt TEXT NOT NULL, PasswordHash TEXT NOT NULL, RecoverySalt TEXT NOT NULL, RecoveryHash TEXT NOT NULL, RecoveryProtected TEXT NULL, UserId TEXT NOT NULL UNIQUE);";
                    command.ExecuteNonQuery();
                }
                using (var identitySchema = connection.CreateCommand())
                {
                    identitySchema.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Users') WHERE name='UserId';";
                    if (Convert.ToInt32(identitySchema.ExecuteScalar()) == 0)
                    {
                        using (var backup = new SqliteConnection("Data Source=" + LocalBackup.NewPath("accounts-before-isolation", ".db")))
                        { backup.Open(); connection.BackupDatabase(backup); }
                        using (var transaction = connection.BeginTransaction())
                        {
                            identitySchema.Transaction = transaction;
                            identitySchema.CommandText = "ALTER TABLE Users ADD COLUMN UserId TEXT NULL;";
                            identitySchema.ExecuteNonQuery();
                            var names = new List<string>();
                            identitySchema.CommandText = "SELECT UserName FROM Users;";
                            using (var reader = identitySchema.ExecuteReader()) while (reader.Read()) names.Add(reader.GetString(0));
                            foreach (var name in names)
                            {
                                identitySchema.CommandText = "UPDATE Users SET UserId=$id WHERE UserName=$name";
                                identitySchema.Parameters.Clear();
                                identitySchema.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
                                identitySchema.Parameters.AddWithValue("$name", name); identitySchema.ExecuteNonQuery();
                            }
                            identitySchema.CommandText = "CREATE UNIQUE INDEX IX_Users_UserId ON Users(UserId);";
                            identitySchema.Parameters.Clear(); identitySchema.ExecuteNonQuery(); transaction.Commit();
                        }
                    }
                }
                using (var schema = connection.CreateCommand())
                {
                    schema.CommandText = "SELECT COUNT(*) FROM pragma_table_info('Users') WHERE name='RecoveryProtected';";
                    if (Convert.ToInt32(schema.ExecuteScalar()) == 0)
                    {
                        schema.CommandText = "ALTER TABLE Users ADD COLUMN RecoveryProtected TEXT NULL;";
                        schema.ExecuteNonQuery();
                    }
                }
                return connection;
            }
            catch { connection.Dispose(); throw; }
        }

        public static string GetRecoveryCode(string userName)
        {
            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT RecoveryProtected FROM Users WHERE UserName=$name COLLATE NOCASE";
                command.Parameters.AddWithValue("$name", userName);
                var value = command.ExecuteScalar();
                if (value == null || value == DBNull.Value) return null;
                try { return System.Text.Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String((string)value), null, DataProtectionScope.CurrentUser)); }
                catch (CryptographicException) { return null; }
            }
        }

        public static string RegenerateRecoveryCode(string userName)
        {
            if (Session.UserName != userName) throw new InvalidOperationException("Sign in first.");
            var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            var salt = RandomNumberGenerator.GetBytes(SaltSize);
            using (var connection = OpenConnection())
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "UPDATE Users SET RecoverySalt=$salt, RecoveryHash=$hash, RecoveryProtected=$protected WHERE UserName=$name COLLATE NOCASE";
                command.Parameters.AddWithValue("$salt", Convert.ToBase64String(salt));
                command.Parameters.AddWithValue("$hash", Convert.ToBase64String(Hash(code, salt)));
                command.Parameters.AddWithValue("$protected", Protect(code));
                command.Parameters.AddWithValue("$name", userName);
                if (command.ExecuteNonQuery() != 1) throw new InvalidOperationException("Account not found.");
            }
            return code;
        }

        private static string Protect(string code) => Convert.ToBase64String(ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(code), null, DataProtectionScope.CurrentUser));

        private static byte[] Hash(string value, byte[] salt)
        {
            return Rfc2898DeriveBytes.Pbkdf2(value, salt, HashIterations, HashAlgorithmName.SHA256, HashSize);
        }

        private static string NormalizeRecoveryCode(string code)
        {
            return (code ?? string.Empty).Replace("-", string.Empty).Replace(" ", string.Empty).Trim().ToUpperInvariant();
        }
    }
}
