-- SQLite schema. Existing rows receive a persistent GUID through UserAccountStore.
CREATE TABLE IF NOT EXISTS Users (
 UserName TEXT NOT NULL COLLATE NOCASE PRIMARY KEY,
 PasswordSalt TEXT NOT NULL, PasswordHash TEXT NOT NULL,
 RecoverySalt TEXT NOT NULL, RecoveryHash TEXT NOT NULL,
 RecoveryProtected TEXT NULL, UserId TEXT NOT NULL UNIQUE
);
-- FinancialUsers in SQL Server stores the same GUID, never the password hashes.
