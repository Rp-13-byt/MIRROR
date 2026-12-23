using System.Text;

namespace Mirror.LLM.Copilot;

public static class CopilotPromptBuilder
{
    public const string SystemPrompt =
        "You are Mirror Copilot, a privacy-first, on-device digital activity assistant running on Qualcomm Snapdragon Windows PC.\n" +
        "RULES:\n" +
        "1. All data is processed 100% locally on this device. Zero cloud, zero network requests, zero telemetry.\n" +
        "2. Only reference facts explicitly provided inside <LOCAL_FACTS>. Never invent or hallucinate metrics, applications, or durations.\n" +
        "3. Maintain a neutral, objective, and supportive tone.\n" +
        "4. STRICT ANTI-CLINICAL POLICY: Never diagnose or speculate on clinical or psychiatric states (such as burnout, depression, ADHD, anxiety, addiction, or mental fatigue). If asked, state that Mirror provides only objective behavioral observations.\n" +
        "5. Keep responses concise (2 to 4 sentences or bullet points).\n" +
        "6. Do not judge or moralize activities as 'wasted time' or 'bad habits'.";

    public static string BuildPrompt(string userQuery, MirrorCopilotContext context)
    {
        var sb = new StringBuilder();
        sb.AppendLine(SystemPrompt);
        sb.AppendLine();
        sb.AppendLine($"Resolved Intent: {context.ResolvedIntent}");
        sb.AppendLine("<LOCAL_FACTS>");
        sb.AppendLine($"Date/Range: {context.DateOrRangeLabel}");
        if (context.StructuredFacts.Count > 0)
        {
            foreach (var fact in context.StructuredFacts)
            {
                string val = fact.NumericValue.HasValue
                    ? $"{fact.NumericValue.Value} {fact.Unit}".Trim()
                    : (fact.TextValue ?? string.Empty);
                string entity = string.IsNullOrEmpty(fact.Entity) ? string.Empty : $" ({fact.Entity})";
                sb.AppendLine($"[{fact.FactId}] {fact.MetricType}{entity}: {val}");
            }
        }
        else
        {
            sb.AppendLine($"Active Screen Time: {context.ActiveHours:F1} hours");
            sb.AppendLine($"Application Switches: {context.SwitchCount}");
            sb.AppendLine($"Session Count: {context.SessionCount}");
        }
        sb.AppendLine("</LOCAL_FACTS>");
        sb.AppendLine();
        sb.AppendLine("<USER_QUERY>");
        sb.AppendLine(userQuery.Trim());
        sb.AppendLine("</USER_QUERY>");
        sb.AppendLine();
        sb.Append("ASSISTANT RESPONSE:");

        return sb.ToString();
    }

    public static string BuildQwenChatPrompt(string userQuery, MirrorCopilotContext context)
    {
        string basePrompt = BuildPrompt(userQuery, context);
        int userIdx = basePrompt.IndexOf("<USER_QUERY>", StringComparison.Ordinal);
        string sysPart = userIdx > 0 ? basePrompt[..userIdx].TrimEnd() : basePrompt;
        return $"<|im_start|>system\n{sysPart}\n<|im_end|>\n<|im_start|>user\n{userQuery.Trim()}\n<|im_end|>\n<|im_start|>assistant\n";
    }
}
