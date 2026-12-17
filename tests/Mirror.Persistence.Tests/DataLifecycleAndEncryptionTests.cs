using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Mirror.Core.Domain;
using Mirror.Core.Models;
using Mirror.Persistence;
using Xunit;

namespace Mirror.Persistence.Tests;

public class DataLifecycleAndEncryptionTests : IDisposable
{
    private readonly string _tempDir;

    public DataLifecycleAndEncryptionTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "mirror_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public async Task DeleteActivityRangeAsync_RemovesOnlyToday_PreservesYesterdayAndTomorrow()
    {
        string dbPath = Path.Combine(_tempDir, "range_delete.db");
        var factory = new SqliteConnectionFactory(dbPath);
        new DatabaseMigrator(factory).Migrate();
        var repo = new MirrorRepository(factory);

        var tz = TimeZoneInfo.Local;
        var localToday = DateTimeOffset.Now.Date;
        var todayStart = new DateTimeOffset(localToday, tz.GetUtcOffset(localToday));
        var tomorrowStart = todayStart.AddDays(1);
        var yesterdayMid = todayStart.AddHours(-12);
        var todayMid = todayStart.AddHours(10);
        var tomorrowMid = tomorrowStart.AddHours(10);

        await repo.InsertSessionAsync(new ActivitySession
        {
            AppKey = "code.exe", DisplayName = "VS Code", Category = "Development",
            StartUtc = yesterdayMid.UtcDateTime, EndUtc = yesterdayMid.UtcDateTime.AddMinutes(30),
            ActiveSeconds = 1800, CloseReason = SessionCloseReason.AppSwitch
        });
        await repo.InsertSessionAsync(new ActivitySession
        {
            AppKey = "code.exe", DisplayName = "VS Code", Category = "Development",
            StartUtc = todayStart.UtcDateTime, EndUtc = todayStart.UtcDateTime.AddMinutes(20),
            ActiveSeconds = 1200, CloseReason = SessionCloseReason.AppSwitch
        });
        await repo.InsertSessionAsync(new ActivitySession
        {
            AppKey = "msedge.exe", DisplayName = "Edge", Category = "Browsing",
            StartUtc = todayMid.UtcDateTime, EndUtc = todayMid.UtcDateTime.AddMinutes(15),
            ActiveSeconds = 900, CloseReason = SessionCloseReason.AppSwitch
        });
        await repo.InsertSessionAsync(new ActivitySession
        {
            AppKey = "code.exe", DisplayName = "VS Code", Category = "Development",
            StartUtc = tomorrowStart.UtcDateTime, EndUtc = tomorrowStart.UtcDateTime.AddMinutes(10),
            ActiveSeconds = 600, CloseReason = SessionCloseReason.AppSwitch
        });
        await repo.InsertSessionAsync(new ActivitySession
        {
            AppKey = "code.exe", DisplayName = "VS Code", Category = "Development",
            StartUtc = tomorrowMid.UtcDateTime, EndUtc = tomorrowMid.UtcDateTime.AddMinutes(10),
            ActiveSeconds = 600, CloseReason = SessionCloseReason.AppSwitch
        });

        long deleted = await repo.DeleteActivityRangeAsync(todayStart, tomorrowStart);
        Assert.Equal(2, deleted);

        var remaining = await repo.GetSessionsAsync(yesterdayMid.UtcDateTime.AddDays(-1), tomorrowMid.UtcDateTime.AddDays(1));
        Assert.Equal(3, remaining.Count);
        Assert.Contains(remaining, s => s.StartUtc.ToUniversalTime() == yesterdayMid.UtcDateTime);
        Assert.Contains(remaining, s => s.StartUtc.ToUniversalTime() == tomorrowStart.UtcDateTime);
        Assert.Contains(remaining, s => s.StartUtc.ToUniversalTime() == tomorrowMid.UtcDateTime);
    }

    [Fact]
    public async Task PurgeAllDataAsync_ClearsAllUserTables_PreservesSchema()
    {
        string dbPath = Path.Combine(_tempDir, "purge_all.db");
        var factory = new SqliteConnectionFactory(dbPath);
        new DatabaseMigrator(factory).Migrate();
        var repo = new MirrorRepository(factory);

        await repo.InsertSessionAsync(new ActivitySession
        {
            AppKey = "code.exe", DisplayName = "VS Code", Category = "Development",
            StartUtc = DateTime.UtcNow.AddMinutes(-10), EndUtc = DateTime.UtcNow,
            ActiveSeconds = 600, CloseReason = SessionCloseReason.AppSwitch
        });
        await repo.InsertFocusSessionAsync(new FocusSession
        {
            StartUtc = DateTime.UtcNow.AddMinutes(-25), EndUtc = DateTime.UtcNow,
            PlannedDurationSeconds = 1500, ActualDurationSeconds = 1500,
            ContextName = "Coding", SwitchCount = 0, UniqueAppCount = 1
        });
        await repo.UpsertRecalibratedThresholdAsync("threshold_high_switch", 12);
        await repo.SavePatternPreferenceAsync(BehavioralPatternType.HighSwitchingBurst, PatternVisibility.Hide);
        await repo.SaveCategoryOverrideAsync("custom.exe", "Development");

        await repo.PurgeAllDataAsync();

        var counts = await repo.GetDataInventoryCountsAsync();
        Assert.Equal(0, counts.SessionCount);
        Assert.Equal(0, counts.FocusSessionCount);
        Assert.Equal(0, counts.SettingsCount);
        Assert.Equal(0, counts.CategoryOverrideCount);
        Assert.Empty(await repo.GetRecalibratedThresholdsAsync());
        Assert.Empty(await repo.GetPatternPreferencesAsync());
        Assert.True(await repo.CheckDatabaseIntegrityAsync());
    }

    [Fact]
    public async Task EncryptedSqlite_NewDatabaseIsNotPlaintext_AndWrongKeyFails()
    {
        string dbPath = Path.Combine(_tempDir, "encrypted.db");
        string keyPath = Path.Combine(_tempDir, "encrypted.db.key");

        var factory = SqliteConnectionFactory.CreateEncrypted(dbPath, keyPath);
        Assert.True(factory.IsEncrypted);
        new DatabaseMigrator(factory).Migrate();
        var repo = new MirrorRepository(factory);

        await repo.InsertSessionAsync(new ActivitySession
        {
            AppKey = "code.exe", DisplayName = "VS Code", Category = "Development",
            StartUtc = DateTime.UtcNow.AddMinutes(-5), EndUtc = DateTime.UtcNow,
            ActiveSeconds = 300, CloseReason = SessionCloseReason.AppSwitch
        });

        Assert.False(DatabaseKeyManager.IsPlaintextSqliteFile(dbPath));

        // Clear connection pools so SQLCipher reads from disk with the supplied key
        SqliteConnection.ClearAllPools();

        // Reopening with wrong key must fail
        var wrongFactory = new SqliteConnectionFactory(dbPath, "WRONG_KEY_0000");
        Assert.Throws<SqliteException>(() =>
        {
            using var conn = wrongFactory.CreateConnection();
        });

        SqliteConnection.ClearAllPools();

        // Reopening with correct DPAPI-protected key succeeds
        var reopenedFactory = SqliteConnectionFactory.CreateEncrypted(dbPath, keyPath);
        var reopenedRepo = new MirrorRepository(reopenedFactory);
        var sessions = await reopenedRepo.GetSessionsAsync(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
        Assert.Single(sessions);
    }

    public void Dispose()
    {
        try
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }
        catch
        {
            // Ignore temp cleanup lock
        }
    }
}
