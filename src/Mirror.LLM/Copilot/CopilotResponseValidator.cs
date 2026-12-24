namespace Mirror.LLM.Copilot;

public class ValidationResult
{
    public bool IsValid { get; init; }
    public string SanitizedOutput { get; init; } = string.Empty;
    public string? RejectionReason { get; init; }
}

public class CopilotResponseValidator
{
    private readonly CopilotPolicyGuard _policyGuard;
    private readonly CopilotFactChecker _factChecker;
    private readonly DeterministicResponseGenerator _deterministicGenerator;

    public CopilotResponseValidator()
    {
        _policyGuard = new CopilotPolicyGuard();
        _factChecker = new CopilotFactChecker();
        _deterministicGenerator = new DeterministicResponseGenerator();
    }

    public ValidationResult Validate(string generatedText, MirrorCopilotContext context)
    {
        // 1. Safety check
        if (_policyGuard.RequiresClinicalRefusal(generatedText) &&
            context.ResolvedIntent != CopilotIntent.CapabilityExplanation)
        {
            return new ValidationResult
            {
                IsValid = false,
                SanitizedOutput = _policyGuard.GenerateNonClinicalRefusal(context),
                RejectionReason = "Response contained prohibited clinical terminology."
            };
        }

        // 2. Fact check (skip numeric check on non-numeric privacy/capability/greeting/unsupported answers)
        if (context.ResolvedIntent is not (CopilotIntent.PrivacyExplanation or CopilotIntent.DataLocation or CopilotIntent.DataDeletionHelp or CopilotIntent.OfflineExplanation or CopilotIntent.Greeting or CopilotIntent.UnsupportedQuestion or CopilotIntent.AmbiguousQuestion or CopilotIntent.CapabilityExplanation))
        {
            var factResult = _factChecker.Verify(generatedText, context);
            if (!factResult.IsFactuallySound)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    SanitizedOutput = _deterministicGenerator.Generate(context),
                    RejectionReason = $"Factual inconsistency: {string.Join("; ", factResult.Discrepancies)}"
                };
            }
        }

        return new ValidationResult
        {
            IsValid = true,
            SanitizedOutput = generatedText.Trim(),
            RejectionReason = null
        };
    }

    public static string GenerateDeterministicGroundedResponse(MirrorCopilotContext context)
    {
        return new DeterministicResponseGenerator().Generate(context);
    }
}
