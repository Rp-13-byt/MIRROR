using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Mirror.Core.Domain;
using Mirror.Core.Interfaces;
using Mirror.Core.Models;
using Mirror.Tracking;
using Xunit;

namespace Mirror.Tracking.Tests;

public class TrackingStateMachineTests
{
    private sealed class FakeMonitor : IForegroundWindowMonitor
    {
        public bool IsRunning { get; private set; }
        public event EventHandler<ForegroundWindowInfo>? ForegroundChanged;
        public void Start() => IsRunning = true;
        public void Stop() => IsRunning = false;
        public void Emit(string processName, DateTime utc) => ForegroundChanged?.Invoke(this, new ForegroundWindowInfo(1, 100, processName, utc));
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeIdleDetector : IIdleDetector
    {
        public bool Idle { get; set; }
        public TimeSpan GetIdleDuration() => Idle ? TimeSpan.FromMinutes(5) : TimeSpan.Zero;
        public bool IsIdle(TimeSpan threshold) => Idle;
    }

    private sealed class StubRepo : IMirrorRepository
    {
        public List<ActivitySession> Sessions { get; } = new();
        public List<IdlePeriod> Idles { get; } = new();
        public Task InsertSessionAsync(ActivitySession s, CancellationToken ct = default) { Sessions.Add(s); return Task.CompletedTask; }
        public Task InsertIdlePeriodAsync(IdlePeriod i, CancellationToken ct = default) { Idles.Add(i); return Task.CompletedTask; }
        public Task InsertSessionsBatchAsync(IEnumerable<ActivitySession> s, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<ActivitySession>> GetSessionsAsync(DateTime s, DateTime e, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ActivitySession>>(Sessions);
        public Task<IReadOnlyList<ActivitySession>> GetRecentSessionsAsync(TimeSpan l, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<ActivitySession>>(Sessions);
        public Task<IReadOnlyList<IdlePeriod>> GetIdlePeriodsAsync(DateTime s, DateTime e, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<IdlePeriod>>(Idles);
        public Task InsertAppSwitchAsync(AppSwitchEvent sw, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<AppSwitchEvent>> GetRecentSwitchesAsync(TimeSpan l, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AppSwitchEvent>>(Array.Empty<AppSwitchEvent>());
        public Task InsertPatternEventAsync(PatternEvent p, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<PatternEvent>> GetPatternEventsAsync(DateTime s, DateTime e, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PatternEvent>>(Array.Empty<PatternEvent>());
        public Task UpsertDailyMetricsAsync(DailyMetrics m, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<DailyMetrics>> GetDailyMetricsRangeAsync(string s, string e, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<DailyMetrics>>(Array.Empty<DailyMetrics>());
        public Task<UserSettings> LoadSettingsAsync(CancellationToken ct = default) => Task.FromResult(new UserSettings());
        public Task SaveSettingsAsync(UserSettings s, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyDictionary<string, string>> GetCategoryOverridesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
        public Task SaveCategoryOverrideAsync(string a, string c, CancellationToken ct = default) => Task.CompletedTask;
        public Task<long> PruneOlderThanAsync(DateTime t, CancellationToken ct = default) => Task.FromResult(0L);
        public Task<long> DeleteActivityRangeAsync(DateTimeOffset s, DateTimeOffset e, CancellationToken ct = default) => Task.FromResult(0L);
        public Task PurgeAllDataAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task<long> GetDatabaseSizeBytesAsync(CancellationToken ct = default) => Task.FromResult(0L);
        public Task InsertFlowStateSessionAsync(FlowStateSession f, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<FlowStateSession>> GetFlowStateSessionsAsync(DateTime s, DateTime e, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<FlowStateSession>>(Array.Empty<FlowStateSession>());
        public Task UpsertAdaptiveBaselineAsync(AdaptiveBaseline b, CancellationToken ct = default) => Task.CompletedTask;
        public Task<AdaptiveBaseline?> GetAdaptiveBaselineAsync(string k, int w, CancellationToken ct = default) => Task.FromResult<AdaptiveBaseline?>(null);
        public Task<IReadOnlyList<AdaptiveBaseline>> GetAllAdaptiveBaselinesAsync(int w, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<AdaptiveBaseline>>(Array.Empty<AdaptiveBaseline>());
        public Task InsertPatternFeedbackAsync(PatternFeedback f, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<PatternFeedback>> GetPatternFeedbackAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PatternFeedback>>(Array.Empty<PatternFeedback>());
        public Task UpsertRecalibratedThresholdAsync(string k, double v, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyDictionary<string, double>> GetRecalibratedThresholdsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyDictionary<string, double>>(new Dictionary<string, double>());
        public Task ResetRecalibratedThresholdsAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task InsertFocusSessionAsync(FocusSession f, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyList<FocusSession>> GetFocusSessionsAsync(DateTime s, DateTime e, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<FocusSession>>(Array.Empty<FocusSession>());
        public Task<IReadOnlyList<UserContext>> GetUserContextsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<UserContext>>(Array.Empty<UserContext>());
        public Task<long> InsertUserContextAsync(string n, CancellationToken ct = default) => Task.FromResult(1L);
        public Task DeleteUserContextAsync(long id, CancellationToken ct = default) => Task.CompletedTask;
        public Task AssignAppContextAsync(string a, long c, CancellationToken ct = default) => Task.CompletedTask;
        public Task<long?> GetAppContextAsync(string a, CancellationToken ct = default) => Task.FromResult<long?>(null);
        public Task<IReadOnlyList<PatternPreference>> GetPatternPreferencesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PatternPreference>>(Array.Empty<PatternPreference>());
        public Task SavePatternPreferenceAsync(BehavioralPatternType p, PatternVisibility v, CancellationToken ct = default) => Task.CompletedTask;
        public Task<DataInventoryCounts> GetDataInventoryCountsAsync(CancellationToken ct = default) => Task.FromResult(new DataInventoryCounts(0, 0, 0, 0, 0, 0, 0, 0, 0, 0));
        public Task<bool> CheckDatabaseIntegrityAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task RecordHeartbeatAsync(bool c, CancellationToken ct = default) => Task.CompletedTask;
        public Task<bool> WasLastShutdownCleanAsync(CancellationToken ct = default) => Task.FromResult(true);
    }

    [Fact]
    public void TrackingCoordinator_TransitionsRunningToIdleAndBackToRunning()
    {
        var monitor = new FakeMonitor();
        var idleDetector = new FakeIdleDetector();
        var repo = new StubRepo();
        var sessionBuilder = new SessionBuilder();
        var t0 = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);
        DateTime now = t0;

        var coordinator = new TrackingCoordinator(
            monitor,
            new ApplicationIdentityResolver(),
            idleDetector,
            sessionBuilder,
            repo,
            utcNowProvider: () => now);

        coordinator.Start();
        Assert.Equal(TrackingState.Running, coordinator.CurrentState);

        monitor.Emit("code", now);
        now = now.AddMinutes(3);

        // User becomes idle
        idleDetector.Idle = true;
        coordinator.EvaluateIdleStateNow(now);
        Assert.Equal(TrackingState.Idle, coordinator.CurrentState);
        Assert.Single(repo.Sessions);

        // User resumes activity in same app
        now = now.AddMinutes(5);
        idleDetector.Idle = false;
        coordinator.EvaluateIdleStateNow(now);
        Assert.Equal(TrackingState.Running, coordinator.CurrentState);
        Assert.Single(repo.Idles);
        Assert.Equal(300, repo.Idles[0].DurationSeconds);
    }
}
