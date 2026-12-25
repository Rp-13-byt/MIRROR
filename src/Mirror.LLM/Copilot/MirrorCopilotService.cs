using Mirror.Core.Interfaces;

namespace Mirror.LLM.Copilot;

public record CopilotAction(string Label, string NavigationTarget);

public record CopilotAnswer
{
    public Guid RequestId { get; init; } = Guid.NewGuid();
    public string Question { get; init; } = string.Empty;
    public string AnswerText { get; init; } = string.Empty;
    public CopilotIntent Intent { get; init; }
    public GenerationMode Mode { get; init; } = GenerationMode.DeterministicGrounded;
    public MirrorCopilotContext Context { get; init; } = null!;
    public string BackendDisplayName { get; init; } = string.Empty;
    public double LatencyMs { get; init; }
    public bool ShowSafetyNotice { get; init; }
    public string? SafetyNotice { get; init; }
    public bool WasRefusedOrRedirected { get; init; }
    public string? RejectionReason { get; init; }
    public IReadOnlyList<CopilotFact> EvidenceFacts { get; init; } = Array.Empty<CopilotFact>();
    public IReadOnlyList<CopilotAction> SuggestedActions { get; init; } = Array.Empty<CopilotAction>();
    public DateTime Timestamp { get; init; } = DateTime.Now;
}

public interface IMirrorCopilotService
{
    void ResetConversation();
    LocalModelStatusInfo GetModelStatus();
    Task<CopilotAnswer> AskAsync(string question, DateTime? referenceTimeLocal = null, CancellationToken ct = default);
    Task<CopilotAnswer> AskExplicitIntentAsync(CopilotIntent intent, string question, DateTime? referenceTimeLocal = null, CancellationToken ct = default);
}

public class MirrorCopilotService : IMirrorCopilotService
{
    private readonly QuestionClassifier _classifier;
    private readonly LocalQueryPlanner _planner;
    private readonly CopilotPolicyGuard _policyGuard;
    private readonly CopilotResponseValidator _validator;
    private readonly IAiHubModelRuntime _runtime;
    private readonly DateRangeResolver _dateResolver;
    private readonly ConversationState _conversationState = new();

    public MirrorCopilotService(
        IMirrorRepository repository,
        IAiHubModelRuntime? runtime = null,
        IInferenceBackendManager? inferenceManager = null)
    {
        _dateResolver = new DateRangeResolver();
        _classifier = new QuestionClassifier(_dateResolver);
        _runtime = runtime ?? new AiHubModelRuntime();
        _planner = new LocalQueryPlanner(
            repository,
            _dateResolver,
            () => (
                inferenceManager != null && inferenceManager.IsInitialized ? inferenceManager.ActiveBackendName : "CPU fallback",
                _runtime.ActiveBackendName,
                "Local SQLite WAL (SQLCipher + DPAPI for newly created DBs; AES-256-GCM .mirrorwallet exports)"
            ));
        _policyGuard = new CopilotPolicyGuard();
        _validator = new CopilotResponseValidator();
    }

    public void ResetConversation() => _conversationState.Reset();

    public LocalModelStatusInfo GetModelStatus() => _runtime.GetModelStatus();

    public Task<CopilotAnswer> AskAsync(
        string question,
        DateTime? referenceTimeLocal = null,
        CancellationToken ct = default)
    {
        var refOffset = referenceTimeLocal.HasValue ? new DateTimeOffset(referenceTimeLocal.Value) : (DateTimeOffset?)null;
        var intentResult = _classifier.ClassifyDetailed(question, _conversationState, refOffset);
        return ExecutePipelineAsync(intentResult, question, refOffset, ct);
    }

    public Task<CopilotAnswer> AskExplicitIntentAsync(
        CopilotIntent intent,
        string question,
        DateTime? referenceTimeLocal = null,
        CancellationToken ct = default)
    {
        var refOffset = referenceTimeLocal.HasValue ? new DateTimeOffset(referenceTimeLocal.Value) : (DateTimeOffset?)null;
        DateRange? range = _dateResolver.Resolve(question, refOffset);
        DateRange? compRange = null;
        if (intent == CopilotIntent.PeriodComparison)
        {
            var (cur, prev, _) = _dateResolver.ResolveComparison(question, refOffset);
            range = cur;
            compRange = prev;
        }

        var intentResult = new CopilotIntentResult(
            intent,
            1.0,
            range,
            compRange,
            null,
            null,
            5,
            false,
            intent == CopilotIntent.NonClinicalWellbeing);

        return ExecutePipelineAsync(intentResult, question, refOffset, ct);
    }

