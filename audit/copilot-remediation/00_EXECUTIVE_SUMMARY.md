# 00 — Ask Mirror Copilot Remediation Executive Summary

## What Was Broken
All 6 quick inquiry buttons and free-text questions converged onto a single generic daily-summary template (`CopilotResponseValidator.GenerateDeterministicGroundedResponse`), `What does Mirror store?` routed to `DataExplorer` instead of privacy, `Compare with yesterday` merged 48 hours into one bucket, `WasRefusedOrRedirected` triggered the clinical safety banner on non-clinical fact-check rejections, `MainViewModel` displayed `"None"` because it read `ActiveBackendName` before background ONNX initialization finished, and `Mirror.LLM` had no local LLM runtime.

## What Was Fixed
1. **32-Intent Hybrid Classifier (`QuestionClassifier.cs`)** with explicit quick-chip `Tag` routing (`DailySummary`, `PeriodComparison`, `LongestSession`, `LateNightUsage`, `PrivacyExplanation`, `NonClinicalWellbeing`), app/category aliases, typo tolerance, meta-safety handling, and explicit `UnsupportedQuestion` / `AmbiguousQuestion` routing.
2. **DST-Safe `DateRangeResolver.cs`** using half-open local intervals `[startInclusive, endExclusive)`.
3. **Intent-Specific `LocalQueryPlanner.cs` & `CopilotFact`s** computing independent Today vs Yesterday deltas, individual longest sessions with start/end timestamps, `FlowStateSession` focus blocks, late-night (`23:00–05:00`) sessions/apps, and non-activity privacy/hardware facts.
4. **Intent-Specific `DeterministicResponseGenerator.cs`** — works 100% offline with or without LLM weights, producing distinct, accurate, human-readable answers.
5. **Per-Message Safety & Evidence Isolation (`MirrorCopilotService.cs`, `CopilotViewModel.cs`, `CopilotPage.xaml`)** — `ShowSafetyNotice` is set strictly per clinical request; every message retains its own immutable `EvidenceFacts`; `CancelGeneration`, `Copy`, and `ClearChat` epoch cancellation added.
6. **Genuine Local LLM Runtime (`LLamaSharp 0.30.0` + `LLamaSharp.Backend.Cpu 0.30.0`)** in `AiHubModelRuntime.cs` with lazy GGUF discovery, Qwen2.5 `<|im_start|>` prompt format, streaming inference, and `scripts/download-copilot-model.ps1` (optional ~398 MB user-approved download).
7. **Header & Tracking UI Fixes (`MainViewModel.cs`, `MainPage.xaml`, `InferenceBackendManager.cs`, `DiagnosticsViewModel.cs`)** — `InitializationCompleted` event updates the top-bar badge from `"Initializing ONNX..."` to the real backend; `ToggleDemoSwitch` clarified as `"Live Data"` / `"Demo Data"`.
