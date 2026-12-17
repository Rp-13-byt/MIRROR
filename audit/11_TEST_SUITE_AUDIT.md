# 11 — Automated Test Suite Integrity Audit

## Execution Results

| Mode | Command | Passed | Failed | Skipped | Total |
|---|---|---|---|---|---|
| Debug (per-project isolated via `scripts/test.ps1`) | `powershell -ExecutionPolicy Bypass -File scripts/test.ps1` | **116** | **0** | 0 | 116 |
| Release (full solution `dotnet test Mirror.sln -c Release`) | `dotnet test Mirror.sln -c Release --no-restore --verbosity minimal` | **115** | **1** | 0 | 116 |

### Per-Suite Breakdown (Release)
- `Mirror.Core.Tests`: 5/5 passed (7 ms)
- `Mirror.Analytics.Tests`: 24/24 passed (164 ms)
- `Mirror.Inference.Tests`: 3/3 passed (4 s)
- `Mirror.Tracking.Tests`: 14/14 passed (29 ms)
- `Mirror.AI.Tests`: 27/27 passed (272 ms)
- `Mirror.Persistence.Tests`: 12/12 passed (1 s)
- `Mirror.Privacy.Tests`: **30/31 passed, 1 FAILED** (1 s)
  - Failed test: `Mirror.Privacy.Tests.PrivacyEnforcementGateTests.PrivacyAuditService_PassesOnAllMirrorAssemblies`
  - Error: `Type 'Mirror.Analytics.ClassifiedSessionBlock' in assembly 'Mirror.Analytics' exposes forbidden property/field: 'Title'`

### Root Cause of Debug vs. Release Discrepancy
`PrivacyAuditService.PerformAudit()` scans `AppDomain.CurrentDomain.GetAssemblies()`. When `Mirror.Privacy.Tests` runs alone (`scripts/test.ps1`), `Mirror.Analytics` has not been loaded into the `AppDomain`, so the test passes by accident! When run in `dotnet test Mirror.sln -c Release` (or inside the real WinUI 3 app), `Mirror.Analytics` is loaded and the test **fails**.

## Test Quality & Coverage Gaps
- **Genuine tests**: `InferenceBackendTests` loads real ONNX models and validates probability sums; `DatabaseMigrationTests` / `MirrorRepositoryTests` / `ExportServiceTests` / `PdfReportServiceTests` run real SQLite & QuestPDF.
- **Missing tests**:
  - Zero tests for QNN EP or DirectML EP initialization failures/success.
  - Zero tests for `CopilotFactChecker` swapped-metric hallucinations (e.g., Dev=120m, Comm=60m, output="Comm=120m").
  - Zero tests for `TrackingCoordinator` idle-to-active transition (which would have caught the stuck-in-`Idle` bug).
  - Zero tests for `PrivacyViewModel.DeleteTodayDataAsync` (which would have caught the inverted `PruneOlderThanAsync` bug).
  - Zero tests for `ThresholdRecalibrator` actually affecting `PatternDetector` (which is currently disconnected).
  - Zero UI / ViewModel / end-to-end tests.
