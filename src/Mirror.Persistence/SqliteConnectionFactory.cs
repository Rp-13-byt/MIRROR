using Microsoft.Data.Sqlite;

namespace Mirror.Persistence;

public interface ISqliteConnectionFactory
{
    string DatabasePath { get; }
    bool IsEncrypted { get; }
    SqliteConnection CreateConnection();
}

public class SqliteConnectionFactory : ISqliteConnectionFactory
{
    static SqliteConnectionFactory()
    {
        SQLitePCL.Batteries_V2.Init();
    }

    private readonly string? _encryptionKey;

    public string DatabasePath { get; }
    public bool IsEncrypted => !string.IsNullOrEmpty(_encryptionKey);

    public SqliteConnectionFactory(string? customDbPath = null, string? encryptionKey = null)
    {
        if (!string.IsNullOrWhiteSpace(customDbPath))
        {
            DatabasePath = customDbPath;
        }
        else
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string mirrorDir = Path.Combine(localAppData, "Mirror", "Data");
            Directory.CreateDirectory(mirrorDir);
            DatabasePath = Path.Combine(mirrorDir, "mirror.db");
        }

        _encryptionKey = string.IsNullOrWhiteSpace(encryptionKey) ? null : encryptionKey;
    }

    public static SqliteConnectionFactory CreateEncrypted(string dbPath, string? keyFilePath = null)
    {
        string resolvedKeyPath = keyFilePath ?? (dbPath + ".key");
        string key = DatabaseKeyManager.GetOrCreateProtectedKey(resolvedKeyPath);
        return new SqliteConnectionFactory(dbPath, key);
    }

    public SqliteConnection CreateConnection()
    {
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        };

        if (!string.IsNullOrEmpty(_encryptionKey))
        {
            builder.Password = _encryptionKey;
        }

        var connection = new SqliteConnection(builder.ConnectionString);
        connection.Open();

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;
                PRAGMA foreign_keys = ON;
                PRAGMA busy_timeout = 5000;
            ";
            cmd.ExecuteNonQuery();
        }

        return connection;
    }
}
