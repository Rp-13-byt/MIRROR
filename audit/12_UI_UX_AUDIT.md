# 12 — WinUI 3 UI, Reporting & Voice Audit

## UI Views Discovered (`src/Mirror.App/Views/`)
1. `OverviewPage.xaml` — Today's metrics, flow state card, focus timer, voice summary button.
2. `CopilotPage.xaml` — "Ask Mirror" chat, quick chips, evidence drawer toggle, refusal badge.
3. `TimelinePage.xaml` — Live foreground session + chronological session blocks.
4. `PatternsPage.xaml` — Detected behavioral patterns + "This isn't accurate" recalibration.
5. `TrendsPage.xaml` — 7-day breakdown, adaptive baseline envelope, digital rhythm.
6. `PrivacyPage.xaml` — Data inventory counts, integrity check, CSV/JSON export, Delete Today, Nuclear Purge.
7. `DiagnosticsPage.xaml` — Dual-AI architecture inspector + "Run Comparative Hardware Benchmark".
8. `SettingsPage.xaml` — Tracking modes, excluded apps, pause presets, thresholds, wallet export/import, PDF export.

## Confirmed UI / ViewModel Defects (Source-Verified)
1. **`DiagnosticsViewModel.cs:102-144`**: `RunBenchmarkAsync` updates `ObservableProperty` values inside `Task.Run(...)` without dispatching back to the WinUI `DispatcherQueue` — risk of `RPC_E_WRONG_THREAD` at runtime.
2. **`DiagnosticsViewModel.cs:27,42-54,133-134`**: Hardcodes `"0.04 ms"`, `"Qwen2.5-0.5B-Instruct (Qualcomm AI Hub)"`, `"INT4 HTP Optimized"`, `"Air-Gapped: 0 Sockets Open"`, `"140 mW steady NPU draw vs 2,800 mW CPU"`, and `"100% Deterministic (Zero Hallucination)"`.
3. **`CopilotViewModel.cs:63`**: Initializes `_activeBackend = "Qualcomm Snapdragon NPU (QNN EP)"` on x64 PCs until the first query executes.
4. **`PrivacyViewModel.cs:191-196`**: `DeleteTodayDataAsync` calls `PruneOlderThanAsync(DateTime.Today.ToUniversalTime())` — deletes **prior** days instead of today!
5. **`PrivacyViewModel.cs:220-222`**: If `TotalRecordCount > 0` after `PurgeAllDataAsync` (e.g., `focus_sessions` not deleted), still sets `IsActionSuccessful = true`.

## Supporting Features
- **Voice (`Mirror.Voice/LocalVoiceNarrator.cs`)**: Uses local `System.Speech.Synthesis.SpeechSynthesizer` (verified SAPI5 voices `Microsoft David Desktop` and `Microsoft Zira Desktop` installed on host). Asynchronous (`SpeakAsync`), non-blocking, offline.
- **PDF Reporting (`Mirror.Reporting/PdfReportService.cs`)**: Uses `QuestPDF 2026.9.0` Community license, queries local SQLite, generates vector PDFs offline. `PdfReportServiceTests` pass.
- **GUI Automation Limitation**: Interactive WinUI 3 clicking was not executed in this headless audit session because `AppServices.cs:29` hardcodes `%LOCALAPPDATA%\Mirror\mirror.db` (the user's existing 196 KB database) with no isolated test-DB CLI option.
