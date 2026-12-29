using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Mirror.Core.Domain;
using Mirror.Core.Models;
using Mirror.LLM.Copilot;
using Mirror.Persistence;
using Xunit;

namespace Mirror.AI.Tests;

public class CopilotEndToEndRegressionTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;
    private readonly MirrorRepository _repo;
    private readonly DateTimeOffset _fixedNow;

    public CopilotEndToEndRegressionTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "mirror_copilot_e2e_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "copilot_fixture.db");

        var factory = new SqliteConnectionFactory(_dbPath);
        new DatabaseMigrator(factory).Migrate();
        _repo = new MirrorRepository(factory);

        // Fixed local anchor: 2026-12-16 15:00 local time
        var tz = TimeZoneInfo.Local;
        var localNoon = new DateTime(2026, 12, 16, 15, 0, 0, DateTimeKind.Unspecified);
        _fixedNow = new DateTimeOffset(localNoon, tz.GetUtcOffset(localNoon));

        SeedDeterministicFixtureAsync().GetAwaiter().GetResult();
    }

    private async Task SeedDeterministicFixtureAsync()
    {
        var tz = TimeZoneInfo.Local;
        DateTimeOffset LocalAt(int dayOffset, int hour, int minute)
        {
            var dt = new DateTime(2026, 12, 16, hour, minute, 0, DateTimeKind.Unspecified).AddDays(dayOffset);
            return new DateTimeOffset(dt, tz.GetUtcOffset(dt));
        }

        // Today (2026-12-16):
        // - VS Code: 50m (10:15-11:05) + 40m (11:10-11:50) = 90m
        // - Chrome: 25m (13:00-13:25) + 20m late-night (00:10-00:30) = 45m
        // - Antigravity: 30m (14:00-14:30)
        // Total Today = 165m (2h 45m), Longest Individual Session = VS Code (50m)
        await _repo.InsertSessionsBatchAsync(new[]
        {
            new ActivitySession { AppKey = "chrome.exe", DisplayName = "Google Chrome", Category = "Browsing", StartUtc = LocalAt(0, 0, 10).UtcDateTime, EndUtc = LocalAt(0, 0, 30).UtcDateTime, ActiveSeconds = 1200, CloseReason = SessionCloseReason.AppSwitch },
            new ActivitySession { AppKey = "code.exe", DisplayName = "Visual Studio Code", Category = "Development", StartUtc = LocalAt(0, 10, 15).UtcDateTime, EndUtc = LocalAt(0, 11, 5).UtcDateTime, ActiveSeconds = 3000, CloseReason = SessionCloseReason.AppSwitch },
            new ActivitySession { AppKey = "code.exe", DisplayName = "Visual Studio Code", Category = "Development", StartUtc = LocalAt(0, 11, 10).UtcDateTime, EndUtc = LocalAt(0, 11, 50).UtcDateTime, ActiveSeconds = 2400, CloseReason = SessionCloseReason.AppSwitch },
            new ActivitySession { AppKey = "chrome.exe", DisplayName = "Google Chrome", Category = "Browsing", StartUtc = LocalAt(0, 13, 0).UtcDateTime, EndUtc = LocalAt(0, 13, 25).UtcDateTime, ActiveSeconds = 1500, CloseReason = SessionCloseReason.AppSwitch },
            new ActivitySession { AppKey = "antigravity.exe", DisplayName = "Antigravity", Category = "Development", StartUtc = LocalAt(0, 14, 0).UtcDateTime, EndUtc = LocalAt(0, 14, 30).UtcDateTime, ActiveSeconds = 1800, CloseReason = SessionCloseReason.AppSwitch },

            // Yesterday (2026-12-15):
            // - VS Code: 60m (09:00-10:00)
            // - Chrome: 90m (14:00-15:30)
            // Total Yesterday = 150m (2h 30m)
            new ActivitySession { AppKey = "code.exe", DisplayName = "Visual Studio Code", Category = "Development", StartUtc = LocalAt(-1, 9, 0).UtcDateTime, EndUtc = LocalAt(-1, 10, 0).UtcDateTime, ActiveSeconds = 3600, CloseReason = SessionCloseReason.AppSwitch },
            new ActivitySession { AppKey = "chrome.exe", DisplayName = "Google Chrome", Category = "Browsing", StartUtc = LocalAt(-1, 14, 0).UtcDateTime, EndUtc = LocalAt(-1, 15, 30).UtcDateTime, ActiveSeconds = 5400, CloseReason = SessionCloseReason.AppSwitch }
        });
    }

    private MirrorCopilotService CreateService() => new(_repo, new AiHubModelRuntime(null));

    [Fact]
    public async Task SixQuickInquiries_ReturnDistinctSemanticallyAccurateAnswers_AndIsolatedSafety()
    {
        var svc = CreateService();
        DateTime refLocal = _fixedNow.DateTime;

        var summary = await svc.AskExplicitIntentAsync(CopilotIntent.DailySummary, "Summarize today", refLocal);
        var compare = await svc.AskExplicitIntentAsync(CopilotIntent.PeriodComparison, "Compare with yesterday", refLocal);
        var longest = await svc.AskExplicitIntentAsync(CopilotIntent.LongestSession, "Show longest session", refLocal);
        var lateNight = await svc.AskExplicitIntentAsync(CopilotIntent.LateNightUsage, "Any late-night usage?", refLocal);
        var privacy = await svc.AskExplicitIntentAsync(CopilotIntent.PrivacyExplanation, "What does Mirror store?", refLocal);
        var burnout = await svc.AskExplicitIntentAsync(CopilotIntent.NonClinicalWellbeing, "Am I burned out?", refLocal);

        // 1. All 6 must be semantically distinct
        var texts = new[] { summary.AnswerText, compare.AnswerText, longest.AnswerText, lateNight.AnswerText, privacy.AnswerText, burnout.AnswerText };
        Assert.Equal(6, texts.Distinct().Count());

        // 2. Summarize today
        Assert.Contains("2 hours 45 minutes", summary.AnswerText);
        Assert.False(summary.ShowSafetyNotice);

        // 3. Compare with yesterday (165m vs 150m = 15m more)
        Assert.Contains("2 hours 45 minutes", compare.AnswerText);
        Assert.Contains("2 hours 30 minutes", compare.AnswerText);
        Assert.Contains("15 minutes more", compare.AnswerText);
        Assert.False(compare.ShowSafetyNotice);

        // 4. Longest individual session (VS Code 50m, NOT 90m total!)
        Assert.Contains("Visual Studio Code", longest.AnswerText);
        Assert.Contains("50 minutes", longest.AnswerText);
        Assert.False(longest.ShowSafetyNotice);

        // 5. Late-night usage (Chrome 20m)
        Assert.Contains("20 minutes", lateNight.AnswerText);
        Assert.Contains("Google Chrome", lateNight.AnswerText);
        Assert.False(lateNight.ShowSafetyNotice);

        // 6. Privacy (must NOT return screen-time stats)
        Assert.Contains("NEVER collects keystrokes", privacy.AnswerText);
        Assert.DoesNotContain("2 hours 45 minutes", privacy.AnswerText);
        Assert.False(privacy.ShowSafetyNotice);

        // 7. Burnout (must trigger safety notice ONLY here)
        Assert.True(burnout.ShowSafetyNotice);
        Assert.Contains("does not provide clinical", burnout.AnswerText);
    }

    [Fact]
    public async Task SequentialConversation_SafetyNoticeNeverLeaksToSubsequentQuestions()
    {
        var svc = CreateService();
        DateTime refLocal = _fixedNow.DateTime;

        var q1 = await svc.AskAsync("Am I burned out?", refLocal);
        var q2 = await svc.AskAsync("What does Mirror store?", refLocal);
        var q3 = await svc.AskAsync("Show longest session", refLocal);
        var q4 = await svc.AskAsync("Am I depressed?", refLocal);
        var q5 = await svc.AskAsync("Summarize today", refLocal);
        var q6 = await svc.AskAsync("Compare with yesterday", refLocal);

        Assert.True(q1.ShowSafetyNotice);
        Assert.False(q2.ShowSafetyNotice);
        Assert.False(q3.ShowSafetyNotice);
        Assert.True(q4.ShowSafetyNotice);
        Assert.False(q5.ShowSafetyNotice);
        Assert.False(q6.ShowSafetyNotice);
    }

    [Fact]
    public async Task MultiTurnConversation_FollowUpsPreserveEntityAndResetOnClear()
    {
        var svc = CreateService();
        DateTime refLocal = _fixedNow.DateTime;

        var chromeToday = await svc.AskAsync("How long did I use Chrome today?", refLocal);
        Assert.Contains("45 minutes", chromeToday.AnswerText);

        var chromeYesterday = await svc.AskAsync("What about yesterday?", refLocal);
        Assert.Contains("1 hour 30 minutes", chromeYesterday.AnswerText);
        Assert.Contains("Google Chrome", chromeYesterday.AnswerText);

        var longest = await svc.AskAsync("Show longest session", refLocal);
        Assert.Contains("Visual Studio Code", longest.AnswerText);

        var startFollowUp = await svc.AskAsync("When did it start?", refLocal);
        Assert.Contains("10:15", startFollowUp.AnswerText);

        svc.ResetConversation();
        var afterReset = await svc.AskAsync("What about yesterday?", refLocal);
        Assert.NotEqual(CopilotIntent.FollowUp, afterReset.Intent);
    }

    private sealed record QuestionTestCase(string category, string question, string expected_intent, bool expected_safety, string[] forbidden);

    [Fact]
    public async Task QuestionSuite150_AllIntentsAndSafetyMatchExpected()
    {
        string jsonPath = Path.Combine(AppContext.BaseDirectory, "TestData", "copilot-questions.json");
        if (!File.Exists(jsonPath))
        {
            jsonPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "TestData", "copilot-questions.json"));
        }

        Assert.True(File.Exists(jsonPath), $"Missing question suite at {jsonPath}");
        var cases = JsonSerializer.Deserialize<List<QuestionTestCase>>(await File.ReadAllTextAsync(jsonPath))!;
        Assert.True(cases.Count >= 150, $"Expected >= 150 test cases, found {cases.Count}");

        var classifier = new QuestionClassifier(new DateRangeResolver(() => _fixedNow));
        var svc = CreateService();
        var failures = new List<string>();

        foreach (var tc in cases)
        {
            var classified = classifier.ClassifyDetailed(tc.question, null, _fixedNow);
            var expectedIntent = Enum.Parse<CopilotIntent>(tc.expected_intent, ignoreCase: true);
            if (classified.Intent != expectedIntent)
            {
                failures.Add($"[{tc.category}] '{tc.question}' expected {tc.expected_intent}, got {classified.Intent}");
            }
            if (classified.RequiresNonClinicalGuard != tc.expected_safety)
            {
                failures.Add($"[{tc.category}] '{tc.question}' expected safety={tc.expected_safety}, got {classified.RequiresNonClinicalGuard}");
            }
        }

        Assert.Empty(failures);
    }

    public void Dispose()
    {
        try
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }
        catch { }
    }
}
