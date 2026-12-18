using System.Security.Cryptography;
using System.Text;

namespace Mirror.Persistence;

/// <summary>
/// Manages a cryptographically random 32-byte SQLCipher database key protected at rest
/// using Windows DPAPI (CurrentUser scope). Never logs or hardcodes encryption keys.
/// </summary>
public static class DatabaseKeyManager
{
    private const int KeyLengthBytes = 32;

    public static string GetOrCreateProtectedKey(string keyFilePath)
    {
        if (File.Exists(keyFilePath))
        {
            byte[] protectedBytes = File.ReadAllBytes(keyFilePath);
            byte[] rawKey = OperatingSystem.IsWindows()
                ? ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser)
                : protectedBytes;
            return Convert.ToHexString(rawKey);
        }

        byte[] newKey = RandomNumberGenerator.GetBytes(KeyLengthBytes);
        string? dir = Path.GetDirectoryName(keyFilePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        byte[] bytesToWrite = OperatingSystem.IsWindows()
            ? ProtectedData.Protect(newKey, null, DataProtectionScope.CurrentUser)
            : newKey;
        File.WriteAllBytes(keyFilePath, bytesToWrite);
        return Convert.ToHexString(newKey);
    }

    public static bool IsPlaintextSqliteFile(string dbPath)
    {
        if (!File.Exists(dbPath)) return false;
        var fi = new FileInfo(dbPath);
        if (fi.Length < 16) return false;

        Span<byte> header = stackalloc byte[16];
        using var fs = new FileStream(dbPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        int read = fs.Read(header);
        if (read < 16) return false;

        ReadOnlySpan<byte> sqliteMagic = "SQLite format 3\0"u8;
        return header.SequenceEqual(sqliteMagic);
    }
}
