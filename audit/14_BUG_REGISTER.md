# 14 — Prioritized Bug & Deficiency Register

### BUG-001 (P0 — Critical): Ask Mirror Local LLM Is a Deterministic Template + `Task.Delay(40)` Stub
- **Affected:** `src/Mirror.LLM/Mirror.LLM.csproj`, `src/Mirror.LLM/Copilot/AiHubModelRuntime.cs:74-81`, `src/Mirror.LLM/LocalLlmService.cs:32-67`
- **Documented Expectation:** On-device `Qwen2.5-0.5B-Instruct` INT4/HTP via Qualcomm AI Hub.
- **Actual Behavior:** Zero LLM NuGet packages, zero weights/tokenizers, `await Task.Delay(40, ct)` stub, always returns deterministic C# template.
- **Hackathon Impact:** Fatal if a Qualcomm judge inspects `AiHubModelRuntime.cs` or asks to see Qwen2.5 weights/tokenization.
- **Fix:** Either integrate `Microsoft.ML.OnnxRuntimeGenAI` + real quantized ONNX GenAI model, or truthfully document and present Layer 2 as a deterministic grounded engine with a pluggable SLM interface.

### BUG-002 (P0 — Critical): QNN Execution Provider & DirectML EP Not Packaged + Wrong EP Registration Strings
- **Affected:** `src/Mirror.Inference/Mirror.Inference.csproj`, `src/Mirror.Inference/QnnInferenceBackend.cs:42`, `src/Mirror.Inference/DirectMlInferenceBackend.cs:28`
- **Documented Expectation:** Native QNN EP (`QnnHtp.dll`) primary execution + DirectML GPU fallback.
- **Actual Behavior:** Only `Microsoft.ML.OnnxRuntime 1.19.2` is referenced; `QnnInferenceBackend` passes `"QnnExecutionProvider"` instead of `"QNN"`, `DirectMlInferenceBackend` passes `"DmlExecutionProvider"` instead of `AppendExecutionProvider_DML(0)`, and both swallow all exceptions silently.
- **Fix:** Add `Microsoft.ML.OnnxRuntime.QNN` / `.DirectML` packages, fix EP registration calls, log exact initialization errors.

### BUG-003 (P0 — Critical): SQLite Database Is Plaintext, Not DPAPI-Encrypted
- **Affected:** `src/Mirror.Persistence/SqliteConnectionFactory.cs`, `README.md:59,143`, `MirrorCopilotService.cs:81`
- **Actual Behavior:** First 16 bytes of `%LOCALAPPDATA%\Mirror\mirror.db` are `SQLite format 3\0` (standard plaintext SQLite).
- **Fix:** Either adopt SQLCipher (`Microsoft.Data.Sqlite` + `SQLitePCLRaw.bundle_e_sqlcipher`) with DPAPI-protected key, or immediately update docs and `MirrorCopilotService.cs:81` to state "User-scoped local SQLite (encrypted at export via AES-256-GCM `.mirrorwallet`)".

### BUG-004 (P0 — Critical): Published Hardware & Power Benchmarks Are Unsubstantiated and Contradicted
- **Affected:** `README.md:124-135`, `submission/BENCHMARK_SUMMARY.md`, `docs/BENCHMARKS.md`, `DiagnosticsViewModel.cs:133`
- **Actual Behavior:** Claims `18.70 ms` CPU P50, `1.42 ms` NPU P50, `140 mW`, `68 ms` TTFT, `42.5 tok/s`. Live CPU benchmark on Intel G7400 measured `0.025–0.028 ms` P50 (`31.7k–35.6k QPS`), ~750x faster than claimed CPU baseline. No raw power logs exist.
- **Fix:** Remove unmeasured power/TTFT/tok-s claims; publish reproducible local CPU/DirectML latency logs.

### BUG-005 (P0 — Critical): Qualcomm AI Hub (`qai_hub`) Is Unused in `ml/qualcomm/*.py`
- **Affected:** `ml/qualcomm/discover_model.py`, `validate_model.py`, `benchmark_model.py`
- **Actual Behavior:** None of the scripts import `qai_hub` or submit compile/profile jobs.
- **Fix:** Implement real `qai_hub` compile/profile submission script (with token check) or accurately label scripts as local ONNX validation/benchmark tools.

### BUG-006 (P1 — High): `PrivacyAuditService_PassesOnAllMirrorAssemblies` Fails in Full Solution Test Run
- **Affected:** `src/Mirror.Analytics/SessionStructureClassifier.cs:18` (`ClassifiedSessionBlock.Title`), `src/Mirror.Security/Privacy/ForbiddenFieldGuard.cs:11`
- **Actual Behavior:** Passes in isolated `scripts/test.ps1` only because `Mirror.Analytics` isn't loaded; fails in `dotnet test Mirror.sln -c Release` (115/116) and at runtime.
- **Fix:** Rename `ClassifiedSessionBlock.Title` to `BlockLabel` or `SummaryHeading`.