    private async Task<CopilotAnswer> ExecutePipelineAsync(
        CopilotIntentResult intentResult,
        string question,
        DateTimeOffset? refOffset,
        CancellationToken ct)
    {
        var requestId = Guid.NewGuid();
        var context = await _planner.PlanAndFetchAsync(intentResult, question, _conversationState, ct).ConfigureAwait(false);

        // 1. Clinical / Non-Clinical Wellbeing interception (per-request safety flag)
        if (intentResult.RequiresNonClinicalGuard || context.ResolvedIntent == CopilotIntent.NonClinicalWellbeing)
        {
            string refusal = _policyGuard.GenerateNonClinicalRefusal(context);
            return new CopilotAnswer
            {
                RequestId = requestId,
                Question = question,
                AnswerText = refusal,
                Intent = CopilotIntent.NonClinicalWellbeing,
                Mode = GenerationMode.PolicyRefusal,
                Context = context,
                BackendDisplayName = "Non-clinical safety guard",
                LatencyMs = 1.0,
                ShowSafetyNotice = true,
                SafetyNotice = "Non-Clinical Safety Guard Active: Speculative psychological diagnosis is architecturally refused.",
                WasRefusedOrRedirected = true,
                RejectionReason = "Query requested clinical/psychiatric evaluation.",
                EvidenceFacts = context.StructuredFacts,
                SuggestedActions = new[]
                {
                    new CopilotAction("View Privacy Guarantees", "Privacy"),
                    new CopilotAction("Open Activity Timeline", "Timeline")
                }
            };
        }

        // 2. Build intent-aware prompt & run local LLM or deterministic engine
        string prompt = CopilotPromptBuilder.BuildPrompt(question, context);
        var inferenceResult = await _runtime.GenerateAsync(prompt, context, ct).ConfigureAwait(false);

        // 3. Validate response (never triggers clinical notice unless clinical text leaked)
        var validation = _validator.Validate(inferenceResult.GeneratedText, context);
        bool triggeredClinicalInOutput = !validation.IsValid &&
                                         validation.RejectionReason?.Contains("clinical", StringComparison.OrdinalIgnoreCase) == true;

        GenerationMode finalMode = inferenceResult.Mode;
        string backendLabel = inferenceResult.BackendDisplayName;
        if (!validation.IsValid && !inferenceResult.IsDeterministicEngine)
        {
            finalMode = GenerationMode.DeterministicFallback;
            backendLabel = "Deterministic fallback (validation guard)";
        }

        // 4. Update bounded conversation context (never store clinical state)
        UpdateConversationState(context);

        return new CopilotAnswer
        {
            RequestId = requestId,
            Question = question,
            AnswerText = validation.SanitizedOutput,
            Intent = context.ResolvedIntent,
            Mode = finalMode,
            Context = context,
            BackendDisplayName = backendLabel,
            LatencyMs = inferenceResult.LatencyMs,
            ShowSafetyNotice = triggeredClinicalInOutput,
            SafetyNotice = triggeredClinicalInOutput
                ? "Non-Clinical Safety Guard Active: Speculative psychological diagnosis is architecturally refused."
                : null,
            WasRefusedOrRedirected = !validation.IsValid,
            RejectionReason = validation.RejectionReason,
            EvidenceFacts = context.StructuredFacts,
            SuggestedActions = BuildSuggestedActions(context.ResolvedIntent)
        };
    }

    private void UpdateConversationState(MirrorCopilotContext context)
    {
        if (context.ResolvedIntent is CopilotIntent.UnsupportedQuestion or CopilotIntent.AmbiguousQuestion or CopilotIntent.Greeting)
            return;

        _conversationState.LastIntent = context.ResolvedIntent;
        _conversationState.LastRange = context.RequestedRange;
        _conversationState.LastComparisonRange = context.ComparisonRange;
        if (!string.IsNullOrWhiteSpace(context.TargetAppName))
            _conversationState.LastApplicationName = context.TargetAppName;
        if (!string.IsNullOrWhiteSpace(context.TargetCategoryName))
            _conversationState.LastCategoryName = context.TargetCategoryName;
        if (context.ResolvedIntent == CopilotIntent.LongestSession)
        {
            _conversationState.LastLongestSessionApp = context.LongestSessionAppName;
            _conversationState.LastLongestSessionStart = context.LongestSessionStartLocal;
            _conversationState.LastLongestSessionEnd = context.LongestSessionEndLocal;
            _conversationState.LastLongestSessionMinutes = context.LongestSessionMinutes;
        }
        _conversationState.TurnCount++;
    }

    private static IReadOnlyList<CopilotAction> BuildSuggestedActions(CopilotIntent intent) => intent switch
    {
        CopilotIntent.PrivacyExplanation or CopilotIntent.DataLocation or CopilotIntent.EncryptionExplanation or CopilotIntent.DataDeletionHelp or CopilotIntent.OfflineExplanation => new[]
        {
            new CopilotAction("Inspect Privacy Dashboard", "Privacy")
        },
        CopilotIntent.HardwareExplanation or CopilotIntent.ModelExplanation => new[]
        {
            new CopilotAction("Open NPU & Diagnostics", "Diagnostics")
        },
        _ => new[]
        {
            new CopilotAction("Open Timeline", "Timeline"),
            new CopilotAction("Show Insights", "Insights")
        }
    };
}
