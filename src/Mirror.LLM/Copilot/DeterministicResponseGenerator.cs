using System.Text;

namespace Mirror.LLM.Copilot;

public interface IDeterministicResponseGenerator
{
    string Generate(MirrorCopilotContext context);
}

public sealed class DeterministicResponseGenerator : IDeterministicResponseGenerator
{
    public string Generate(MirrorCopilotContext context)
    {
        return context.ResolvedIntent switch
        {
            CopilotIntent.DailySummary => GenerateDailyOrPeriodSummary(context),
            CopilotIntent.PeriodSummary => GenerateDailyOrPeriodSummary(context),
            CopilotIntent.TotalScreenTime => GenerateTotalScreenTime(context),
            CopilotIntent.PeriodComparison => GenerateComparison(context),
            CopilotIntent.TrendAnalysis => GenerateTrendSummary(context),
            CopilotIntent.LongestSession => GenerateLongestSession(context),
            CopilotIntent.LongestFocusBlock => GenerateLongestFocusBlock(context),
            CopilotIntent.ApplicationUsage => GenerateAppUsage(context),
            CopilotIntent.MostUsedApplication => GenerateMostUsedApp(context),
            CopilotIntent.ApplicationRanking => GenerateAppRanking(context),
            CopilotIntent.CategoryUsage => GenerateCategoryUsage(context),
            CopilotIntent.ApplicationSwitching => GenerateSwitching(context),
            CopilotIntent.SessionCount => GenerateSessionCount(context),
            CopilotIntent.FocusAnalysis => GenerateFocusAnalysis(context),
            CopilotIntent.IdleTime => GenerateIdleTime(context),
            CopilotIntent.LateNightUsage => GenerateLateNight(context),
            CopilotIntent.PeakActivity => GeneratePeakActivity(context),
            CopilotIntent.BehavioralPatterns => GeneratePatterns(context),
            CopilotIntent.BaselineComparison => GenerateBaseline(context),
            CopilotIntent.PrivacyExplanation => GeneratePrivacyExplanation(context),
            CopilotIntent.DataLocation => GenerateDataLocation(context),
            CopilotIntent.EncryptionExplanation => GenerateEncryptionExplanation(context),
            CopilotIntent.DataDeletionHelp => GenerateDeletionHelp(context),
            CopilotIntent.OfflineExplanation => GenerateOfflineExplanation(context),
            CopilotIntent.HardwareExplanation => GenerateHardwareExplanation(context),
            CopilotIntent.ModelExplanation => GenerateModelExplanation(context),
            CopilotIntent.CapabilityExplanation => GenerateCapabilityExplanation(),
            CopilotIntent.NonClinicalWellbeing => new CopilotPolicyGuard().GenerateNonClinicalRefusal(context),
            CopilotIntent.Greeting => "Hello! I am Mirror Copilot, your offline digital activity assistant. Ask me to summarize today, compare with yesterday, find your longest session, check late-night usage, or explain how Mirror protects your privacy.",
            CopilotIntent.AmbiguousQuestion => "Could you clarify what you would like to know? For example, you can ask for today's summary, your longest session, time in a specific app, or how Mirror stores data.",
            CopilotIntent.UnsupportedQuestion => "I specialize in your locally recorded digital activity, usage patterns, and MIRROR's privacy features. I cannot answer that question using the information available to me.",
            _ => GenerateDailyOrPeriodSummary(context)
        };
    }

    public static string FormatDuration(long totalSeconds)
    {
        if (totalSeconds <= 0) return "0 minutes";
        int totalMinutes = (int)Math.Round(totalSeconds / 60.0);
        if (totalMinutes == 0) return $"{totalSeconds} seconds";
        int hours = totalMinutes / 60;
        int mins = totalMinutes % 60;
        if (hours == 0) return $"{mins} {(mins == 1 ? "minute" : "minutes")}";
        if (mins == 0) return $"{hours} {(hours == 1 ? "hour" : "hours")}";
        return $"{hours} {(hours == 1 ? "hour" : "hours")} {mins} {(mins == 1 ? "minute" : "minutes")}";
    }

