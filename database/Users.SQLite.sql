-- SQLite ONLY, not SQL Server. Existing databases are migrated by UserAccountStore.
CREATE TABLE IF NOT EXISTS Users (
    UserName TEXT NOT NULL COLLATE NOCASE PRIMARY KEY,
    PasswordSalt TEXT NOT NULL,
    PasswordHash TEXT NOT NULL,
    RecoverySalt TEXT NOT NULL,
    RecoveryHash TEXT NOT NULL,
    RecoveryProtected TEXT NULL
);
-- RecoveryProtected is Base64 DPAPI ciphertext bound to the Windows user.
-- Passwords and recovery verification values use PBKDF2 SHA256 hashes, not plaintext.
