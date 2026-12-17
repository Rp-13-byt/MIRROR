using Mirror.Analytics;
using Mirror.Core.Interfaces;
using Mirror.Core.Models;

namespace Mirror.LLM.Copilot;

public interface ILocalQueryPlanner
{
    Task<MirrorCopilotContext> PlanAndFetchAsync(
        CopilotIntentResult intentResult,
        string originalQuestion,
        ConversationState? conversationState = null,
        CancellationToken ct = default);

    Task<MirrorCopilotContext> PlanAndFetchAsync(
        CopilotIntent intent,
        DateTime referenceTimeLocal,
        CancellationToken ct = default);
}

public class LocalQueryPlanner : ILocalQueryPlanner
{
    private readonly IMirrorRepository _repository;
    private readonly DigitalRhythmService _rhythmService;
    private readonly SessionStructureClassifier _structureClassifier;
    private readonly IDateRangeResolver _dateResolver;
    private readonly Func<(string HardwareStatus, string LlmStatus, string DbEncryptionStatus)>? _runtimeInfoProvider;

    public LocalQueryPlanner(
        IMirrorRepository repository,
        IDateRangeResolver? dateResolver = null,
        Func<(string HardwareStatus, string LlmStatus, string DbEncryptionStatus)>? runtimeInfoProvider = null)
    {
        _repository = repository;
        _rhythmService = new DigitalRhythmService();
        _structureClassifier = new SessionStructureClassifier();
        _dateResolver = dateResolver ?? new DateRangeResolver();
        _runtimeInfoProvider = runtimeInfoProvider;
    }

    public Task<MirrorCopilotContext> PlanAndFetchAsync(
        CopilotIntent intent,
        DateTime referenceTimeLocal,
        CancellationToken ct = default)
    {
        var refOffset = new DateTimeOffset(referenceTimeLocal);
        var range = intent == CopilotIntent.TrendAnalysis
            ? _dateResolver.Resolve("past 7 days", refOffset)
            : _dateResolver.Resolve("today", refOffset);

        DateRange? compRange = null;
        if (intent == CopilotIntent.PeriodComparison)
        {
            var (cur, prev, _) = _dateResolver.ResolveComparison("compare with yesterday", refOffset);
            range = cur;
            compRange = prev;
        }

        var intentResult = new CopilotIntentResult(intent, 1.0, range, compRange, null, null, 5, false, intent == CopilotIntent.NonClinicalWellbeing);
        return PlanAndFetchAsync(intentResult, string.Empty, null, ct);
    }