    private static string GenerateDailyOrPeriodSummary(MirrorCopilotContext c)
    {
        if (!c.HasAnyData)
        {
            return $"No recorded activity was found for {c.DateOrRangeLabel}. Once you use applications with tracking active, your summary will appear here.";
        }

        string durationText = c.ActiveSeconds > 0
            ? FormatDuration(c.ActiveSeconds)
            : $"{c.ActiveHours:F1} hours";
        string topApp = c.TopApps.Count > 0
            ? $" Most active application was {c.TopApps[0].DisplayName} ({FormatDuration((long)(c.TopApps[0].ActiveMinutes * 60))})."
            : string.Empty;
        string incompleteNote = c.IsTrackingCoverageIncomplete ? " (Tracking period is still in progress.)" : string.Empty;

        return $"During {c.DateOrRangeLabel}, you recorded {durationText} of active screen time across {c.SessionCount} sessions and {c.SwitchCount} application transitions.{topApp} Peak activity occurred in the {c.PeakRhythmPeriod}. {c.BaselineComparison}.{incompleteNote}";
    }

    private static string GenerateTotalScreenTime(MirrorCopilotContext c)
    {
        if (!c.HasAnyData)
            return $"No screen time was recorded for {c.DateOrRangeLabel}.";
        return $"For {c.DateOrRangeLabel}, your total recorded active screen time is {FormatDuration(c.ActiveSeconds)} across {c.UniqueAppCount} applications.";
    }

    private static string GenerateComparison(MirrorCopilotContext c)
    {
        string curDur = FormatDuration(c.ActiveSeconds);
        if (!c.ComparisonHasData)
        {
            return $"For {c.DateOrRangeLabel}, you have recorded {curDur} of active time ({c.SessionCount} sessions, {c.SwitchCount} switches). There is no recorded activity for {c.ComparisonRange?.Label ?? "yesterday"} to calculate a comparison.";
        }

        string prevDur = FormatDuration(c.ComparisonActiveSeconds);
        long diffSec = c.ActiveSeconds - c.ComparisonActiveSeconds;
        string absDiff = FormatDuration(Math.Abs(diffSec));
        string pctPart = c.ComparisonActiveSeconds > 0
            ? $", or approximately {Math.Abs(Math.Round((double)diffSec / c.ComparisonActiveSeconds * 100.0)):F0}% {(diffSec >= 0 ? "higher" : "lower")}"
            : string.Empty;
        string direction = diffSec == 0 ? "the same as" : (diffSec > 0 ? $"{absDiff} more{pctPart} than" : $"{absDiff} less{pctPart} than");
        string incompleteNote = c.IsTrackingCoverageIncomplete ? " Note: today's tracking period is still incomplete." : string.Empty;

        return $"Today you have recorded {curDur} of active time ({c.SessionCount} sessions, {c.SwitchCount} switches), compared with {prevDur} in {c.ComparisonRange?.Label ?? "yesterday"} ({c.ComparisonSessionCount} sessions, {c.ComparisonSwitchCount} switches). That is {direction} yesterday's recorded total.{incompleteNote}";
    }

    private static string GenerateTrendSummary(MirrorCopilotContext c)
    {
        if (!c.HasAnyData)
            return $"No activity was recorded during {c.DateOrRangeLabel} to evaluate a trend.";
        return $"Over {c.DateOrRangeLabel}, you recorded {FormatDuration(c.ActiveSeconds)} of active time across {c.SessionCount} sessions and {c.SwitchCount} switches. {c.BaselineComparison}.";
    }

    private static string GenerateLongestSession(MirrorCopilotContext c)
    {
        if (!c.HasAnyData || c.LongestSessionMinutes <= 0 || c.LongestSessionAppName == "None")
            return $"No completed or active sessions were recorded for {c.DateOrRangeLabel}.";

        if (c.FollowUpMetricHint == "longest_session_detail" && c.LongestSessionStartLocal.HasValue)
        {
            return $"Your longest session in {c.LongestSessionAppName} started at {c.LongestSessionStartLocal.Value:t} and ended at {c.LongestSessionEndLocal:t} ({FormatDuration((long)(c.LongestSessionMinutes * 60))}).";
        }

        string timeWindow = c.LongestSessionStartLocal.HasValue && c.LongestSessionEndLocal.HasValue
            ? $" It started at {c.LongestSessionStartLocal.Value:t} and ended at {c.LongestSessionEndLocal.Value:t}."
            : string.Empty;

        return $"Your longest recorded session for {c.DateOrRangeLabel} was in {c.LongestSessionAppName}, lasting {FormatDuration((long)(c.LongestSessionMinutes * 60))}.{timeWindow}";
    }

