# 21 — Interview Demonstration Plans (3 Modes)

## Mode A — Current Windows x64 Computer (Verified Live)
- **2-Min:** Show `Win32Api.cs` (zero titles/URLs) → `TrackingCoordinator.cs` (idle recovery) → `dotnet test Mirror.sln -c Release` (all 7 suites passing) → `python ml/qualcomm/validate_model.py` + `benchmark_model.py` (`[1, 60, 10] -> [1, 5]`, 22 QDQ nodes).
- **5-Min:** Add `DatabaseKeyManager.cs` + `SqliteConnectionFactory.cs` (SQLCipher + DPAPI), `CopilotFactChecker.cs` (swapped-metric rejection + `CopilotPolicyGuard`), `AesGcmEncryptor.cs` (`.mirrorwallet`), and `PdfReportService.cs`.
- **10-Min:** Full walkthrough of `Mirror.Inference` (`DirectMlInferenceBackend` / `QnnInferenceBackend` / `CpuInferenceBackend`), `ThresholdRecalibrator` + `PatternDetector` loop, and `ml/qualcomm/discover_devices.py` (`qai_hub` SDK).

## Mode B — Snapdragon Windows ARM64 Computer (Pending Hardware)
1. Publish ARM64: `powershell -ExecutionPolicy Bypass -File scripts/package-arm64.ps1`.
2. Ensure `QnnHtp.dll` and QNN EP native binaries are present in output.
3. Run with `--db-path %TEMP%\mirror_demo.db`.
4. Verify `InferenceBackendManager.ActiveBackendKind == Qnn` and capture ORT profiling JSON confirming `QNNExecutionProvider` node placement.

## Mode C — Backup Demonstration (If Live App Unavailable)
- Walk through `audit/remediation/16_AUTOMATED_TEST_REPORT.md`, `ml/qualcomm/model_metadata.json`, `ml/benchmark_*.json`, and source files directly.
