# 01 — Ask Mirror Copilot Root Cause Analysis

## Investigation Answers

1. **Is deterministic fallback an intentional feature?** Yes, as a resilience fallback when no local LLM weights are installed — but it was never meant to be the *only* code path or return one daily summary for every question.
2. **Is returning the same response for different questions intentional?** **No — it is a defect.** `AiHubModelRuntime.GenerateAsync` ignored `intent` and `prompt` and unconditionally called `CopilotResponseValidator.GenerateDeterministicGroundedResponse(context)`, which contains a single daily-summary template.
3. **Are the quick inquiry buttons genuinely implemented?** Partially. All 6 buttons in `CopilotPage.xaml:32-37` invoke `OnQuickChipClicked` -> `ViewModel.QuickAskCommand`, passing the button text string rather than an explicit intent, and then 5 of the 6 converged onto the exact same generic template.
4. **Does a real local language model currently exist?** **No.** `Mirror.LLM.csproj` has zero LLM runtime NuGet packages and no model weights/tokenizer files exist on disk.
5. **Why are model weights not loaded?** No GGUF/ONNX GenAI weights were ever bundled or downloaded, and `AiHubModelRuntime` has no native generative runtime wired.
6. **Why do unrelated questions display clinical safety warnings?** `MirrorCopilotService.cs:124` set `WasRefusedOrRedirected = !validation.IsValid`. Any fact-check rejection set `WasRefusedOrRedirected = true`, which `CopilotPage.xaml:83-86` bound to the hardcoded `"Non-Clinical Safety Guard Active: Speculative psychological diagnosis is architecturally refused."` banner!
7. **Is the current application running the latest build?** `src\Mirror.App\bin\Release\...\Mirror.App.exe` and `Debug` were built at `2026-12-16 13:34`, matching HEAD + prior remediation edits.

---

## Defect Register

### DEF-01: Universal Daily Summary Template Returned for All Intents
- **Observed behavior:** `Summarize today`, `Compare with yesterday`, `Show longest session`, `Any late-night usage?`, and `What does Mirror store?` all returned variations of `"During December 16, 2026, you recorded 0.2 hours..."`.
- **Root cause:** `AiHubModelRuntime.GenerateAsync` (`src/Mirror.LLM/Copilot/AiHubModelRuntime.cs:100`) unconditionally calls `CopilotResponseValidator.GenerateDeterministicGroundedResponse(context)` (`CopilotResponseValidator.cs:54-63`), which ignores `intent` and formats a single daily summary string.
- **Severity:** P0 — Critical.
- **Required correction:** Build `IDeterministicResponseGenerator` with distinct intent-specific renderers (`DailySummary`, `PeriodComparison`, `LongestSession`, `LongestFocusBlock`, `LateNightUsage`, `PrivacyExplanation`, etc.).

### DEF-02: `"What does Mirror store?"` Routed to Activity Summary Instead of Privacy
- **Observed behavior:** Returned screen-time stats instead of explaining stored metadata.
- **Root cause:** `QuestionClassifier.Classify` (`QuestionClassifier.cs:88-90`) matched `"store"` to `CopilotIntent.DataExplorer`. `MirrorCopilotService.AskAsync` (`MirrorCopilotService.cs:77`) only intercepted `CopilotIntent.PrivacyAudit`, so `DataExplorer` fell through to `_runtime.GenerateAsync` -> daily summary.
- **Severity:** P0 — Critical.
- **Required correction:** Route storage/privacy questions to `PrivacyExplanation` and answer from a dedicated `IPrivacyFactProvider` without querying unrelated activity tables.

### DEF-03: `"Compare with yesterday"` Merged Both Days Instead of Comparing Them
- **Observed behavior:** Returned one combined total instead of comparing Today vs Yesterday.
- **Root cause:** `LocalQueryPlanner.PlanAndFetchAsync` (`LocalQueryPlanner.cs:27-30`) set `startLocal = today - 1` and `endLocal = today + 1`, summing 48 hours together with no separate yesterday bucket or delta calculation.
- **Severity:** P0 — Critical.
- **Required correction:** Fetch independent `[yesterdayStart, yesterdayEnd)` and `[todayStart, todayEnd)` ranges and compute absolute & percentage deltas (handling zero-data days honestly).

### DEF-04: Clinical Safety Banner Shown on Non-Clinical Questions
- **Observed behavior:** Normal activity/privacy answers displayed `"Non-Clinical Safety Guard Active"`.
- **Root cause:** `MirrorCopilotService.cs:124` conflated `WasRefusedOrRedirected` with `!validation.IsValid`, and `CopilotPage.xaml:83-86` rendered the clinical warning whenever `WasRefusedOrRedirected == true`.
- **Severity:** P1 — High.
- **Required correction:** Separate `ShowSafetyNotice` (per-request clinical guard) from `GenerationMode` / validation fallback status.

### DEF-05: Global Inference Badge Shows `"None"` on Startup
- **Observed behavior:** Top-bar badge displays `"None"`.
- **Root cause:** `AppServices.Initialize()` (`AppServices.cs:108`) runs `inference.InitializeAsync` in background `Task.Run(...)`. `MainViewModel` constructor reads `_inferenceManager.ActiveBackendName` synchronously before `Task.Run` finishes, returning `"None"`, and never refreshes afterward.
- **Severity:** P1 — High.
- **Required correction:** Add `InitializationCompleted` event on `IInferenceBackendManager` and update `MainViewModel.HardwareAccelerationName` on `DispatcherQueue` once initialization completes.

### DEF-06: Confusing `"Live Tracking"` Toggle Next to `"Tracking: Active"`
- **Observed behavior:** Top bar shows `ToggleDemoSwitch` in Off position labeled `"Live Tracking"` while `BtnTrackingToggle` shows `"Tracking: Active"`.
- **Root cause:** `MainPage.xaml:37` uses `OffContent="Live Tracking"` and `OnContent="Demo Mode"` on a `ToggleSwitch` where `Off` means real data and `On` means demo data.
- **Severity:** P2 — Medium.
- **Required correction:** Clarify labels to `Header="Data Source"` with `OffContent="Live Data"` / `OnContent="Demo Data"`.

### DEF-07: Hardcoded Qualcomm AI Hub / NPU / Encrypted SQLite Claims in `CopilotPage.xaml`
- **Observed behavior:** Header claims `"Powered by Qualcomm AI Hub"`, banner claims `"Model runs on local NPU/CPU"`, evidence footer claims `"Local SQLite Encrypted WAL"`.
- **Root cause:** Static strings in `CopilotPage.xaml:14,45,98`.
- **Severity:** P1 — High.
- **Required correction:** Bind header/status to actual runtime mode and truthful local storage state.