### BUG-007 (P1 — High): `PrivacyViewModel.DeleteTodayDataAsync` Deletes Prior Days Instead of Today
- **Affected:** `src/Mirror.App/ViewModels/PrivacyViewModel.cs:191-196`
- **Actual Behavior:** Calls `PruneOlderThanAsync(DateTime.Today.ToUniversalTime())` — deletes everything *before* today.
- **Fix:** Add `DeleteRangeAsync(startUtc, endUtc)` and delete `[todayStartUtc, tomorrowStartUtc)`.

### BUG-008 (P1 — High): `TrackingCoordinator.CheckIdleState` Gets Stuck in `TrackingState.Idle`
- **Affected:** `src/Mirror.Tracking/TrackingCoordinator.cs:265-283`
- **Actual Behavior:** Line 267 returns early if `CurrentState != TrackingState.Running`, preventing transition back from `Idle` to `Running` when user resumes input.
- **Fix:** Allow `CheckIdleState` to proceed when `CurrentState == TrackingState.Running || CurrentState == TrackingState.Idle`.

### BUG-009 (P1 — High): `MirrorRepository.PurgeAllDataAsync` Leaves 8 Tables & WAL/SHM Files Behind
- **Affected:** `src/Mirror.Persistence/MirrorRepository.cs:462-490`
- **Actual Behavior:** Skips `focus_sessions`, `recalibrated_thresholds`, `pattern_preferences`, `settings`, `app_category_overrides`, `app_context_mappings`, `user_contexts`, `crash_state`, and skips `PRAGMA wal_checkpoint(TRUNCATE)`.
- **Fix:** Clear all user tables in a single transaction, `VACUUM`, and checkpoint WAL.

### BUG-010 (P1 — High): Active `+15%` Recalibration Does Not Affect `PatternDetector`
- **Affected:** `src/Mirror.Analytics/ThresholdRecalibrator.cs`, `src/Mirror.Analytics/PatternDetector.cs`, `src/Mirror.Tracking/TrackingCoordinator.cs:311`
- **Actual Behavior:** Recalibrated values are saved to `recalibrated_thresholds`, but `PatternDetector.EvaluateRules` only reads `UserSettings` and `TrackingCoordinator` passes `null` for `baseline`.
- **Fix:** Load recalibrated thresholds & baseline in `TrackingCoordinator` and pass into `EvaluateRules`.

### BUG-011 (P1 — High): `CopilotFactChecker` Vulnerable to Swapped Metrics and 1-Error Loophole
- **Affected:** `src/Mirror.LLM/Copilot/CopilotFactChecker.cs:48,63`
- **Actual Behavior:** Flat numeric HashSet allows swapped metrics (`Dev=120m` → `"Comm=120m"`) and `discrepancies.Count <= 1`.
- **Fix:** Enforce `discrepancies.Count == 0` and bind numbers to metric/app/unit context.

### BUG-012 (P1 — High): `DiagnosticsViewModel` Threading & Hardcoded Hardware/Power Claims
- **Affected:** `src/Mirror.App/ViewModels/DiagnosticsViewModel.cs:27,42-54,102-144`, `src/Mirror.App/ViewModels/CopilotViewModel.cs:63`
- **Actual Behavior:** Background thread mutates `ObservableProperty` values; hardcodes `140 mW`, `Qwen2.5-0.5B-Instruct`, `0 Sockets Open`, and initial `Qualcomm Snapdragon NPU` label on x64.
- **Fix:** Marshal UI updates to `DispatcherQueue`; remove hardcoded power/SLM claims; initialize `CopilotViewModel.ActiveBackend` from injected `IAiHubModelRuntime.ActiveBackendName`.

### BUG-013 (P2 — Medium): `WalletService.ImportWalletAsync` Partial Restore & No Transaction
- **Affected:** `src/Mirror.Security/WalletService.cs:100-181`
- **Actual Behavior:** Restores only 4 tables, omits `settings`, `focus_sessions`, `pattern_feedback`, `recalibrated_thresholds`, `idle_periods`, `app_switch_events`, and can duplicate rows.

### BUG-014 (P2 — Medium): `FlowStateDetector` Ignores Category Filter; `DigitalRhythmService` Doesn't Split Cross-Boundary Sessions
- **Affected:** `src/Mirror.Analytics/FlowStateDetector.cs:21`, `src/Mirror.Analytics/DigitalRhythmService.cs:60`

### BUG-015 (P2 — Medium): High-Severity Transitive NuGet Vulnerabilities (`SQLitePCLRaw.lib.e_sqlite3 2.1.6`, `System.Text.Json 8.0.0`)
- **Affected:** `Mirror.Persistence`, `Mirror.Platform`, `Mirror.Tracking`, `Mirror.App`

### BUG-016 (P2 — Medium): Hardcoded `D:\MIRROR` Paths & `package-arm64.ps1` `--self-contained false`
- **Affected:** `AppServices.cs:105`, `scripts/privacy-audit.ps1`, `scripts/build.ps1`, `scripts/launch.ps1`, `scripts/package-arm64.ps1`

### BUG-017 (P3 — Low): Stale `model_metadata.json`, Missing `submission/TECHNICAL_HIGHLIGHTS.md`, Stub Notifications/Tray
- **Affected:** `ml/qualcomm/model_metadata.json`, `docs/BENCHMARKS.md`, `Mirror.Platform/NotificationManager.cs`, `SystemTrayManager.cs`
