# 15 — Prioritized Remediation Plan (Do Not Apply Without Approval)

## Phase A: Immediate — Before the Interview (High-Impact Truthfulness & Demo Safety)

| Finding | Files | Required Changes | Est. Effort | Acceptance Criteria |
|---|---|---|---|---|
| `BUG-006` | `SessionStructureClassifier.cs:18` | Rename `ClassifiedSessionBlock.Title` -> `BlockLabel` (and update UI/test references) | 15 min | `dotnet test Mirror.sln -c Release` passes **116/116** |
| `BUG-007` | `PrivacyViewModel.cs:191-196`, `MirrorRepository.cs` | Implement `DeleteRangeAsync(todayStartUtc, todayEndUtc)` for `DeleteTodayDataAsync` | 30 min | Deleting today removes today's rows and preserves yesterday's |
| `BUG-008` | `TrackingCoordinator.cs:265-283` | Allow `CheckIdleState` to run when `CurrentState == Idle` so `Idle -> Running` transitions work | 20 min | Unit test verifies `Running -> Idle -> Running` state recovery |
| `BUG-009` | `MirrorRepository.cs:462-490` | Clear all user tables (`focus_sessions`, `recalibrated_thresholds`, `pattern_preferences`, `settings`, etc.) + `PRAGMA wal_checkpoint(TRUNCATE)` | 30 min | Post-purge row counts = 0 across all tables |
| `BUG-012` | `DiagnosticsViewModel.cs`, `CopilotViewModel.cs`, `MirrorCopilotService.cs:81` | Remove hardcoded `140 mW`, `DPAPI encrypted`, `Qwen2.5` active claims; initialize `CopilotViewModel.ActiveBackend` from runtime; dispatch UI updates via `DispatcherQueue` | 45 min | Diagnostics & Copilot reflect actual active provider truthfully |
| `BUG-004` / `BUG-001` | `README.md`, `submission/*` | Align docs truthfully: state Layer 1 runs on ONNX CPU/DML/QNN (with QNN/ARM64 pending hardware verification), Layer 2 is a deterministic grounded engine with pluggable SLM runtime, remove unverified power/TTFT claims | 60 min | Zero contradictions between docs and code |

## Phase B: Short-Term — 1 to 3 Days

| Finding | Files | Required Changes | Est. Effort | Acceptance Criteria |
|---|---|---|---|---|
| `BUG-002` | `Mirror.Inference.csproj`, `QnnInferenceBackend.cs`, `DirectMlInferenceBackend.cs` | Add `Microsoft.ML.OnnxRuntime.DirectML` & `.QNN`, fix EP calls (`"QNN"`, `AppendExecutionProvider_DML(0)`), log init exceptions | 2–4 hrs | DirectML initializes on GTX 1650 / UHD 710; QNN ready for ARM64 test |
| `BUG-010` | `PatternDetector.cs`, `TrackingCoordinator.cs:311` | Pass `recalibrated_thresholds` and `UserBaseline` into `EvaluateRules` | 2 hrs | Integration test proves +15% bump changes trigger threshold |
| `BUG-011` | `CopilotFactChecker.cs` | Set `discrepancies.Count == 0`; add metric/app/unit binding checks | 3 hrs | Swapped-metric test (`Dev=120m`, output `"Comm=120m"`) fails validation |
| `BUG-015` | `Mirror.Persistence.csproj`, `Mirror.Platform.csproj` | Update `Microsoft.Data.Sqlite` / `SQLitePCLRaw` & `System.Text.Json` to patched 8.0.x versions | 1 hr | `dotnet list package --vulnerable` reports 0 High vulns in `src/` |
| `BUG-016` | `AppServices.cs`, `scripts/*.ps1` | Replace `D:\MIRROR` with `$PSScriptRoot` / `AppContext.BaseDirectory`; fix `package-arm64.ps1 --self-contained true`; add `--db-path` CLI arg | 2 hrs | Fresh clone in another directory builds, tests, and runs cleanly |

## Phase C: Medium-Term — 1 to 2 Weeks

| Finding | Files | Required Changes | Est. Effort | Acceptance Criteria |
|---|---|---|---|---|
| `BUG-001` | `Mirror.LLM.csproj`, `AiHubModelRuntime.cs` | Wire `Microsoft.ML.OnnxRuntimeGenAI` with real quantized SLM weights + tokenizer (or QNN GenAI on Snapdragon) | 3–5 days | Real token streaming from local weights offline |
| `BUG-003` | `Mirror.Persistence` | Evaluate `SQLitePCLRaw.bundle_e_sqlcipher` + DPAPI-protected key for true at-rest DB encryption | 2–3 days | `mirror.db` unreadable by standard SQLite without key |
| `BUG-005` | `ml/qualcomm/` | Add real `qai_hub` compile + profile script targeting Snapdragon X Elite | 1–2 days | Real `qai_hub` job IDs and profiling artifacts in repo |
| `BUG-013` | `WalletService.cs` | Full transactional backup/restore across all tables | 1 day | Lossless round-trip across all tables |