    private static string GenerateLongestFocusBlock(MirrorCopilotContext c)
    {
        if (c.LongestFocusMinutes <= 0 || c.LongestFocusAppName == "None")
            return $"No qualifying deep-work flow blocks (>=60 uninterrupted minutes with zero distracting switches) were recorded for {c.DateOrRangeLabel}.";

        string window = c.LongestFocusStartLocal.HasValue && c.LongestFocusEndLocal.HasValue
            ? $" ({c.LongestFocusStartLocal.Value:t} – {c.LongestFocusEndLocal.Value:t})"
            : string.Empty;
        return $"Your longest recorded focus block for {c.DateOrRangeLabel} was in {c.LongestFocusAppName}, lasting {FormatDuration((long)(c.LongestFocusMinutes * 60))}{window}.";
    }

    private static string GenerateAppUsage(MirrorCopilotContext c)
    {
        string app = c.TargetAppName ?? "that application";
        if (c.TargetAppSessions == 0 || c.TargetAppMinutes <= 0)
            return $"No recorded activity was found for {app} during {c.DateOrRangeLabel}.";
        return $"During {c.DateOrRangeLabel}, you recorded {FormatDuration((long)(c.TargetAppMinutes * 60))} in {app} across {c.TargetAppSessions} {(c.TargetAppSessions == 1 ? "session" : "sessions")}.";
    }

    private static string GenerateMostUsedApp(MirrorCopilotContext c)
    {
        if (c.TopApps.Count == 0)
            return $"No application usage was recorded for {c.DateOrRangeLabel}.";
        var top = c.TopApps[0];
        return $"Your most used application during {c.DateOrRangeLabel} was {top.DisplayName} with {FormatDuration((long)(top.ActiveMinutes * 60))} ({top.PercentageOfTotal:F0}% of active time).";
    }

    private static string GenerateAppRanking(MirrorCopilotContext c)
    {
        if (c.TopApps.Count == 0)
            return $"No application usage was recorded for {c.DateOrRangeLabel}.";
        var sb = new StringBuilder($"Top applications for {c.DateOrRangeLabel}: ");
        var items = c.TopApps.Take(c.RequestedLimit)
            .Select((a, idx) => $"{idx + 1}. {a.DisplayName} ({FormatDuration((long)(a.ActiveMinutes * 60))}, {a.PercentageOfTotal:F0}%)");
        sb.Append(string.Join("; ", items)).Append('.');
        return sb.ToString();
    }

    private static string GenerateCategoryUsage(MirrorCopilotContext c)
    {
        string cat = c.TargetCategoryName ?? "that category";
        if (c.TargetCategoryMinutes <= 0)
            return $"No recorded time was found in the {cat} category for {c.DateOrRangeLabel}.";
        return $"During {c.DateOrRangeLabel}, you spent {FormatDuration((long)(c.TargetCategoryMinutes * 60))} in {cat} applications.";
    }

    private static string GenerateSwitching(MirrorCopilotContext c)
    {
        if (!c.HasAnyData)
            return $"No application transitions were recorded for {c.DateOrRangeLabel}.";
        return $"During {c.DateOrRangeLabel}, Mirror recorded {c.SwitchCount} application switches across {c.UniqueAppCount} distinct applications and {c.SessionCount} sessions.";
    }

    private static string GenerateSessionCount(MirrorCopilotContext c)
    {
        return $"Mirror recorded {c.SessionCount} application {(c.SessionCount == 1 ? "session" : "sessions")} during {c.DateOrRangeLabel}.";
    }

    private static string GenerateFocusAnalysis(MirrorCopilotContext c)
    {
        if (string.IsNullOrEmpty(c.FocusQualitySummary))
            return $"Not enough activity was recorded during {c.DateOrRangeLabel} to classify session structure.";
        return $"For {c.DateOrRangeLabel}, your activity structure was classified as {c.FocusQualitySummary}";
    }

    private static string GenerateIdleTime(MirrorCopilotContext c)
    {
        return $"During {c.DateOrRangeLabel}, Mirror recorded {FormatDuration(c.IdleSeconds)} of idle time alongside {FormatDuration(c.ActiveSeconds)} of active time.";
    }

