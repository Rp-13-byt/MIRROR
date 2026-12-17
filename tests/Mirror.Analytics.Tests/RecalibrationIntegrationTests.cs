using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Mirror.Analytics;
using Mirror.Core.Domain;
using Mirror.Core.Models;
using Xunit;

namespace Mirror.Analytics.Tests;

public class RecalibrationIntegrationTests
{
    [Fact]
    public async Task PatternDetector_AppliesRecalibratedThresholds_AndIsolatesCategories()
    {
        var repo = new BaselineAnalyzerTests.MockRepo(new List<DailyMetrics>());
        var recalibrator = new ThresholdRecalibrator(repo);
        var detector = new PatternDetector();
        var settings = new UserSettings { HighSwitchThreshold = 10, HighSwitchWindowMinutes = 10, HighSwitchMinApps = 2, RapidReopenThreshold = 4 };

        var evalTime = new DateTime(2026, 12, 16, 14, 0, 0, DateTimeKind.Utc);
        var switches = new List<AppSwitchEvent>();
        for (int i = 0; i < 10; i++)
        {
            switches.Add(new AppSwitchEvent
            {
                FromAppKey = i % 2 == 0 ? "code.exe" : "msedge.exe",
                ToAppKey = i % 2 == 0 ? "msedge.exe" : "code.exe",
                TimestampUtc = evalTime.AddMinutes(-5).AddSeconds(i * 10)
            });
        }

        // Before recalibration: 10 switches triggers HighSwitchingBurst
        var before = detector.EvaluateRules(Array.Empty<ActivitySession>(), switches, settings, null, evalTime, await repo.GetRecalibratedThresholdsAsync());
        Assert.Contains(before, p => p.PatternType == BehavioralPatternType.HighSwitchingBurst);

        // User clicks "This isn't accurate" -> +15% bump: ceil(10 * 1.15) = 12
        double newThreshold = await recalibrator.RecalibrateThresholdAsync(BehavioralPatternType.HighSwitchingBurst, "Normal workflow", 1);
        Assert.Equal(12, newThreshold);

        // After recalibration: 10 switches no longer triggers HighSwitchingBurst
        var activeThresholds = await repo.GetRecalibratedThresholdsAsync();
        var after = detector.EvaluateRules(Array.Empty<ActivitySession>(), switches, settings, null, evalTime, activeThresholds);
        Assert.DoesNotContain(after, p => p.PatternType == BehavioralPatternType.HighSwitchingBurst);

        // RapidReopen threshold must remain isolated at default 4
        var thresholds = await recalibrator.GetActiveThresholdsAsync();
        Assert.Equal(4, thresholds[ThresholdRecalibrator.GetThresholdKey(BehavioralPatternType.RapidReopenPattern)]);
    }
}
