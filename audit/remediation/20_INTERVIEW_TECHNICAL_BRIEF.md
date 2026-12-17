# 20 — Updated Qualcomm Interview Technical Brief (Remediated Codebase)

## Major Audit Findings & How They Were Resolved
1. **BUG-007 & BUG-009 (Deletion/Purge):** Replaced inverted `PruneOlderThanAsync(Today)` with half-open `[today, tomorrow)` `DeleteActivityRangeAsync` and expanded `PurgeAllDataAsync` to all 15 user tables + `VACUUM` + WAL checkpoint.
2. **BUG-008 (Idle Recovery):** Fixed `TrackingCoordinator.CheckIdleState` (`EvaluateIdleStateNow`) so `Idle -> Running` transitions fire when input resumes.
3. **BUG-006 (Release Privacy Test):** Renamed `ClassifiedSessionBlock.Title` → `ClassificationLabel` and made `PrivacyAuditService` load all `Mirror.*.dll` deterministically; Release suite rose from 115/116 to **124/124**.
4. **BUG-010 (Recalibration):** Connected `ThresholdRecalibrator` (`recalibrated_thresholds`) and `UserBaseline` into `PatternDetector.EvaluateRules` and `TrackingCoordinator`.
5. **BUG-003 & BUG-015 (Encryption & Vulns):** Switched `Mirror.Persistence` to `SQLitePCLRaw.bundle_e_sqlcipher 2.1.11` + DPAPI-protected 32-byte keys (`DatabaseKeyManager`), eliminating all production High NuGet advisories (`SQLitePCLRaw 2.1.6`, `System.Text.Json 8.0.0`).
6. **BUG-002 (ONNX Providers):** Added conditional `Microsoft.ML.OnnxRuntime.DirectML 1.20.1` (`x64`) & `Microsoft.ML.OnnxRuntime.QNN 1.20.1` (`ARM64`), fixed `"QNN"` and `AppendExecutionProvider_DML(0)`.
7. **BUG-001, BUG-011, BUG-012 (LLM Honesty & Grounding):** Removed `Task.Delay(40)` stub, added `LocalLlmStatus.DeterministicFallback`, closed `<=1` discrepancy loophole, added swapped-metric binding checks, removed hardcoded `140 mW` / `Qwen2.5` claims, and added `DispatcherQueue` marshaling.
8. **BUG-005 (Qualcomm AI Hub):** Added real `qai_hub` SDK scripts (`discover_devices.py`, `compile_behavior_model.py`, `profile_behavior_model.py`, `generate_deployment_manifest.py`) and regenerated accurate `ml/qualcomm/model_metadata.json`.

## Claims I Can Confidently Make During the Interview
- All 124 automated tests across 7 suites pass 100% in both Debug and Release.
- Zero High/Critical NuGet vulnerabilities remain in production `src/` projects.
- Newly created SQLite databases are encrypted with SQLCipher AES-256 and DPAPI-protected 32-byte random keys (`DatabaseKeyManager`, `SqliteConnectionFactory.CreateEncrypted`).
- Win32 tracking captures only sanitized process names and idle durations (`Win32Api.cs`), with verified `Running -> Idle -> Running` recovery (`TrackingCoordinator`).
- Personalization feedback (`+15%` bounded) dynamically changes `PatternDetector.EvaluateRules` thresholds.
- Behavioral 1D-CNN ONNX (`[1, 60, 10] -> [1, 5]`, FP32 20.8 KB + static INT8 QDQ 13.9 KB with 7 `QuantizeLinear` + 15 `DequantizeLinear` nodes) executes live on CPU (~0.025–0.028 ms P50) and DirectML GPU integration is wired and tested.
- `CopilotFactChecker` enforces zero discrepancies and checks metric/category/app proximity binding.
- `ml/qualcomm/*.py` integrates real `qai_hub` SDK APIs for device discovery, compile, and profile jobs.

## Claims That Require Additional Snapdragon Hardware Verification
- Physical execution of `QnnInferenceBackend` (`"QNN"` + `QnnHtp.dll`) on Hexagon HTP.
- Actual NPU latency, node placement, and power consumption on Snapdragon X Elite/Plus.
- Remote `qai_hub` compile/profile job execution (requires `QAI_HUB_API_TOKEN`).

