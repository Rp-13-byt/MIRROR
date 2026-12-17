# 04 — Functional Verification & Test Execution Report

## Summary of Executed Checks

| Test / Check | Command | Exit Code | Result |
|---|---|---|---|
| Full Hackathon Validator | `powershell -ExecutionPolicy Bypass -File scripts/hackathon-validate.ps1` | 0 | 8/8 `[PASS]` (Debug, isolated per-suite test execution) |
| Release Solution Tests | `dotnet test Mirror.sln -c Release --no-restore --verbosity minimal` | **1** | **115/116 passed, 1 FAILED** (`PrivacyAuditService_PassesOnAllMirrorAssemblies`) |
| Static Privacy Audit | `powershell -ExecutionPolicy Bypass -File scripts/privacy-audit.ps1` | 0 | PASS (note: script hardcodes `D:\MIRROR\src`) |
| Dependency Audit | `powershell -ExecutionPolicy Bypass -File scripts/dependency-audit.ps1` | 0 | PASS (checks direct XML PackageReferences only) |
| NuGet Vulnerability Scan | `dotnet list Mirror.sln package --vulnerable --include-transitive` | 0 | High-severity transitive vulns found (see `09_PRIVACY_SECURITY_AUDIT.md`) |
| ONNX FP32 + QDQ Live Inference | Python `onnxruntime 1.29.0` (`CPUExecutionProvider`, 500 iters) | 0 | Both models valid; outputs vary meaningfully; P50 `0.0249 ms` / `0.0284 ms` |
| SQLite Header Inspection | Read first 16 bytes of `%LOCALAPPDATA%\Mirror\mirror.db` | 0 | `SQLite format 3\0` (plaintext, NOT encrypted) |

## Key Functional Findings

### Working (Verified via Execution / Automated Tests / Source)
- **Foreground window hook**: `ForegroundWindowMonitor` uses `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` + 1s watchdog timer. No window titles or URLs read.
- **Process name resolution**: `ProcessResolver` returns sanitized process name via `PrivacyGuard.SanitizeProcessName`.
- **SQLite WAL persistence**: `SqliteConnectionFactory` sets `journal_mode=WAL`, `synchronous=NORMAL`, `foreign_keys=ON`, `busy_timeout=5000`.
- **Adaptive baseline math**: `AdaptiveBaselineService` implements rolling window median + sample std dev (`n-1`) with strict `SampleCount < 7` gate (`DomainModels.cs:97`).
- **Flow state detection**: `FlowStateDetector` detects `ActiveSeconds >= 3600` with `distractionCount == 0` and ±5 min deduplication. (Pure rule-based; does not filter by app category.)
- **Behavioral 1D-CNN ONNX model**: Both `mirror_pattern_v1.onnx` and `mirror_pattern_v1.qdq.onnx` execute cleanly on CPU.
- **`.mirrorwallet` encryption**: `AesGcmEncryptor` genuinely uses AES-256-GCM + PBKDF2-HMAC-SHA256 (100,000 iterations, 32B salt, 12B nonce, 16B tag, magic header `MIRW`).
- **Weekly PDF reporting**: `PdfReportService` generates local PDFs via QuestPDF 2026.9.0 Community license.
- **Offline voice narration**: `LocalVoiceNarrator` uses `System.Speech.Synthesis.SpeechSynthesizer` (verified local SAPI5 voices `David` and `Zira` on host).

### Broken / Partially Working / Simulated
- **Idle → Running auto-resume (`TrackingCoordinator.cs:267`)**: `CheckIdleState` returns early when `CurrentState != TrackingState.Running`, so once `Idle` is entered, it never transitions back to `Running`.
- **Delete Today's Data (`PrivacyViewModel.cs:196`)**: Calls `_repository.PruneOlderThanAsync(DateTime.Today.ToUniversalTime())`, deleting everything **before** today instead of today's data.
- **Purge All Data (`MirrorRepository.cs:462-490`)**: Deletes 8 tables and runs `VACUUM;`, but leaves `focus_sessions`, `recalibrated_thresholds`, `pattern_preferences`, `settings`, `app_category_overrides`, `app_context_mappings`, `user_contexts`, `crash_state`, and does not checkpoint/remove WAL/SHM files.
- **Active Recalibration Feedback Loop (`ThresholdRecalibrator.cs` vs `PatternDetector.cs`)**: `+15%` bump is stored in `recalibrated_thresholds`, but `PatternDetector.EvaluateRules` never reads it.
- **Ask Mirror LLM (`AiHubModelRuntime.cs:74-81`)**: `await Task.Delay(40)` stub when model file exists; always returns deterministic template string.
- **Lock/Sleep/Resume (`SessionBuilder.cs` vs `TrackingCoordinator.cs`)**: Methods exist in `SessionBuilder` but `TrackingCoordinator` never subscribes to `SystemEvents`.
- **Digital Rhythm cross-boundary splitting (`DigitalRhythmService.cs:60`)**: Attributes entire session to `StartUtc`'s hour period.
- **WinUI 3 thread marshaling (`DiagnosticsViewModel.cs:102-144`)**: Mutates `ObservableProperty` fields inside `Task.Run(...)` without `DispatcherQueue`.
- **Notifications / System Tray (`NotificationManager.cs`, `SystemTrayManager.cs`)**: `Debug.WriteLine` stub and pure event wrapper with no `Shell_NotifyIcon`.

## Verification Limitations
- GUI end-to-end clicking was **not** performed because this is a headless command session and launching `Mirror.App.exe` directly would open the user's real `%LOCALAPPDATA%\Mirror\mirror.db` (no CLI flag exists to point `AppServices.cs:29` at an isolated test database).
- Physical Snapdragon NPU / QNN HTP execution could not be tested on Intel x64 hardware.