    public async Task<MirrorCopilotContext> PlanAndFetchAsync(
        CopilotIntentResult intentResult,
        string originalQuestion,
        ConversationState? conversationState = null,
        CancellationToken ct = default)
    {
        var (hwStatus, llmStatus, dbStatus) = _runtimeInfoProvider != null
            ? _runtimeInfoProvider()
            : ("CPU execution provider", "Deterministic grounded mode", "Local SQLite WAL (SQLCipher + DPAPI for newly created DBs; AES-256-GCM .mirrorwallet exports)");

        var intent = intentResult.Intent;

        // 1. Privacy / Hardware / Model / Greeting / Unsupported / Capability intents do NOT query activity tables
        if (IsNonActivityIntent(intent))
        {
            var capFacts = BuildNonActivityFacts(intent, hwStatus, llmStatus, dbStatus);
            return new MirrorCopilotContext
            {
                OriginalQuestion = originalQuestion,
                ResolvedIntent = intent,
                DateOrRangeLabel = "Local System",
                StructuredFacts = capFacts,
                VerifiedFacts = capFacts.Select(f => $"{f.MetricType}: {f.TextValue ?? f.NumericValue?.ToString()}").ToList(),
                DatabaseEncryptionStatus = dbStatus,
                HardwareBackendStatus = hwStatus,
                LlmStatusSummary = llmStatus
            };
        }

        // 2. Follow-up resolution
        var effectiveIntent = intent;
        var range = intentResult.RequestedRange ?? conversationState?.LastRange ?? _dateResolver.Resolve("today");
        if (intent == CopilotIntent.FollowUp && conversationState != null)
        {
            if (intentResult.FollowUpMetricHint == "longest_session_detail")
            {
                effectiveIntent = CopilotIntent.LongestSession;
            }
            else if (conversationState.LastIntent.HasValue)
            {
                effectiveIntent = conversationState.LastIntent.Value;
            }
        }

        // 3. Fetch primary period
        var sessions = await _repository.GetSessionsAsync(range.StartUtc, range.EndUtc, ct);
        var idles = await _repository.GetIdlePeriodsAsync(range.StartUtc, range.EndUtc, ct);
        var switches = await _repository.GetRecentSwitchesAsync(DateTime.UtcNow - range.StartUtc + TimeSpan.FromMinutes(1), ct);
        var periodSwitches = switches.Where(sw => sw.TimestampUtc >= range.StartUtc && sw.TimestampUtc < range.EndUtc).ToList();
        var patterns = await _repository.GetPatternEventsAsync(range.StartUtc, range.EndUtc, ct);
        var flows = await _repository.GetFlowStateSessionsAsync(range.StartUtc, range.EndUtc, ct);
        var baselines = await _repository.GetAllAdaptiveBaselinesAsync(14, ct);

        long activeSeconds = sessions.Sum(s => (long)s.ActiveSeconds);
        long idleSeconds = idles.Sum(i => (long)i.DurationSeconds);
        int switchCount = periodSwitches.Count;
        int sessionCount = sessions.Count;
        int uniqueApps = sessions.Select(s => s.AppKey).Distinct(StringComparer.OrdinalIgnoreCase).Count();

        var topApps = sessions
            .GroupBy(s => s.DisplayName)
            .Select(g => new AppUsageSummary(
                g.Key,
                Math.Round(g.Sum(x => x.ActiveSeconds) / 60.0, 1),
                activeSeconds > 0 ? Math.Round((double)g.Sum(x => x.ActiveSeconds) / activeSeconds * 100.0, 1) : 0.0))
            .OrderByDescending(a => a.ActiveMinutes)
            .Take(Math.Max(5, intentResult.RequestedLimit ?? 5))
            .ToList();

        var topCategories = sessions
            .GroupBy(s => s.Category)
            .Select(g => new CategoryUsageSummary(
                g.Key,
                Math.Round(g.Sum(x => x.ActiveSeconds) / 60.0, 1),
                activeSeconds > 0 ? Math.Round((double)g.Sum(x => x.ActiveSeconds) / activeSeconds * 100.0, 1) : 0.0))
            .OrderByDescending(c => c.ActiveMinutes)
            .Take(6)
            .ToList();

        // Longest individual session
        var longestSession = sessions.OrderByDescending(s => s.ActiveSeconds).FirstOrDefault();
        string longestAppName = longestSession?.DisplayName ?? "None";
        double longestMinutes = longestSession != null ? Math.Round(longestSession.ActiveSeconds / 60.0, 1) : 0.0;
        DateTimeOffset? longestStart = longestSession != null ? new DateTimeOffset(longestSession.StartUtc.ToUniversalTime(), TimeSpan.Zero).ToLocalTime() : null;
        DateTimeOffset? longestEnd = longestSession != null ? new DateTimeOffset(longestSession.EndUtc.ToUniversalTime(), TimeSpan.Zero).ToLocalTime() : null;

        // Longest focus block (FlowStateSession)
        var longestFlow = flows.OrderByDescending(f => f.DurationSeconds).FirstOrDefault();
        string longestFocusApp = longestFlow?.DisplayName ?? "None";
        double longestFocusMin = longestFlow != null ? Math.Round(longestFlow.DurationSeconds / 60.0, 1) : 0.0;
        DateTimeOffset? focusStart = longestFlow != null ? new DateTimeOffset(longestFlow.StartUtc.ToUniversalTime(), TimeSpan.Zero).ToLocalTime() : null;
        DateTimeOffset? focusEnd = longestFlow != null ? new DateTimeOffset(longestFlow.EndUtc.ToUniversalTime(), TimeSpan.Zero).ToLocalTime() : null;

        // Late-night usage (23:00 - 05:00 local time)
        var lateNightSessions = sessions
            .Where(s =>
            {
                int h = s.StartUtc.ToLocalTime().Hour;
                return h >= 23 || h < 5;
            })
            .ToList();
        long lateNightSeconds = lateNightSessions.Sum(s => (long)s.ActiveSeconds);
        var lateNightApps = lateNightSessions
            .GroupBy(s => s.DisplayName)
            .OrderByDescending(g => g.Sum(x => x.ActiveSeconds))
            .Select(g => g.Key)
            .Take(3)
            .ToList();

        // Digital rhythm peak
        var rhythmReport = _rhythmService.AnalyzeRhythm(range.StartInclusiveLocal.Date, sessions, periodSwitches, baselines);
        string peakPeriod = rhythmReport.PeakPeriod.ToString();

        // Focus / fragmentation analysis
        string? focusSummary = null;
        if (sessions.Count > 0)
        {
            var block = _structureClassifier.ClassifyBlock(range.StartUtc, range.EndUtc, sessions, periodSwitches, idles);
            focusSummary = $"{block.ClassificationLabel}: {block.Description}";
        }

        // Baseline maturity
        var activeBaseline = baselines.FirstOrDefault(b => b.MetricKey == "daily_active_seconds");
        bool hasMatureBaseline = activeBaseline != null && !activeBaseline.IsLearningPhase && activeBaseline.StdDev > 0;
        int baselineSampleDays = activeBaseline?.SampleCount ?? 0;
        string baselineSummary = hasMatureBaseline && activeBaseline != null
            ? FormatBaselineDelta(activeSeconds, activeBaseline)
            : $"Baseline learning in progress ({baselineSampleDays} of 7 required days recorded)";

        // Comparison period (if requested)
        DateRange? compRange = intentResult.ComparisonRange;
        string? compMethod = null;
        bool compHasData = false;
        long compActiveSec = 0;
        int compSessionCount = 0;
        int compSwitchCount = 0;
        string? compTopApp = null;

        if (effectiveIntent == CopilotIntent.PeriodComparison || effectiveIntent == CopilotIntent.TrendAnalysis)
        {
            var (cur, prev, method) = _dateResolver.ResolveComparison(originalQuestion);
            compRange ??= prev;
            compMethod = method;
            var compSessions = await _repository.GetSessionsAsync(compRange.StartUtc, compRange.EndUtc, ct);
            var compSwitches = switches.Where(sw => sw.TimestampUtc >= compRange.StartUtc && sw.TimestampUtc < compRange.EndUtc).ToList();
            compHasData = compSessions.Count > 0;
            compActiveSec = compSessions.Sum(s => (long)s.ActiveSeconds);
            compSessionCount = compSessions.Count;
            compSwitchCount = compSwitches.Count;
            compTopApp = compSessions
                .GroupBy(s => s.DisplayName)
                .OrderByDescending(g => g.Sum(x => x.ActiveSeconds))
                .FirstOrDefault()?.Key;
        }

        // Target app or category
        double targetAppMinutes = 0;
        int targetAppSessions = 0;
        if (!string.IsNullOrWhiteSpace(intentResult.ApplicationName))
        {
            var matched = sessions.Where(s =>
                s.DisplayName.Contains(intentResult.ApplicationName, StringComparison.OrdinalIgnoreCase) ||
                s.AppKey.Contains(intentResult.ApplicationName, StringComparison.OrdinalIgnoreCase)).ToList();
            targetAppMinutes = Math.Round(matched.Sum(s => s.ActiveSeconds) / 60.0, 1);
            targetAppSessions = matched.Count;
        }

        double targetCategoryMinutes = 0;
        if (!string.IsNullOrWhiteSpace(intentResult.CategoryName))
        {
            var matchedCat = sessions.Where(s =>
                string.Equals(s.Category, intentResult.CategoryName, StringComparison.OrdinalIgnoreCase)).ToList();
            targetCategoryMinutes = Math.Round(matchedCat.Sum(s => s.ActiveSeconds) / 60.0, 1);
        }

        var structuredFacts = BuildStructuredFacts(
            effectiveIntent, range, activeSeconds, idleSeconds, sessionCount, switchCount, uniqueApps,
            longestAppName, longestMinutes, longestStart, longestEnd,
            longestFocusApp, longestFocusMin,
            lateNightSeconds, lateNightSessions.Count, lateNightApps,
            compRange, compHasData, compActiveSec, compSessionCount, compSwitchCount,
            intentResult.ApplicationName, targetAppMinutes, targetAppSessions,
            intentResult.CategoryName, targetCategoryMinutes,
            topApps, peakPeriod, baselineSummary);

        return new MirrorCopilotContext
        {
            OriginalQuestion = originalQuestion,
            ResolvedIntent = effectiveIntent,
            DateOrRangeLabel = range.Label,
            RequestedRange = range,
            ComparisonRange = compRange,
            ComparisonMethod = compMethod,
            HasAnyData = sessions.Count > 0 || idles.Count > 0,
            IsTrackingCoverageIncomplete = range.IsIncomplete,
            ActiveHours = Math.Round(activeSeconds / 3600.0, 1),
            ActiveSeconds = activeSeconds,
            IdleHours = Math.Round(idleSeconds / 3600.0, 1),
            IdleSeconds = idleSeconds,
            SwitchCount = switchCount,
            SessionCount = sessionCount,
            UniqueAppCount = uniqueApps,
            LateNightHours = Math.Round(lateNightSeconds / 3600.0, 1),
            LateNightSeconds = lateNightSeconds,
            LateNightSessionCount = lateNightSessions.Count,
            LateNightApps = lateNightApps,
            LongestSessionAppName = longestAppName,
            LongestSessionMinutes = longestMinutes,
            LongestSessionStartLocal = longestStart,
            LongestSessionEndLocal = longestEnd,
            LongestFocusAppName = longestFocusApp,
            LongestFocusMinutes = longestFocusMin,
            LongestFocusStartLocal = focusStart,
            LongestFocusEndLocal = focusEnd,
            ComparisonHasData = compHasData,
            ComparisonActiveSeconds = compActiveSec,
            ComparisonSessionCount = compSessionCount,
            ComparisonSwitchCount = compSwitchCount,
            ComparisonTopAppName = compTopApp,
            TargetAppName = intentResult.ApplicationName,
            TargetAppMinutes = targetAppMinutes,
            TargetAppSessions = targetAppSessions,
            TargetCategoryName = intentResult.CategoryName,
            TargetCategoryMinutes = targetCategoryMinutes,
            FocusQualitySummary = focusSummary,
            RequestedLimit = intentResult.RequestedLimit ?? 5,
            FollowUpMetricHint = intentResult.FollowUpMetricHint,
            TopApps = topApps,
            TopCategories = topCategories,
            DetectedPatterns = patterns.Select(p => p.PatternType.ToString()).Distinct().ToList(),
            BaselineComparison = baselineSummary,
            HasMatureBaseline = hasMatureBaseline,
            BaselineSampleDays = baselineSampleDays,
            PeakRhythmPeriod = peakPeriod,
            VerifiedFacts = structuredFacts.Select(f => f.TextValue ?? $"{f.MetricType}: {f.NumericValue} {f.Unit}".Trim()).ToList(),
            StructuredFacts = structuredFacts,
            DatabaseEncryptionStatus = dbStatus,
            HardwareBackendStatus = hwStatus,
            LlmStatusSummary = llmStatus
        };
    }

