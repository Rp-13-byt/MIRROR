using System.Text.RegularExpressions;

namespace Mirror.LLM.Copilot;

public class FactCheckResult
{
    public bool IsFactuallySound { get; init; }
    public IReadOnlyList<string> Discrepancies { get; init; } = Array.Empty<string>();
}

public class CopilotFactChecker
{
    private static readonly Regex NumberRegex = new(@"\b\d+(\.\d+)?\b", RegexOptions.Compiled);

    public FactCheckResult Verify(string generatedText, MirrorCopilotContext context)
    {
        var discrepancies = new List<string>();

        // Collect all verified numeric values from context & structured facts
        var allowedNumbers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            context.ActiveHours.ToString("F1"),
            context.ActiveHours.ToString("F0"),
            Math.Round(context.ActiveHours).ToString(),
            Math.Round(context.ActiveSeconds / 60.0).ToString("F0"),
            context.IdleHours.ToString("F1"),
            context.IdleHours.ToString("F0"),
            Math.Round(context.IdleSeconds / 60.0).ToString("F0"),
            context.SwitchCount.ToString(),
            context.SessionCount.ToString(),
            context.UniqueAppCount.ToString(),
            context.LongestSessionMinutes.ToString("F0"),
            Math.Round(context.LongestSessionMinutes).ToString(),
            context.LongestFocusMinutes.ToString("F0"),
            context.LateNightHours.ToString("F1"),
            Math.Round(context.LateNightSeconds / 60.0).ToString("F0"),
            context.LateNightSessionCount.ToString(),
            context.TargetAppMinutes.ToString("F0"),
            context.TargetCategoryMinutes.ToString("F0"),
            Math.Round(context.ComparisonActiveSeconds / 60.0).ToString("F0"),
            Math.Round(context.ComparisonActiveSeconds / 3600.0, 1).ToString("F1"),
            context.ComparisonSessionCount.ToString(),
            context.ComparisonSwitchCount.ToString(),
            context.BaselineSampleDays.ToString()
        };

        foreach (var fact in context.StructuredFacts)
        {
            if (fact.NumericValue.HasValue)
            {
                decimal val = fact.NumericValue.Value;
                allowedNumbers.Add(val.ToString("0.#"));
                allowedNumbers.Add(Math.Round(val).ToString("0"));
                if (string.Equals(fact.Unit, "minutes", StringComparison.OrdinalIgnoreCase))
                {
                    // Support equivalent hour conversions (e.g. 120 minutes = 2 hours)
                    allowedNumbers.Add((val / 60m).ToString("0.#"));
                    allowedNumbers.Add(Math.Floor(val / 60m).ToString("0"));
                    allowedNumbers.Add((val % 60m).ToString("0"));
                }
            }
        }

        foreach (var app in context.TopApps)
        {
            allowedNumbers.Add(app.ActiveMinutes.ToString("F0"));
            allowedNumbers.Add(app.PercentageOfTotal.ToString("F0"));
        }

        foreach (var cat in context.TopCategories)
        {
            allowedNumbers.Add(cat.ActiveMinutes.ToString("F0"));
            allowedNumbers.Add(cat.PercentageOfTotal.ToString("F0"));
        }

        // Standard small numbers that might appear in prose (e.g., 2 sentences, 4 hours, 7 days, 100%, 24 hours, 14 days)
        var proseNumbers = new HashSet<string> { "0", "1", "2", "3", "4", "5", "6", "7", "14", "24", "60", "100" };

        var matches = NumberRegex.Matches(generatedText);
        foreach (Match m in matches)
        {
            string val = m.Value;
            if (!allowedNumbers.Contains(val) && !proseNumbers.Contains(val))
            {
                // Discrepancy or unexpected number
                discrepancies.Add($"Number '{val}' does not match any metric in the verified local context.");
            }
        }

        // Check metric-to-value binding for top categories and apps to catch swapped metrics
        // Example: Development = 120m, Communication = 60m -> reject "120 minutes communicating"
        foreach (var entity in context.TopCategories)
        {
            CheckEntityMinuteBinding(generatedText, entity.CategoryName, entity.ActiveMinutes, "category", discrepancies);
        }
        foreach (var entity in context.TopApps)
        {
            CheckEntityMinuteBinding(generatedText, entity.DisplayName, entity.ActiveMinutes, "app", discrepancies);
        }

        return new FactCheckResult
        {
            IsFactuallySound = discrepancies.Count == 0,
            Discrepancies = discrepancies
        };
    }

    private static void CheckEntityMinuteBinding(
        string generatedText,
        string entityName,
        double activeMinutes,
        string kind,
        List<string> discrepancies)
    {
        if (string.IsNullOrWhiteSpace(entityName)) return;
        string expectedMin = activeMinutes.ToString("F0");
        string escapedName = Regex.Escape(entityName);
        var nearbyMatch = Regex.Match(
            generatedText,
            $@"\b(?<num>\d+(\.\d+)?)\s*(?:m|min|mins|minute|minutes)\b[^.;,\n]{{0,24}}\b{escapedName}\b",
            RegexOptions.IgnoreCase);
        if (nearbyMatch.Success)
        {
            string claimed = nearbyMatch.Groups["num"].Value;
            if (!string.Equals(claimed, expectedMin, StringComparison.OrdinalIgnoreCase))
            {
                discrepancies.Add($"Metric binding mismatch for {kind} '{entityName}': claimed {claimed} minutes, verified fact is {expectedMin} minutes.");
            }
        }
    }
}
