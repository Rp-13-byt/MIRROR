namespace Mirror.LLM.Copilot;

public enum CopilotIntent
{
    DailySummary,
    PeriodSummary,
    PeriodComparison,
    LongestSession,
    LongestFocusBlock,
    TotalScreenTime,
    ApplicationUsage,
    MostUsedApplication,
    ApplicationRanking,
    CategoryUsage,
    ApplicationSwitching,
    SessionCount,
    FocusAnalysis,
    IdleTime,
    LateNightUsage,
    PeakActivity,
    BehavioralPatterns,
    BaselineComparison,
    TrendAnalysis,
    PrivacyExplanation,
    DataLocation,
    EncryptionExplanation,
    DataDeletionHelp,
    OfflineExplanation,
    HardwareExplanation,
    ModelExplanation,
    CapabilityExplanation,
    NonClinicalWellbeing,
    ClinicalInterception = NonClinicalWellbeing,
    Greeting,
    FollowUp,
    UnsupportedQuestion,
    AmbiguousQuestion
}

public enum GenerationMode
{
    LocalLlmCpu,
    LocalLlmGpu,
    LocalLlmNpu,
    DeterministicGrounded,
    DeterministicFallback,
    PolicyRefusal,
    UnsupportedOrClarification
}

public sealed record DateRange(
    DateTimeOffset StartInclusiveLocal,
    DateTimeOffset EndExclusiveLocal,
    string Label,
    bool IsIncomplete = false)
{
    public DateTime StartUtc => StartInclusiveLocal.UtcDateTime;
    public DateTime EndUtc => EndExclusiveLocal.UtcDateTime;
}

public sealed record CopilotIntentResult(
    CopilotIntent Intent,
    double? Confidence,
    DateRange? RequestedRange,
    DateRange? ComparisonRange,
    string? ApplicationName,
    string? CategoryName,
    int? RequestedLimit,
    bool RequiresClarification,
    bool RequiresNonClinicalGuard,
    string? FollowUpMetricHint = null);

public sealed record CopilotFact(
    string FactId,
    string MetricType,
    string? Entity,
    decimal? NumericValue,
    string? Unit,
    string? TextValue,
    DateTimeOffset? StartTime,
    DateTimeOffset? EndTime,
    string Source);

public sealed class ConversationState
{
    public CopilotIntent? LastIntent { get; set; }
    public DateRange? LastRange { get; set; }
    public DateRange? LastComparisonRange { get; set; }
    public string? LastApplicationName { get; set; }
    public string? LastCategoryName { get; set; }
    public string? LastLongestSessionApp { get; set; }
    public DateTimeOffset? LastLongestSessionStart { get; set; }
    public DateTimeOffset? LastLongestSessionEnd { get; set; }
    public double? LastLongestSessionMinutes { get; set; }
    public int TurnCount { get; set; }

    public void Reset()
    {
        LastIntent = null;
        LastRange = null;
        LastComparisonRange = null;
        LastApplicationName = null;
        LastCategoryName = null;
        LastLongestSessionApp = null;
        LastLongestSessionStart = null;
        LastLongestSessionEnd = null;
        LastLongestSessionMinutes = null;
        TurnCount = 0;
    }
}

public sealed record LocalModelStatusInfo(
    bool IsInstalled,
    string StatusLabel,
    string? ModelName,
    string? ModelFormat,
    string? ModelDirectory,
    long? ModelSizeBytes,
    string RuntimeName,
    string ExecutionDevice,
    string? LastError);