    private static bool IsNonActivityIntent(CopilotIntent intent) => intent is
        CopilotIntent.PrivacyExplanation or
        CopilotIntent.DataLocation or
        CopilotIntent.EncryptionExplanation or
        CopilotIntent.DataDeletionHelp or
        CopilotIntent.OfflineExplanation or
        CopilotIntent.HardwareExplanation or
        CopilotIntent.ModelExplanation or
        CopilotIntent.CapabilityExplanation or
        CopilotIntent.Greeting or
        CopilotIntent.UnsupportedQuestion or
        CopilotIntent.AmbiguousQuestion;

    private static string FormatBaselineDelta(long activeSeconds, AdaptiveBaseline baseline)
    {
        double z = (activeSeconds - baseline.MedianValue) / baseline.StdDev;
        if (z >= 1.5) return $"+{z:F1}σ above your 14-day median ({baseline.MedianValue / 3600.0:F1}h)";
        if (z <= -1.5) return $"{z:F1}σ below your 14-day median ({baseline.MedianValue / 3600.0:F1}h)";
        return $"Within normal 14-day baseline range (median {baseline.MedianValue / 3600.0:F1}h)";
    }

    private static IReadOnlyList<CopilotFact> BuildNonActivityFacts(
        CopilotIntent intent,
        string hwStatus,
        string llmStatus,
        string dbStatus)
    {
        var list = new List<CopilotFact>();
        if (intent is CopilotIntent.HardwareExplanation or CopilotIntent.ModelExplanation)
        {
            list.Add(new CopilotFact("H1", "ActiveInferenceBackend", null, null, null, hwStatus, null, null, "InferenceBackendManager"));
            list.Add(new CopilotFact("H2", "LocalLlmStatus", null, null, null, llmStatus, null, null, "IAiHubModelRuntime"));
        }
        else
        {
            list.Add(new CopilotFact("P1", "CollectedMetadata", null, null, null, "Sanitized process names, categories, session timestamps, active/idle durations, app switches, behavioral patterns", null, null, "Win32Api & DatabaseMigrator"));
            list.Add(new CopilotFact("P2", "NeverCollected", null, null, null, "Keystrokes, screenshots, clipboard contents, window titles, URLs, document contents", null, null, "PrivacyEnforcementGate"));
            list.Add(new CopilotFact("P3", "StorageAndEncryption", null, null, null, dbStatus, null, null, "SqliteConnectionFactory & AesGcmEncryptor"));
            list.Add(new CopilotFact("P4", "NetworkPolicy", null, 0, "sockets", "Zero runtime network requests or cloud telemetry", null, null, "NetworkPolicy"));
        }
        return list;
    }