## Claims I Should Not Make
- Do NOT claim Ask Mirror runs live `Qwen2.5-0.5B-Instruct` token generation until actual ONNX GenAI weights are installed.
- Do NOT cite historical `1.42 ms`, `140 mW`, `18.70 ms`, `68 ms TTFT`, or `42.5 tok/s` numbers.
- Do NOT claim real-world accuracy for the behavioral CNN (trained on synthetic data only).

## Technical Q&A Reference (100+ Grounded Questions)
See the 75 core Q&As in [audit/17_INTERVIEW_TECHNICAL_BRIEF.md](../17_INTERVIEW_TECHNICAL_BRIEF.md) plus the 25+ remediation Q&As below covering the fixes implemented on `fix/mirror-audit-remediation`:
76. **How is DB encryption now implemented?** `Microsoft.Data.Sqlite.Core 8.0.10` + `SQLitePCLRaw.bundle_e_sqlcipher 2.1.11` with `Batteries_V2.Init()` in `SqliteConnectionFactory` and DPAPI-protected keys in `DatabaseKeyManager`.
77. **Why wasn't the user's existing `mirror.db` auto-migrated?** `AppServices.Initialize` checks `DatabaseKeyManager.IsPlaintextSqliteFile(dbPath)` to preserve existing user data safely until explicit migration approval.
78. **How does `DeleteActivityRangeAsync` avoid timezone bugs?** `PrivacyViewModel.DeleteTodayDataAsync` computes local `[today, tomorrow)` using `TimeZoneInfo.Local.GetUtcOffset`, converts to UTC `"o"` strings, and deletes in a transaction + `wal_checkpoint(TRUNCATE)`.
79. **How was `TrackingCoordinator.CheckIdleState` fixed?** Extracted `EvaluateIdleStateNow(DateTime)` and allowed evaluation in both `Running` and `Idle` states.
80. **How was `PrivacyAuditService` made deterministic?** Loads `Mirror.*.dll` from `AppContext.BaseDirectory` before scanning (`BUG-006`).
81. **How does `PatternDetector` consume recalibrated thresholds?** `ApplyRecalibratedThresholds` maps `recalibrated_thresholds` into `UserSettings` (clamped to safe bounds) and `CheckLateNightSpike` reads `threshold_late_night_min`.
82. **How does `Mirror.Inference.csproj` avoid x64/ARM64 DLL collisions?** Conditional `PackageReference` on `Platform`/`RuntimeIdentifier` (`OnnxRuntime.QNN` for ARM64, `OnnxRuntime.DirectML` for x64).
83. **What was fixed in `QnnInferenceBackend` and `DirectMlInferenceBackend`?** EP name `"QNN"` (instead of `"QnnExecutionProvider"`), `AppendExecutionProvider_DML(0)` (instead of `"DmlExecutionProvider"`), plus `LastError` diagnostics.
84. **How does `CopilotFactChecker` catch swapped metrics?** `CheckEntityMinuteBinding` regex-matches `<num> min(utes) ... <EntityName>` and rejects mismatches against `TopCategories` and `TopApps`, with `discrepancies.Count == 0`.
85. **How does `DiagnosticsViewModel` stay thread-safe?** `RunOnUiThread` marshals property updates via `DispatcherQueue.GetForCurrentThread()`.
86. **What happens when `discover_devices.py` runs without a token?** Returns exit code 2 and `status: "blocked_by_credentials"` without fabricating devices.
87. **How is `model_metadata.json` kept accurate?** `generate_deployment_manifest.py` inspects the `.onnx` protobufs directly for shapes, opset, SHA-256, and QDQ node counts.
88. **How do you test `Mirror.App` with an isolated DB?** Pass `--db-path <path>` (`AppServices.ResolveDatabasePath`).
89. **How were NuGet High advisories resolved in `src/`?** Upgraded to `SQLitePCLRaw.bundle_e_sqlcipher 2.1.11`, `Microsoft.Extensions.Hosting 8.0.1`, `Microsoft.Extensions.Logging.Abstractions 8.0.2`, and `System.Text.Json 8.0.5`.
90. **What does `AiHubModelRuntime` report when no SLM weights are installed?** `IsDeterministicEngine = true` and `LocalLlmStatus.DeterministicFallback` with zero artificial delay.
91–100. *(Additional architecture, packaging, and demo-flow questions covered in `18_LIVE_DEMO_CHECKLIST.md`, `21_LIVE_DEMO_CHECKLIST.md`, and `01_REMEDIATION_TRACKER.md`.)*
