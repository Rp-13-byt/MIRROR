# 05 — Architecture Audit

## Actual Implemented Architecture (vs. Documented)

```mermaid
flowchart TD
    A["Win32 SetWinEventHook + GetLastInputInfo"] --> B["TrackingCoordinator & SessionBuilder"]
    B --> C["PrivacyEnforcementGate & ActivitySanitizer"]
    C --> D["SQLite WAL (PLAINTEXT mirror.db - NO DPAPI)"]
    D --> E["Mirror.Analytics (Rule-based Flow, Rhythm, Baseline, Structure)"]
    D --> F["FeatureExtractor ([1, 60, 10] float32)"]
    F --> G["InferenceBackendManager (CPU ONNX Runtime 1.19.2)"]
    G -. "Fails silently (missing pkg/DLLs + wrong EP name)" .-> H["QnnInferenceBackend / DirectMlInferenceBackend"]
    D --> I["LocalQueryPlanner -> MirrorCopilotContext"]
    I --> J["AiHubModelRuntime (Deterministic Template + 40ms Stub)"]
    J --> K["CopilotFactChecker (Flat regex number set) & CopilotPolicyGuard"]
    E --> L["WinUI 3 App (Overview, Timeline, Patterns, Trends, Privacy, Diagnostics, Copilot, Settings)"]
    G --> L
    K --> L
    D --> M["WalletService (AES-256-GCM .mirrorwallet) & PdfReportService (QuestPDF)"]
```

## Key Architectural Discrepancies

1. **Database path mismatch**: `AppServices.cs:29` uses `%LOCALAPPDATA%\Mirror\mirror.db`, while `SqliteConnectionFactory.cs:26` defaults to `%LOCALAPPDATA%\Mirror\Data\mirror.db`.
2. **Hardcoded machine path**: `AppServices.cs:105` falls back to `@"D:\MIRROR\ml\models"`.
3. **Rule engine vs. ML engine**: `PatternFusionEngine` keeps the **rule engine authoritative**; ML-only detections (`Case 2`) return `null` and increment `_modelOnlyCount` only.
4. **Session structure archetypes**: `SessionStructureClassifier` is **100% deterministic rules**, not ONNX/neural inference.
5. **Flow-state detection**: `FlowStateDetector` is **100% deterministic rules**, not ML.
6. **Dead prompt construction**: `LocalLlmService.ExplainPatternAsync` builds a RAG `prompt` via `PromptBuilder.BuildRagPrompt` and never uses it.
7. **Silent exception swallowing**: `QnnInferenceBackend.cs:60`, `DirectMlInferenceBackend.cs:45`, `CpuInferenceBackend.cs:48`, and `AppServices.cs:114` catch all exceptions with no logging.
8. **Missing `DispatcherQueue` marshaling**: `DiagnosticsViewModel.RunBenchmarkAsync` mutates observable properties on a background thread.
9. **No dependency injection seam for DB isolation**: `AppServices.Initialize()` takes no optional `dbPath` parameter, making isolated GUI smoke tests difficult without editing user data.