    private static string GenerateLateNight(MirrorCopilotContext c)
    {
        if (c.LateNightSeconds <= 0)
            return $"No activity was recorded during your configured late-night period ({c.LateNightWindowLabel}) for {c.DateOrRangeLabel}.";

        string appsPart = c.LateNightApps.Count > 0
            ? $" Most of that activity was in {string.Join(", ", c.LateNightApps)}."
            : string.Empty;
        return $"You recorded {FormatDuration(c.LateNightSeconds)} of activity across {c.LateNightSessionCount} {(c.LateNightSessionCount == 1 ? "session" : "sessions")} during your configured late-night period ({c.LateNightWindowLabel}).{appsPart}";
    }

    private static string GeneratePeakActivity(MirrorCopilotContext c)
    {
        if (!c.HasAnyData)
            return $"No activity was recorded for {c.DateOrRangeLabel} to determine a peak period.";
        return $"During {c.DateOrRangeLabel}, your peak activity period was {c.PeakRhythmPeriod}.";
    }

    private static string GeneratePatterns(MirrorCopilotContext c)
    {
        if (c.DetectedPatterns.Count == 0)
            return $"No unusual behavioral patterns were flagged during {c.DateOrRangeLabel}.";
        return $"During {c.DateOrRangeLabel}, Mirror recorded the following observational pattern(s): {string.Join(", ", c.DetectedPatterns)}.";
    }

    private static string GenerateBaseline(MirrorCopilotContext c)
    {
        if (!c.HasMatureBaseline)
            return $"Mirror is still in its 7-day learning phase ({c.BaselineSampleDays} of 7 required days recorded), so it cannot yet determine whether {c.DateOrRangeLabel} deviates from a mature 14-day routine.";
        return $"Compared with your 14-day personal baseline, {c.DateOrRangeLabel} ({FormatDuration(c.ActiveSeconds)}) is: {c.BaselineComparison}.";
    }

    private static string GeneratePrivacyExplanation(MirrorCopilotContext c) =>
        "Mirror stores only coarse local activity metadata: sanitized process names, application categories, session start/end timestamps, active and idle durations, switch counts, derived behavioral patterns, and personalization settings.\n\n" +
        "Mirror NEVER collects keystrokes, screenshots, clipboard contents, window titles, browser URLs, or document contents. Zero data is transmitted over the network.";

    private static string GenerateDataLocation(MirrorCopilotContext c) =>
        $"Your activity database is stored locally on this PC inside your user LocalAppData folder (`%LOCALAPPDATA%\\Mirror\\mirror.db`). {c.DatabaseEncryptionStatus}.";

    private static string GenerateEncryptionExplanation(MirrorCopilotContext c) =>
        $"{c.DatabaseEncryptionStatus}. Password-protected `.mirrorwallet` exports use AES-256-GCM with PBKDF2-HMAC-SHA256 (100,000 iterations).";

    private static string GenerateDeletionHelp(MirrorCopilotContext c) =>
        "You can delete your data locally at any time from the Privacy Audit page:\n• Click 'Delete Today's Data' to remove only today's records while preserving prior days.\n• Click 'Nuclear Purge (Reset DB)' to wipe all user activity tables, compact the database (VACUUM), and checkpoint the WAL.";

    private static string GenerateOfflineExplanation(MirrorCopilotContext c) =>
        "Yes. Mirror operates 100% offline during normal runtime. Activity tracking, SQLite storage, behavioral ONNX inference, voice narration, PDF reports, and Ask Mirror all run locally without an internet connection or cloud APIs.";

    private static string GenerateHardwareExplanation(MirrorCopilotContext c) =>
        $"Behavioral pattern inference (Layer 1) is currently running on: {c.HardwareBackendStatus}. Conversational engine (Layer 2) status: {c.LlmStatusSummary}. Mirror never claims live Hexagon NPU execution unless verified on Snapdragon hardware.";

    private static string GenerateModelExplanation(MirrorCopilotContext c) =>
        $"Mirror uses a 1D-CNN behavioral ONNX model ([1, 60, 10] -> [1, 5], FP32 + static INT8 QDQ) via {c.HardwareBackendStatus}. For Ask Mirror (Layer 2), current status is: {c.LlmStatusSummary}.";

    private static string GenerateCapabilityExplanation() =>
        "I can answer questions about your locally recorded activity (daily/weekly summaries, comparisons, longest session or focus block, app/category usage, idle time, switching, late-night usage, patterns) as well as Mirror's privacy, storage, encryption, and hardware status. If asked clinical questions (like burnout or ADHD), I refuse diagnosis and share objective activity metrics instead.";
}