    private static IReadOnlyList<CopilotFact> BuildStructuredFacts(
        CopilotIntent intent,
        DateRange range,
        long activeSeconds,
        long idleSeconds,
        int sessionCount,
        int switchCount,
        int uniqueApps,
        string longestAppName,
        double longestMinutes,
        DateTimeOffset? longestStart,
        DateTimeOffset? longestEnd,
        string longestFocusApp,
        double longestFocusMin,
        long lateNightSeconds,
        int lateNightSessions,
        IReadOnlyList<string> lateNightApps,
        DateRange? compRange,
        bool compHasData,
        long compActiveSec,
        int compSessions,
        int compSwitches,
        string? targetApp,
        double targetAppMinutes,
        int targetAppSessions,
        string? targetCategory,
        double targetCategoryMinutes,
        IReadOnlyList<AppUsageSummary> topApps,
        string peakPeriod,
        string baselineSummary)
    {
        var facts = new List<CopilotFact>();

        switch (intent)
        {
            case CopilotIntent.LongestSession:
                facts.Add(new CopilotFact("F1", "LongestSessionApplication", longestAppName, null, null, longestAppName, longestStart, longestEnd, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("F2", "LongestSessionDuration", longestAppName, (decimal)longestMinutes, "minutes", null, longestStart, longestEnd, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("F3", "DateRange", null, null, null, range.Label, range.StartInclusiveLocal, range.EndExclusiveLocal, "DateRangeResolver"));
                break;

            case CopilotIntent.LongestFocusBlock:
                facts.Add(new CopilotFact("F1", "LongestFocusApplication", longestFocusApp, null, null, longestFocusApp, null, null, "MirrorRepository.GetFlowStateSessionsAsync"));
                facts.Add(new CopilotFact("F2", "LongestFocusDuration", longestFocusApp, (decimal)longestFocusMin, "minutes", null, null, null, "MirrorRepository.GetFlowStateSessionsAsync"));
                break;

            case CopilotIntent.PeriodComparison:
                facts.Add(new CopilotFact("C1", "CurrentPeriodActiveMinutes", range.Label, Math.Round((decimal)activeSeconds / 60m, 1), "minutes", null, range.StartInclusiveLocal, range.EndExclusiveLocal, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("C2", "PreviousPeriodActiveMinutes", compRange?.Label ?? "Yesterday", compHasData ? Math.Round((decimal)compActiveSec / 60m, 1) : 0m, "minutes", compHasData ? null : "No recorded data", compRange?.StartInclusiveLocal, compRange?.EndExclusiveLocal, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("C3", "CurrentPeriodSessions", range.Label, sessionCount, "sessions", null, null, null, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("C4", "PreviousPeriodSessions", compRange?.Label ?? "Yesterday", compSessions, "sessions", null, null, null, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("C5", "CurrentPeriodSwitches", range.Label, switchCount, "switches", null, null, null, "MirrorRepository.GetRecentSwitchesAsync"));
                facts.Add(new CopilotFact("C6", "PreviousPeriodSwitches", compRange?.Label ?? "Yesterday", compSwitches, "switches", null, null, null, "MirrorRepository.GetRecentSwitchesAsync"));
                break;

            case CopilotIntent.LateNightUsage:
                facts.Add(new CopilotFact("L1", "LateNightActiveMinutes", null, Math.Round((decimal)lateNightSeconds / 60m, 1), "minutes", null, null, null, "MirrorRepository.GetSessionsAsync (23:00-05:00 local)"));
                facts.Add(new CopilotFact("L2", "LateNightSessionCount", null, lateNightSessions, "sessions", null, null, null, "MirrorRepository.GetSessionsAsync"));
                if (lateNightApps.Count > 0)
                    facts.Add(new CopilotFact("L3", "LateNightApps", null, null, null, string.Join(", ", lateNightApps), null, null, "MirrorRepository.GetSessionsAsync"));
                break;

            case CopilotIntent.ApplicationUsage:
                facts.Add(new CopilotFact("A1", "ApplicationUsageMinutes", targetApp, (decimal)targetAppMinutes, "minutes", targetApp, range.StartInclusiveLocal, range.EndExclusiveLocal, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("A2", "ApplicationSessionCount", targetApp, targetAppSessions, "sessions", null, null, null, "MirrorRepository.GetSessionsAsync"));
                break;

            case CopilotIntent.CategoryUsage:
                facts.Add(new CopilotFact("CAT1", "CategoryUsageMinutes", targetCategory, (decimal)targetCategoryMinutes, "minutes", targetCategory, range.StartInclusiveLocal, range.EndExclusiveLocal, "MirrorRepository.GetSessionsAsync"));
                break;

            default:
                facts.Add(new CopilotFact("D1", "ActiveMinutes", range.Label, Math.Round((decimal)activeSeconds / 60m, 1), "minutes", null, range.StartInclusiveLocal, range.EndExclusiveLocal, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("D2", "IdleMinutes", range.Label, Math.Round((decimal)idleSeconds / 60m, 1), "minutes", null, null, null, "MirrorRepository.GetIdlePeriodsAsync"));
                facts.Add(new CopilotFact("D3", "SessionCount", range.Label, sessionCount, "sessions", null, null, null, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("D4", "SwitchCount", range.Label, switchCount, "switches", null, null, null, "MirrorRepository.GetRecentSwitchesAsync"));
                facts.Add(new CopilotFact("D5", "UniqueApps", range.Label, uniqueApps, "apps", null, null, null, "MirrorRepository.GetSessionsAsync"));
                facts.Add(new CopilotFact("D6", "PeakPeriod", range.Label, null, null, peakPeriod, null, null, "DigitalRhythmService"));
                facts.Add(new CopilotFact("D7", "BaselineStatus", range.Label, null, null, baselineSummary, null, null, "AdaptiveBaselineService"));
                if (topApps.Count > 0)
                    facts.Add(new CopilotFact("D8", "TopApplication", topApps[0].DisplayName, (decimal)topApps[0].ActiveMinutes, "minutes", topApps[0].DisplayName, null, null, "MirrorRepository.GetSessionsAsync"));
                break;
        }

        return facts;
    }
}
