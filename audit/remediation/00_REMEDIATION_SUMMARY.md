# 00 — MIRROR Audit Remediation Summary

**Branch:** `fix/mirror-audit-remediation`  
**Base Audited Commit:** `9227dbf6300dc9f23c66bb652a509a274218586b`  
**Remediation Date:** 2026-12-16  

## Executive Summary of Changes Implemented

1. **Data Deletion & Privacy Purge (`BUG-007`, `BUG-009`):**
   - Added `IMirrorRepository.DeleteActivityRangeAsync(DateTimeOffset startInclusive, DateTimeOffset endExclusive)` using half-open `[today, tomorrow)` local-day boundaries converted to UTC inside a SQLite transaction + WAL checkpoint.
   - Updated `PrivacyViewModel.DeleteTodayDataAsync` to delete only today while preserving prior/future days.
   - Updated `MirrorRepository.PurgeAllDataAsync` to clear **all 15 user-data tables** (`activity_sessions`, `idle_periods`, `app_switch_events`, `pattern_events`, `daily_metrics`, `flow_state_sessions`, `adaptive_baselines`, `pattern_feedback`, `recalibrated_thresholds`, `focus_sessions`, `app_context_mappings`, `app_category_overrides`, `pattern_preferences`, `user_contexts`, `settings`), reset `crash_state`, run `VACUUM;`, and execute `PRAGMA wal_checkpoint(TRUNCATE);`.

2. **Tracking State Machine (`BUG-008`):**
   - Fixed `TrackingCoordinator.CheckIdleState` (extracted `EvaluateIdleStateNow(DateTime utcNow)`) so `TrackingState.Idle` transitions cleanly back to `TrackingState.Running` when user input resumes.
   - Added injectable `utcNowProvider` and `IBaselineAnalyzer` constructor parameters for deterministic testing and live baseline evaluation.

3. **Release Privacy Audit Failure (`BUG-006`):**
   - Renamed `ClassifiedSessionBlock.Title` → `ClassificationLabel` in `SessionStructureClassifier.cs`.
   - Updated `PrivacyAuditService.PerformAudit` to explicitly discover and load `Mirror.*.dll` assemblies from `AppContext.BaseDirectory` so test results never depend on `AppDomain` load order.

4. **Personalization Feedback Loop (`BUG-010`):**
   - Connected `recalibrated_thresholds` and `UserBaseline` into `IPatternDetector.EvaluateRules`, `PatternDetector`, and `TrackingCoordinator.EvaluateRecentPatternsAsync`, with bounded clamping (`[3, 100]` switches, `[15, 240]` min extended session, `[2, 30]` rapid reopens, `[20, 180]` min late night) and bounded `+15%` escalation (`<= 4x` default) in `ThresholdRecalibrator`.

5. **Genuine SQLCipher + DPAPI Database Encryption (`BUG-003`, `BUG-015`):**
   - Replaced `Microsoft.Data.Sqlite 8.0.10` (vulnerable `SQLitePCLRaw.lib.e_sqlite3 2.1.6`) with `Microsoft.Data.Sqlite.Core 8.0.10` + `SQLitePCLRaw.bundle_e_sqlcipher 2.1.11` + `System.Security.Cryptography.ProtectedData 8.0.0`.
   - Added `DatabaseKeyManager` generating a 32-byte random SQLCipher key protected at rest via Windows DPAPI (`CurrentUser`), plus `SqliteConnectionFactory.CreateEncrypted(...)`.
   - Preserved the user's existing plaintext `%LOCALAPPDATA%\Mirror\mirror.db` untouched (`AppServices.cs` checks `DatabaseKeyManager.IsPlaintextSqliteFile`), while encrypting all newly created databases.

6. **ONNX Runtime DirectML & QNN Execution Providers (`BUG-002`):**
   - Updated `Mirror.Inference.csproj` with conditional `Microsoft.ML.OnnxRuntime.DirectML 1.20.1` (`win-x64` / `AnyCPU`) and `Microsoft.ML.OnnxRuntime.QNN 1.20.1` (`ARM64` / `win-arm64`).
   - Fixed `QnnInferenceBackend.cs` to use `"QNN"` (instead of `"QnnExecutionProvider"`) and `DirectMlInferenceBackend.cs` to use `AppendExecutionProvider_DML(0)` (instead of `"DmlExecutionProvider"`), capturing `LastError` diagnostics.

7. **Local LLM Honesty & Grounding Hardening (`BUG-001`, `BUG-011`, `BUG-012`):**
   - Removed the fake `await Task.Delay(40, ct)` stub in `AiHubModelRuntime.cs`; added `LocalLlmStatus.DeterministicFallback` and truthful reporting.
   - Closed the `discrepancies.Count <= 1` loophole in `CopilotFactChecker.cs` (`== 0`) and added metric/app/category proximity binding checks to catch swapped-metric hallucinations.
   - Removed hardcoded `140 mW`, `0.04 ms`, `Qwen2.5`, `0 Sockets Open` from `DiagnosticsViewModel.cs` and added `DispatcherQueue` UI-thread marshaling; initialized `CopilotViewModel.ActiveBackend` from `IAiHubModelRuntime`.

8. **Qualcomm AI Hub Tooling, Packaging & Docs (`BUG-005`, `BUG-016`, `BUG-017`):**
   - Added real `qai_hub` SDK scripts (`discover_devices.py`, `compile_behavior_model.py`, `profile_behavior_model.py`, `generate_deployment_manifest.py`) and regenerated accurate `ml/qualcomm/model_metadata.json` (`[1, 60, 10] -> [1, 5]`, SHA-256 hashes, 22 QDQ nodes).
   - Removed hardcoded `D:\MIRROR` paths from `AppServices.cs` and `scripts/*.ps1`; fixed `package-arm64.ps1` / `package-x64.ps1` (`--self-contained true`); added `--db-path` CLI flag.
   - Updated `README.md` with a truthful verification table while preserving `submission/` historical artifacts.
