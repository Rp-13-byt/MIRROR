# 05 — Database Encryption Report (`BUG-003`)

## Root Cause
`SqliteConnectionFactory` previously used standard `Microsoft.Data.Sqlite` (`e_sqlite3`) with no encryption key, producing plaintext `SQLite format 3\0` files.

## Implemented Architecture
- **`src/Mirror.Persistence/Mirror.Persistence.csproj`**: Switched to `Microsoft.Data.Sqlite.Core 8.0.10` + `SQLitePCLRaw.bundle_e_sqlcipher 2.1.11` + `System.Security.Cryptography.ProtectedData 8.0.0`.
- **`src/Mirror.Persistence/DatabaseKeyManager.cs`**: Generates a 32-byte cryptographically random key (`RandomNumberGenerator.GetBytes(32)`) and protects it at rest using Windows DPAPI (`ProtectedData.Protect(..., DataProtectionScope.CurrentUser)`). Never logs or hardcodes keys.
- **`src/Mirror.Persistence/SqliteConnectionFactory.cs`**: Calls `SQLitePCL.Batteries_V2.Init()` and supplies `builder.Password = _encryptionKey` when encrypted.
- **`src/Mirror.App/Services/AppServices.cs`**: Encrypts all newly created databases via `SqliteConnectionFactory.CreateEncrypted(dbPath)`. Preserves the user's existing plaintext `%LOCALAPPDATA%\Mirror\mirror.db` untouched (`DatabaseKeyManager.IsPlaintextSqliteFile`) until explicit migration is approved.

## Verification (`tests/Mirror.Persistence.Tests/DataLifecycleAndEncryptionTests.cs`)
- `EncryptedSqlite_NewDatabaseIsNotPlaintext_AndWrongKeyFails`: Confirms encrypted file does NOT begin with `SQLite format 3\0`, fails to open with wrong key (`SqliteException`), and reopens cleanly with the DPAPI-protected key.
