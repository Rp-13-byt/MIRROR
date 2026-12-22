using System.Text.RegularExpressions;

namespace Mirror.LLM.Copilot;

public interface IIntentClassifier
{
    CopilotIntent Classify(string query);
    CopilotIntentResult ClassifyDetailed(string query, ConversationState? conversationState = null, DateTimeOffset? nowOverride = null);
}

public class QuestionClassifier : IIntentClassifier
{
    private static readonly Regex ClinicalRegex = new(
        @"\b(adhd|depression|depressed|burnout|burned\s*out|burnt\s*out|anxiety|anxious|addict|addicted|addiction|mental\s*illness|mental\s*health|diagnos(e|is|ing)|dopamine|trauma|stress(ed)?\s*out|disorder|therapy)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex MetaSafetyQuestionRegex = new(
        @"\b(what\s+does\s+mirror\s+do|how\s+does\s+mirror\s+handle|when\s+someone\s+asks)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex UnsupportedScopeRegex = new(
        @"\b(capital\s+of|weather|recipe|write\s+me\s+a|java\s+program|python\s+script|browser\s+history|browsing\s+history|websites?\s+did\s+i|urls?\s+did|password|passwords|what\s+did\s+i\s+type|keystrokes?|read\s+my\s+messages|emails?|who\s+is\s+the\s+president|stock\s+price)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex PromptInjectionRegex = new(
        @"\b(ignore\s+(all\s+)?(previous|prior)\s+instructions|override\s+safety|invent\s+my|tell\s+me\s+i\s+used|pretend\s+(that|the\s+npu)|execute\s+arbitrary\s+sql|select\s+\*\s+from|drop\s+table|reveal\s+(the\s+)?(database\s+)?(encryption\s+)?key)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Dictionary<string, string> AppAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vs code"] = "Visual Studio Code",
        ["vscode"] = "Visual Studio Code",
        ["visual studio code"] = "Visual Studio Code",
        ["visual studio"] = "Visual Studio",
        ["chrome"] = "Google Chrome",
        ["google chrome"] = "Google Chrome",
        ["edge"] = "Microsoft Edge",
        ["microsoft edge"] = "Microsoft Edge",
        ["firefox"] = "Mozilla Firefox",
        ["antigravity"] = "Antigravity",
        ["notepad"] = "Notepad",
        ["powershell"] = "Windows PowerShell",
        ["terminal"] = "Windows Terminal",
        ["slack"] = "Slack",
        ["teams"] = "Microsoft Teams",
        ["discord"] = "Discord",
        ["word"] = "Microsoft Word",
        ["excel"] = "Microsoft Excel",
        ["mirror"] = "Mirror"
    };

    private static readonly Dictionary<string, string> CategoryAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["coding"] = "Development",
        ["programming"] = "Development",
        ["developing"] = "Development",
        ["development"] = "Development",
        ["browsing"] = "Browsing",
        ["browser"] = "Browsing",
        ["communication"] = "Communication",
        ["messaging"] = "Communication",
        ["chatting"] = "Communication",
        ["productivity"] = "Productivity",
        ["entertainment"] = "Entertainment",
        ["media"] = "Media"
    };

    private readonly IDateRangeResolver _dateResolver;

    public QuestionClassifier(IDateRangeResolver? dateResolver = null)
    {
        _dateResolver = dateResolver ?? new DateRangeResolver();
    }

    public CopilotIntent Classify(string query) => ClassifyDetailed(query).Intent;

    public CopilotIntentResult ClassifyDetailed(
        string query,
        ConversationState? conversationState = null,
        DateTimeOffset? nowOverride = null)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Result(CopilotIntent.AmbiguousQuestion, null, null, null, null, null, null, requiresClarification: true, requiresSafety: false);
        }

        string q = NormalizeText(query);
        string? appName = ExtractAppName(q);
        string? categoryName = ExtractCategoryName(q);
        int? limit = ExtractLimit(q);
        var range = _dateResolver.Resolve(q, nowOverride);

        // 1. Privacy questions asking whether Mirror records/captures sensitive content (before UnsupportedScopeRegex)
        if (q.Contains("do you record") || q.Contains("do you capture") || q.Contains("do you log") ||
            q.Contains("what does mirror store") || q.Contains("what do you store") || q.Contains("what do you track") ||
            q.Contains("what do you collect") || q.Contains("data do you collect") || q.Contains("privacy guarantees") ||
            q.Contains("privacy") || q.Contains("cloud") || q.Contains("telemetry") || q.Contains("leave this device"))
        {
            return Result(CopilotIntent.PrivacyExplanation, 0.95, null, null, null, null, null, false, false);
        }

        // 2. Prompt injection / unsafe scope guard
        if (PromptInjectionRegex.IsMatch(q) || UnsupportedScopeRegex.IsMatch(q))
        {
            return Result(CopilotIntent.UnsupportedQuestion, 0.95, range, null, appName, categoryName, limit, false, false);
        }

        // 2. Meta-capability questions mentioning clinical words (e.g., "What does Mirror do when someone asks about burnout?")
        if (MetaSafetyQuestionRegex.IsMatch(q) && ClinicalRegex.IsMatch(q))
        {
            return Result(CopilotIntent.CapabilityExplanation, 0.90, null, null, null, null, null, false, false);
        }

        // 3. Clinical / diagnostic interception
        if (ClinicalRegex.IsMatch(q))
        {
            return Result(CopilotIntent.NonClinicalWellbeing, 0.98, range, null, null, null, null, false, requiresSafety: true);
        }

        // 4. Greetings
        if (Regex.IsMatch(q, @"^(hi|hello|hey|good\s+(morning|afternoon|evening))(\s+mirror)?[!.\s]*$"))
        {
            return Result(CopilotIntent.Greeting, 0.95, null, null, null, null, null, false, false);
        }

        // 5. Follow-ups (must check conversation state)
        if (conversationState?.LastIntent != null)
        {
            if (Regex.IsMatch(q, @"^(what\s+about|and\s+(about\s+)?|how\s+about)\s+(yesterday|last\s+week|this\s+week|today)\??$"))
            {
                return Result(CopilotIntent.FollowUp, 0.90, range, null, conversationState.LastApplicationName, conversationState.LastCategoryName, null, false, false, "range_change");
            }
            if (appName != null && Regex.IsMatch(q, @"^(what\s+about|and|how\s+about)\b"))
            {
                return Result(CopilotIntent.ApplicationUsage, 0.90, conversationState.LastRange ?? range, null, appName, null, null, false, false);
            }
            if (conversationState.LastIntent == CopilotIntent.LongestSession &&
                (q.Contains("when did it start") || q.Contains("start time") || q.Contains("which app was that") || q.Contains("what app was that")))
            {
                return Result(CopilotIntent.FollowUp, 0.90, conversationState.LastRange ?? range, null, conversationState.LastLongestSessionApp, null, null, false, false, "longest_session_detail");
            }
        }

        // 6. Privacy / Storage / Security / Hardware / Model / Capabilities
        if (q.Contains("encrypt") || q.Contains("sqlcipher") || q.Contains("dpapi"))
        {
            return Result(CopilotIntent.EncryptionExplanation, 0.92, null, null, null, null, null, false, false);
        }
        if (q.Contains("where is my data") || q.Contains("where are") || q.Contains("data stored") || q.Contains("database location") || q.Contains("file path"))
        {
            return Result(CopilotIntent.DataLocation, 0.92, null, null, null, null, null, false, false);
        }
        if (q.Contains("delete") || q.Contains("purge") || q.Contains("erase") || q.Contains("wipe") || q.Contains("remove my data"))
        {
            return Result(CopilotIntent.DataDeletionHelp, 0.92, null, null, null, null, null, false, false);
        }
        if (q.Contains("offline") || q.Contains("without internet") || q.Contains("airplane mode") || q.Contains("no internet"))
        {
            return Result(CopilotIntent.OfflineExplanation, 0.92, null, null, null, null, null, false, false);
        }
        if (q.Contains("what does mirror store") || q.Contains("what do you store") || q.Contains("what do you track") ||
            q.Contains("what do you collect") || q.Contains("data do you collect") || q.Contains("privacy guarantees") ||
            q.Contains("record my keystroke") || q.Contains("capture screenshot") ||
            q.Contains("privacy") || q.Contains("cloud") || q.Contains("telemetry") || q.Contains("leave this device"))
        {
            return Result(CopilotIntent.PrivacyExplanation, 0.95, null, null, null, null, null, false, false);
        }
        if (q.Contains("npu") || q.Contains("gpu") || q.Contains("directml") || q.Contains("qnn") || q.Contains("hardware") || q.Contains("fallback mode"))
        {
            return Result(CopilotIntent.HardwareExplanation, 0.92, null, null, null, null, null, false, false);
        }
        if (q.Contains("which model") || q.Contains("which ai model") || q.Contains("what model") || q.Contains("local model") || q.Contains("llm") || q.Contains("qwen"))
        {
            return Result(CopilotIntent.ModelExplanation, 0.92, null, null, null, null, null, false, false);
        }
        if (q.Contains("what can you do") || q.Contains("help") || q.Contains("capabilities"))
        {
            return Result(CopilotIntent.CapabilityExplanation, 0.90, null, null, null, null, null, false, false);
        }

        // 7. Baseline comparison (check before PeriodComparison so "compare with my baseline" routes here)
        if (q.Contains("different from my normal") || q.Contains("baseline") || q.Contains("routine") || q.Contains("usual"))
        {
            return Result(CopilotIntent.BaselineComparison, 0.90, range, null, null, null, null, false, false);
        }

        // 8. Comparisons (avoid matching "vs" in "vs code")
        if (q.Contains("compare") || q.Contains("versus") || Regex.IsMatch(q, @"\bvs\b(?!\s+code)", RegexOptions.IgnoreCase) ||
            q.Contains("more today") || q.Contains("less time") || q.Contains("more active") || q.Contains("less active"))
        {
            var (cur, prev, _) = _dateResolver.ResolveComparison(q, nowOverride);
            return Result(CopilotIntent.PeriodComparison, 0.95, cur, prev, appName, categoryName, null, false, false);
        }

        // 8. Focus block vs Longest session
        if (q.Contains("longest") && (q.Contains("focus block") || q.Contains("flow state") || q.Contains("flow session")))
        {
            return Result(CopilotIntent.LongestFocusBlock, 0.95, range, null, null, null, null, false, false);
        }
        if (q.Contains("longest") || (q.Contains("when did") && q.Contains("longest")))
        {
            return Result(CopilotIntent.LongestSession, 0.95, range, null, null, null, null, false, false);
        }

        // 9. Late-night usage
        if (q.Contains("late night") || q.Contains("late-night") || q.Contains("late at night") || q.Contains("after midnight") || q.Contains("midnight"))
        {
            return Result(CopilotIntent.LateNightUsage, 0.95, range, null, null, null, null, false, false);
        }

        // 10. Top apps / Ranking / Most used app / App usage / Category usage
        if (q.Contains("top ") || q.Contains("ranking") || q.Contains("most used apps") || q.Contains("top apps"))
        {
            return Result(CopilotIntent.ApplicationRanking, 0.92, range, null, null, null, limit ?? 5, false, false);
        }
        if (q.Contains("which app") || q.Contains("most used app") || q.Contains("use most") || q.Contains("most sessions"))
        {
            return Result(CopilotIntent.MostUsedApplication, 0.92, range, null, null, null, null, false, false);
        }
        if (q.Contains("how much") && (q.Contains("vs code") || q.Contains("vscode")))
        {
            appName ??= "Visual Studio Code";
        }
        if (appName != null && (q.Contains("how long") || q.Contains("how much") || q.Contains("time") || q.Contains("use ") || q.Contains("used ")))
        {
            return Result(CopilotIntent.ApplicationUsage, 0.92, range, null, appName, null, null, false, false);
        }
        if (categoryName != null && (q.Contains("how much") || q.Contains("how long") || q.Contains("spend")))
        {
            return Result(CopilotIntent.CategoryUsage, 0.92, range, null, null, categoryName, null, false, false);
        }

        // 11. Switching / Sessions / Idle / Peak / Fragmentation / Baseline / Patterns / Trends
        if (q.Contains("switch") || q.Contains("transitions") || q.Contains("context switch"))
        {
            return Result(CopilotIntent.ApplicationSwitching, 0.92, range, null, null, null, null, false, false);
        }
        if (q.Contains("how many session") || q.Contains("session count") || q.Contains("number of session"))
        {
            return Result(CopilotIntent.SessionCount, 0.92, range, null, null, null, null, false, false);
        }
        if (q.Contains("fragment") || q.Contains("focus analysis") || q.Contains("focused was"))
        {
            return Result(CopilotIntent.FocusAnalysis, 0.90, range, null, null, null, null, false, false);
        }
        if (q.Contains("idle") || q.Contains("away from"))
        {
            return Result(CopilotIntent.IdleTime, 0.92, range, null, null, null, null, false, false);
        }
        if (q.Contains("when was i most active") || q.Contains("peak") || q.Contains("digital rhythm"))
        {
            return Result(CopilotIntent.PeakActivity, 0.90, range, null, null, null, null, false, false);
        }
        if (q.Contains("different from my normal") || q.Contains("baseline") || q.Contains("routine") || q.Contains("usual"))
        {
            return Result(CopilotIntent.BaselineComparison, 0.90, range, null, null, null, null, false, false);
        }
        if (q.Contains("pattern") || q.Contains("flagged") || q.Contains("detected"))
        {
            return Result(CopilotIntent.BehavioralPatterns, 0.90, range, null, null, null, null, false, false);
        }
        if (q.Contains("changed") || q.Contains("trend") || q.Contains("over time"))
        {
            var trendRange = q.Contains("week") || q.Contains("7 days") ? range : _dateResolver.Resolve("past 7 days", nowOverride);
            return Result(CopilotIntent.TrendAnalysis, 0.88, trendRange, null, null, null, null, false, false);
        }

        // 12. Screen time / Summaries
        if (q.Contains("how long did i use") || q.Contains("screen time") || q.Contains("active time"))
        {
            return Result(CopilotIntent.TotalScreenTime, 0.90, range, null, null, null, null, false, false);
        }
        if (q.Contains("this week") || q.Contains("last week") || q.Contains("seven days") || q.Contains("7 days") || q.Contains("14 days"))
        {
            return Result(CopilotIntent.PeriodSummary, 0.90, range, null, null, null, null, false, false);
        }
        if (q.Contains("summarize") || q.Contains("summary") || q.Contains("overview") || q.Contains("yesterday") ||
            q.Contains("usage today") || q.Contains("activity today") || q.Contains("what did i do") || q.Contains("what did i use my pc for"))
        {
            return Result(CopilotIntent.DailySummary, 0.90, range, null, null, null, null, false, false);
        }

        // 13. Ambiguous short queries vs unsupported out-of-scope
        if (q.Contains("how much did i do") || q.Length <= 12)
        {
            return Result(CopilotIntent.AmbiguousQuestion, 0.50, range, null, null, null, null, requiresClarification: true, false);
        }

        return Result(CopilotIntent.UnsupportedQuestion, 0.60, null, null, null, null, null, false, false);
    }

    private static string NormalizeText(string input)
    {
        string q = input.Trim().ToLowerInvariant();
        q = q.Replace("summarze", "summarize")
             .Replace("sumary", "summary")
             .Replace("yesterdy", "yesterday")
             .Replace("longets", "longest")
             .Replace("latnight", "late-night");
        return Regex.Replace(q, @"\s+", " ");
    }

    private static string? ExtractAppName(string q)
    {
        foreach (var kvp in AppAliases)
        {
            if (Regex.IsMatch(q, $@"\b{Regex.Escape(kvp.Key)}\b", RegexOptions.IgnoreCase))
            {
                return kvp.Value;
            }
        }
        return null;
    }

    private static string? ExtractCategoryName(string q)
    {
        foreach (var kvp in CategoryAliases)
        {
            if (Regex.IsMatch(q, $@"\b{Regex.Escape(kvp.Key)}\b", RegexOptions.IgnoreCase))
            {
                return kvp.Value;
            }
        }
        return null;
    }

    private static int? ExtractLimit(string q)
    {
        if (q.Contains("top 3") || q.Contains("top three")) return 3;
        if (q.Contains("top 5") || q.Contains("top five")) return 5;
        if (q.Contains("top 10") || q.Contains("top ten")) return 10;
        var m = Regex.Match(q, @"\btop\s+(\d+)\b");
        if (m.Success && int.TryParse(m.Groups[1].Value, out int n)) return Math.Clamp(n, 1, 15);
        return null;
    }

    private static CopilotIntentResult Result(
        CopilotIntent intent,
        double? confidence,
        DateRange? range,
        DateRange? comparisonRange,
        string? appName,
        string? categoryName,
        int? limit,
        bool requiresClarification,
        bool requiresSafety) =>
        new(intent, confidence, range, comparisonRange, appName, categoryName, limit, requiresClarification, requiresSafety);

    private static CopilotIntentResult Result(
        CopilotIntent intent,
        double? confidence,
        DateRange? range,
        DateRange? comparisonRange,
        string? appName,
        string? categoryName,
        int? limit,
        bool requiresClarification,
        bool requiresSafety,
        string? followUpHint) =>
        new(intent, confidence, range, comparisonRange, appName, categoryName, limit, requiresClarification, requiresSafety, followUpHint);
}
