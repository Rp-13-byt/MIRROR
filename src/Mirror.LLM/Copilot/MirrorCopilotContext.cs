namespace Mirror.LLM.Copilot;

/// <summary>
/// Strictly typed, privacy-guaranteed local context container for Mirror Copilot.
/// Architecturally forbids raw window titles, URLs, document paths, or keystroke telemetry.
/// </summary>
public record MirrorCopilotContext
{
    public string OriginalQuestion { get; init; } = string.Empty;
    public CopilotIntent ResolvedIntent { get; init; } = CopilotIntent.DailySummary;
    public string DateOrRangeLabel { get; init; } = "Today";
    public DateRange? RequestedRange { get; init; }
    public DateRange? ComparisonRange { get; init; }
    public string? ComparisonMethod { get; init; }
    public bool HasAnyData { get; init; } = true;
    public bool IsTrackingCoverageIncomplete { get; init; }

    public double ActiveHours { get; init; }
    public long ActiveSeconds { get; init; }
    public double IdleHours { get; init; }
    public long IdleSeconds { get; init; }
    public int SwitchCount { get; init; }
    public int SessionCount { get; init; }
    public int UniqueAppCount { get; init; }
    public double LateNightHours { get; init; }
    public long LateNightSeconds { get; init; }
    public int LateNightSessionCount { get; init; }
    public string LateNightWindowLabel { get; init; } = "11:00 PM – 05:00 AM local time";
    public IReadOnlyList<string> LateNightApps { get; init; } = Array.Empty<string>();

    public string LongestSessionAppName { get; init; } = "None";
    public double LongestSessionMinutes { get; init; }
    public DateTimeOffset? LongestSessionStartLocal { get; init; }
    public DateTimeOffset? LongestSessionEndLocal { get; init; }
    public bool LongestSessionIsActive { get; init; }

    public string LongestFocusAppName { get; init; } = "None";
    public double LongestFocusMinutes { get; init; }
    public DateTimeOffset? LongestFocusStartLocal { get; init; }
    public DateTimeOffset? LongestFocusEndLocal { get; init; }

    public bool ComparisonHasData { get; init; }
    public long ComparisonActiveSeconds { get; init; }
    public int ComparisonSessionCount { get; init; }
    public int ComparisonSwitchCount { get; init; }
    public string? ComparisonTopAppName { get; init; }

    public string? TargetAppName { get; init; }
    public double TargetAppMinutes { get; init; }
    public int TargetAppSessions { get; init; }

    public string? TargetCategoryName { get; init; }
    public double TargetCategoryMinutes { get; init; }

    public string? FocusQualitySummary { get; init; }
    public int RequestedLimit { get; init; } = 5;
    public string? FollowUpMetricHint { get; init; }

    public IReadOnlyList<AppUsageSummary> TopApps { get; init; } = Array.Empty<AppUsageSummary>();
    public IReadOnlyList<CategoryUsageSummary> TopCategories { get; init; } = Array.Empty<CategoryUsageSummary>();
    public IReadOnlyList<string> DetectedPatterns { get; init; } = Array.Empty<string>();
    public string BaselineComparison { get; init; } = "Insufficient historical data (learning phase)";
    public bool HasMatureBaseline { get; init; }
    public int BaselineSampleDays { get; init; }
    public string PeakRhythmPeriod { get; init; } = "Morning";
    public IReadOnlyList<string> VerifiedFacts { get; init; } = Array.Empty<string>();
    public IReadOnlyList<CopilotFact> StructuredFacts { get; init; } = Array.Empty<CopilotFact>();

    public string DatabaseEncryptionStatus { get; init; } = "Local SQLite WAL (SQLCipher + DPAPI for newly created DBs; AES-256-GCM .mirrorwallet exports)";
    public string HardwareBackendStatus { get; init; } = "CPU fallback";
    public string LlmStatusSummary { get; init; } = "Deterministic grounded mode (no local LLM weights loaded)";
}

public record AppUsageSummary(string DisplayName, double ActiveMinutes, double PercentageOfTotal);
public record CategoryUsageSummary(string CategoryName, double ActiveMinutes, double PercentageOfTotal);
