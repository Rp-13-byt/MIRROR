# 17 — Qualcomm Interview Technical Brief (Evidence-Grounded)

## Core System Reality
MIRROR is a **privacy-first, offline Windows 11 WinUI 3 digital wellbeing companion** built on .NET 8 across 11 source projects and 7 test projects. It captures coarse foreground process transitions via Win32 (`SetWinEventHook`, `GetLastInputInfo`), stores them in local SQLite WAL, computes deterministic analytics (flow state, 14-day median±2σ baseline, 24h digital rhythm, session structure archetypes), runs a genuine **20.8 KB FP32 / 13.9 KB static INT8 QDQ 1D-CNN ONNX model** (`[1, 60, 10] -> [1, 5]`) on CPU fallback, provides a **deterministic grounded Q&A engine** ("Ask Mirror") with clinical keyword refusal, exports **AES-256-GCM `.mirrorwallet` backups**, generates **QuestPDF weekly reports**, and narrates summaries with **local `System.Speech` voices**.

---

## Claims I Can Safely Make During the Interview
- "MIRROR enforces zero content capture at the Win32 layer — `Win32Api.cs` uses only `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)`, `GetForegroundWindow`, `GetWindowThreadProcessId`, `GetLastInputInfo`, and `GetTickCount`, with zero `GetWindowText`, clipboard, keyboard, or screenshot APIs."
- "All production source projects have zero `HttpClient`, `WebClient`, `Socket`, or telemetry SDK references — verified by static scans and dependency audits."
- "MIRROR ships a real PyTorch-trained 1D-CNN exported to both FP32 ONNX (20.8 KB) and static INT8 QDQ ONNX (13.9 KB, 7 `QuantizeLinear` + 15 `DequantizeLinear` nodes) consuming `[1, 60, 10]` normalized behavioral sequences and outputting 5-class logits."
- "On an Intel Pentium Gold G7400 CPU using ONNX Runtime 1.29.0, the behavioral model executes in ~0.025–0.028 ms P50 (~31.7k–35.6k QPS)."
- "The current `InferenceBackendManager` cleanly falls back to CPU ONNX Runtime when QNN and DirectML providers are unavailable."
- "Ask Mirror uses `LocalQueryPlanner` and `MirrorCopilotContext` so responses are grounded in pre-approved local SQLite aggregates with zero free-form SQL, plus a regex-based non-clinical policy guard (`CopilotPolicyGuard`)."
- "Wellbeing Wallet (`.mirrorwallet`) archives genuinely use AES-256-GCM with PBKDF2-HMAC-SHA256 (100,000 iterations, random 32-byte salt, random 12-byte nonce, 16-byte tag)."
- "Weekly reports (QuestPDF 2026.9.0 Community) and voice briefings (`System.Speech`) operate 100% locally offline."
- "Adaptive baseline logic uses a 14-day rolling median and sample standard deviation (`n-1`) with a strict Day 7 (`SampleCount < 7`) learning phase gate."

## Claims I Must Not Make Without Additional Evidence
- Do NOT claim Ask Mirror currently runs `Qwen2.5-0.5B-Instruct` or any live local LLM (`AiHubModelRuntime.cs:77` has a `Task.Delay(40)` stub and returns deterministic text).
- Do NOT claim physical Qualcomm Hexagon NPU / QNN HTP execution was verified (`Mirror.Inference.csproj` lacks `Microsoft.ML.OnnxRuntime.QNN`, `QnnInferenceBackend.cs:42` uses `"QnnExecutionProvider"`, and no Snapdragon PC was tested).
- Do NOT claim DirectML GPU execution currently works (`Microsoft.ML.OnnxRuntime.DirectML` is not referenced).
- Do NOT claim `1.42 ms` NPU latency, `18.7 ms` CPU latency, `140 mW` NPU power, `2,800 mW` CPU power, `13.2x` speedup, `20x` power savings, `<0.2%` daily battery impact, `68 ms` TTFT, or `42.5 tokens/sec` are measured results.
- Do NOT claim the live SQLite database (`mirror.db`) is encrypted with DPAPI or SQLCipher (it is plaintext `SQLite format 3\0`).
- Do NOT claim `ml/qualcomm/*.py` scripts call Qualcomm AI Hub APIs (`qai_hub` is never imported).
- Do NOT claim `CopilotFactChecker` mathematically eliminates all hallucinations (it uses a flat numeric regex HashSet with a `<=1` discrepancy tolerance).
- Do NOT claim 100% of tests pass in Release solution mode until `ClassifiedSessionBlock.Title` is renamed (currently 115/116 in Release, 116/116 in isolated Debug).
- Do NOT claim the 1D-CNN achieves 100% real-world accuracy (it was trained and evaluated only on synthetic uniform-random data in `ml/generate_dataset.py`).
- Do NOT claim the "+15% recalibration" currently alters live pattern detection (it persists to `recalibrated_thresholds`, which `PatternDetector.EvaluateRules` does not yet read).

---

## 75 Project-Specific Technical Interview Questions & Code-Grounded Answers

### A. Architecture & Product Design (1–10)
1. **Why is MIRROR suitable for on-device AI?** Behavioral telemetry is deeply personal; processing locally avoids cloud surveillance (`Win32Api.cs`, `PrivacyEnforcementGate.cs`).
2. **Why would this project benefit from Snapdragon hardware in production?** Continuous background inference and future local SLM reasoning benefit from low-power Hexagon HTP offload while keeping CPU cores free.
3. **How is the solution structured?** 11 `src/` projects (`Core`, `Security`, `Persistence`, `Tracking`, `Analytics`, `Inference`, `LLM`, `Voice`, `Reporting`, `Platform`, `App`) + 7 `tests/` projects in `Mirror.sln`.
4. **Which parts are rule-based vs ML?** `FlowStateDetector`, `SessionStructureClassifier`, `DigitalRhythmService`, `AdaptiveBaselineService`, `PatternDetector`, and `CopilotPolicyGuard` are rule/stat-based; `mirror_pattern_v1*.onnx` is a PyTorch 1D-CNN; `AiHubModelRuntime` is currently a deterministic template with a pluggable SLM interface.
5. **What happens when rule and ML signals disagree?** `PatternFusionEngine.FuseSignals` keeps the rule engine authoritative; ML-only detections return `null` and increment `_modelOnlyCount` for diagnostics.
6. **How is DI wired in WinUI 3?** `AppServices.Initialize()` builds a `Microsoft.Extensions.DependencyInjection` `ServiceProvider` registering repositories, tracking, analytics, security, inference, reporting, voice, LLM, and ViewModels.
7. **Where is the live database stored?** `AppServices.cs:29` uses `%LOCALAPPDATA%\Mirror\mirror.db` (note: `SqliteConnectionFactory.cs:26` defaults to `Mirror\Data\mirror.db` if constructed with no argument).
8. **How do you prevent UI freezes during startup?** `AppServices.cs:108` initializes `IInferenceBackendManager` in `Task.Run(...)` off the UI thread.
9. **Which parts of the codebase should I confirm personal ownership of before the interview?** Confirm your authorship of `ml/train.py`, `ml/quantize_qdq.py`, `Mirror.Analytics`, `Mirror.LLM.Copilot`, and the submission scripts/docs.
10. **What are the top limitations of the current prototype?** Layer 2 LLM is a deterministic template (not live Qwen2.5), QNN/DirectML NuGet packages aren't bundled, SQLite DB is plaintext (only `.mirrorwallet` is encrypted), and the model is trained on synthetic data only.

### B. Windows Activity Tracking & Persistence (11–22)
11. **How does foreground tracking work?** `ForegroundWindowMonitor` registers `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` with `WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS` plus a 1s watchdog timer calling `GetForegroundWindow()`.
12. **Does MIRROR ever read window titles or URLs?** No. `Win32Api.cs` has zero `GetWindowText`, UIAutomation, or browser-hook declarations.
13. **How are process names resolved safely?** `ProcessResolver.ResolveProcessName` calls `Process.GetProcessById(pid).ProcessName` and sanitizes it via `PrivacyGuard.SanitizeProcessName`.
14. **How is idle time measured?** `IdleDetector` calls Win32 `GetLastInputInfo` and subtracts `dwTime` from `GetTickCount()`.
15. **Is there a bug in idle recovery?** Yes: `TrackingCoordinator.CheckIdleState` (`:267`) returns early when `CurrentState != TrackingState.Running`, preventing automatic transition back from `Idle` to `Running`.
16. **How are sessions persisted?** `SessionBuilder` emits `SessionCompleted`, `IdlePeriodCompleted`, and `AppSwitched` events; `TrackingCoordinator` persists them via `IMirrorRepository`.
17. **What happens on lock/sleep/resume?** `SessionBuilder` has `OnSessionLockStateChanged` and `OnSystemSleepStateChanged`, but `TrackingCoordinator` does not yet subscribe to `SystemEvents`.
18. **How is SQLite configured?** `SqliteConnectionFactory.cs:45-48` sets `journal_mode=WAL`, `synchronous=NORMAL`, `foreign_keys=ON`, `busy_timeout=5000`.
19. **What schema migrations exist?** `DatabaseMigrator` runs migrations v1 (`activity_sessions`, `idle_periods`, `app_switch_events`, `pattern_events`, `daily_metrics`, `settings`, `app_category_overrides`), v2 (`flow_state_sessions`, `adaptive_baselines`, `pattern_feedback`, `recalibrated_thresholds`), and v3 (`focus_sessions`, `user_contexts`, `app_context_mappings`, `pattern_preferences`, `crash_state`).
20. **Is the SQLite database encrypted?** No — verified `SQLite format 3\0` header on `%LOCALAPPDATA%\Mirror\mirror.db`. Only `.mirrorwallet` exports are encrypted.
21. **Does `PurgeAllDataAsync` delete everything?** Currently it deletes 8 tables and runs `VACUUM;`, missing `focus_sessions`, `recalibrated_thresholds`, `pattern_preferences`, `settings`, `app_category_overrides`, `app_context_mappings`, `user_contexts`, `crash_state`, and WAL checkpointing.
22. **What bug exists in `DeleteTodayDataAsync`?** `PrivacyViewModel.cs:196` calls `PruneOlderThanAsync(DateTime.Today.ToUniversalTime())`, deleting prior days instead of today.

### C. Behavioral Analytics & Personalization (23–32)
23. **How does `FlowStateDetector` work?** Rule-based: checks `ActiveSeconds >= 3600`, zero distracting switches (`distractionCount == 0`), and deduplicates by `AppKey` within ±5 minutes.
24. **Does `FlowStateDetector` filter by category?** No — despite README wording, it checks duration and switches across any app.
25. **How does `AdaptiveBaselineService` calculate thresholds?** Computes rolling-window median and sample std dev (`n-1` denominator); `ThresholdUpper = MedianValue + 2 * StdDev` (`DomainModels.cs:100`).
26. **How does the Day 7 learning gate work?** `AdaptiveBaseline.IsLearningPhase => SampleCount < 7`; `IsExceedingBaseline` returns `false` during learning.
27. **How does `DigitalRhythmService` segment the day?** Morning `06–12`, Afternoon `12–18`, Evening `18–23`, Late Night `23–06`. Currently assigns each session by `StartUtc` hour without splitting cross-boundary sessions.
28. **How are session archetypes classified?** `SessionStructureClassifier` uses deterministic thresholds on `SessionFingerprint` (switch rate/min, reopens, interruptions, active ratio, duration, unique apps) to emit `ReopenHeavy`, `SwitchHeavy`, `Fragmented`, `LongForm`, `Focused`, or `Mixed`.
29. **How does active feedback recalibration work?** `ThresholdRecalibrator.RecalibrateThresholdAsync` bumps the stored threshold by `Math.Ceiling(currentVal * 1.15)` and persists to `pattern_feedback` and `recalibrated_thresholds`.
30. **Does recalibration currently change live detections?** Not yet — `PatternDetector.EvaluateRules` reads `UserSettings`, not `recalibrated_thresholds`, and `TrackingCoordinator.cs:311` passes `null` for `baseline`.
31. **What are the default thresholds in `ThresholdRecalibrator`?** HighSwitch: `10`, ExtendedSession: `45` min, LateNight: `45` min, RapidReopen: `4`.
32. **How does `FeatureExtractor` build `[1, 60, 10]`?** Splits a 60-minute UTC window into 60 1-minute bins and extracts 10 normalized `[0, 1]` features per minute.

### D. Behavioral AI Model & ONNX (33–45)
33. **What are the 10 input features?** (0) active seconds, (1) switch count, (2) unique apps, (3) reopen count, (4) longest session sec, (5) top app share, (6) Shannon entropy, (7) late night binary flag, (8) single app ratio, (9) category diversity.
34. **What is the model architecture?** `MirrorPatternCNN` in `ml/train.py`: `Conv1d(10→32, k=3, p=1) → ReLU → Conv1d(32→32, k=3, p=1) → ReLU → AdaptiveAvgPool1d(1) → Linear(32→16) → ReLU → Linear(16→5)`.
35. **What are the exact ONNX tensor names and shapes?** Input: `behavioral_sequence` `[1, 60, 10]` float32; Output: `pattern_logits` `[1, 5]` float32. (Docs erroneously say `activity_sequence`, `pattern_probabilities`, `[1, 4]`.)
36. **What are the 5 output classes?** `NORMAL`, `HIGH_SWITCHING`, `EXTENDED_SESSION`, `RAPID_REOPEN`, `LATE_NIGHT_OR_SCROLL_LIKE`.
37. **How big are the ONNX models?** FP32: 20,780 bytes (20.3 KB); QDQ INT8: 13,867 bytes (13.5 KB). (Docs erroneously say 180 KB.)
38. **Is the QDQ model genuinely INT8 quantized?** Yes: verified 7 `QuantizeLinear` and 15 `DequantizeLinear` nodes in `mirror_pattern_v1.qdq.onnx` (30 total nodes vs 11 in FP32).
39. **How was quantization calibrated?** `ml/quantize_qdq.py` runs `onnxruntime.quantization.quantize_static` with `QuantFormat.QDQ`, `QInt8` activations/weights, and 100 samples from `ml/dataset.npz`.
40. **How was the model trained?** PyTorch `Adam(lr=0.001, weight_decay=1e-4)`, `CrossEntropyLoss`, 25 epochs, batch size 32, 70/15/15 split on 2,000 synthetic sequences.
41. **Why is test accuracy 1.0000?** Because `ml/generate_dataset.py` uses linearly separable uniform-random archetype generators with tiny Gaussian noise (`σ=0.02`).
42. **How does AI abstention work?** `InferenceBackendManager.PredictAsync` checks `result.Confidence < AbstentionThreshold` (`0.60f`) and marks `IsUncertain = true` with `BehavioralPatternType.Uncertain`.
43. **How fast does the model run on CPU?** Measured on Intel Pentium G7400 (ORT 1.29.0, 20 warmup + 500 iters): FP32 P50 `0.0249 ms` (`35,583 QPS`), QDQ P50 `0.0284 ms` (`31,658 QPS`).
44. **Does QDQ run slightly slower on CPU than FP32?** Yes (`0.0284` vs `0.0249 ms`), which is expected on x64 CPU without INT8/HTP kernel acceleration due to QDQ overhead.
45. **Why does `rapid_reopen` sometimes confuse with `late_night`?** On an out-of-distribution hand-crafted vector where `reopens=1.0`, logits for class 3 (`12.883`) and class 4 (`13.474`) are close because `late_night` synthetic data also has `reopens ∈ [0.4, 0.8]`.

### E. Qualcomm QNN, DirectML & AI Hub (46–56)
46. **How does `InferenceBackendManager` choose a backend?** Tries `QnnInferenceBackend` (QDQ model) → `DirectMlInferenceBackend` (FP32) → `CpuInferenceBackend` (FP32).
47. **What prevents QNN EP from working today?** `Mirror.Inference.csproj` references only `Microsoft.ML.OnnxRuntime 1.19.2` (no `Microsoft.ML.OnnxRuntime.QNN`, no `QnnHtp.dll`), and `QnnInferenceBackend.cs:42` calls `AppendExecutionProvider("QnnExecutionProvider", ...)` instead of `"QNN"`.
48. **What prevents DirectML EP from working today?** Missing `Microsoft.ML.OnnxRuntime.DirectML` package and `DirectML.dll`; uses `"DmlExecutionProvider"` instead of `AppendExecutionProvider_DML(0)`.
49. **How would you prove real NPU execution on Snapdragon?** Use `Microsoft.ML.OnnxRuntime.QNN` with `"QNN"` and `backend_path="QnnHtp.dll"`, enable ORT profiling JSON, verify nodes execute on `QNNExecutionProvider` with `enable_cpu_fallback=0`, and record hardware specs.
50. **What does `ml/qualcomm/discover_model.py` actually do?** Reads `model_metadata.json`, checks `platform.machine()`, and scans `ml/models/` for `.onnx` files — it does NOT call `qai_hub`.
51. **What does `ml/qualcomm/validate_model.py` actually do?** Runs a random `[1, 60, 10]` tensor through `CPUExecutionProvider` and prints shapes — no QNN op-support validation.
52. **Is `qai-hub` used anywhere in the repo?** No — although `qai-hub 0.55.0` is installed in Python, zero repo files import it.
53. **Why did `ml/benchmark_*.json` list `AzureExecutionProvider`?** Because `onnxruntime 1.29.0` in Python reports `['AzureExecutionProvider', 'CPUExecutionProvider']` as available providers.
54. **What is wrong with `AiHubModelRuntime.DetectExecutionBackend()`?** It checks `RuntimeInformation.OSArchitecture == Architecture.Arm64` and assumes Qualcomm Snapdragon NPU without probing QNN or hardware.
55. **What is wrong with `DiagnosticsViewModel.cs:133`?** It hardcodes `"140 mW steady NPU draw vs 2,800 mW CPU (20x power saving)"` into benchmark output regardless of hardware.
56. **Where does the README's `18.70 ms` CPU benchmark come from?** Unknown / no raw artifact in repo; contradicts our live CPU measurement (`0.025 ms`) by ~750x.

### F. Ask Mirror LLM, Grounding & Safety (57–65)
57. **Is Ask Mirror a real LLM?** No — `Mirror.LLM.csproj` has zero NuGet packages and `AiHubModelRuntime.cs:74-81` runs `await Task.Delay(40)` as a stub before calling `CopilotResponseValidator.GenerateDeterministicGroundedResponse`.
58. **How does `LocalLlmService` work?** Builds a RAG prompt from 4 hours of SQLite data, discards it, and returns a deterministic `switch` template.
59. **How does `LocalQueryPlanner` protect data?** Maps classified `CopilotIntent` to approved repository aggregate queries (`MirrorCopilotContext`) — zero free-form SQL.
60. **How does `CopilotFactChecker` work?** Regex-extracts numbers (`\b\d+(\.\d+)?\b`) and verifies each exists in a flat `HashSet<string>` of context values + `proseNumbers`, passing if `discrepancies.Count <= 1`.
61. **What hallucination can bypass `CopilotFactChecker`?** Swapped metrics (e.g., Dev=120m, Comm=60m, output="Comm=120m") and a single fabricated number (`Count <= 1`).
62. **How does `CopilotPolicyGuard` enforce non-clinical ethics?** Regex matches clinical terms (`adhd`, `depression`, `burnout`, `anxiety`, `addiction`, `diagnose`, `dopamine`, `trauma`, `stressed out`) and returns an objective metrics refusal.
63. **How can `CopilotPolicyGuard` be bypassed?** Synonyms, misspellings, or indirect phrasing not matching the regex list.
64. **What does `PromptInjectionTests` actually prove?** Only that `CopilotPromptBuilder.BuildPrompt` wraps input inside `<USER_QUERY>` tags and `QuestionClassifier` flags explicit `"ADHD"` queries.
65. **How would you upgrade Ask Mirror to a real local SLM?** Add `Microsoft.ML.OnnxRuntimeGenAI` (or QNN GenAI on Snapdragon), bundle/download verified quantized `Qwen2.5-0.5B-Instruct` ONNX weights + tokenizer, stream real tokens, and bind numeric validation to `(metric, value, unit)`.

### G. Security, Testing, Voice, Reporting & Deployment (66–75)
66. **How does `.mirrorwallet` encryption work?** `AesGcmEncryptor.cs` uses AES-256-GCM, PBKDF2-HMAC-SHA256 (100,000 iterations), 32B random salt, 12B random nonce, 16B tag, magic header `MIRW`.
67. **What are `.mirrorwallet`'s current gaps?** `ImportWalletAsync` restores only 4 tables (omits settings, switches, idle, focus, feedback, thresholds), lacks a wrapping transaction, and PBKDF2 could be bumped to 600k iterations per OWASP.
68. **Why does `Mirror.Privacy.Tests` pass in `scripts/test.ps1` but fail in `dotnet test Mirror.sln -c Release`?** `PrivacyAuditService` scans `AppDomain.CurrentDomain.GetAssemblies()`. When `Mirror.Analytics` is loaded, `ClassifiedSessionBlock.Title` triggers `ForbiddenFieldGuard` (`"Title"`).
69. **What transitive NuGet vulnerabilities were found?** `SQLitePCLRaw.lib.e_sqlite3 2.1.6` (High, `GHSA-2m69-gcr7-jv3q`) and `System.Text.Json 8.0.0` (High) in production projects.
70. **How does `LocalVoiceNarrator` work?** Wraps `System.Speech.Synthesis.SpeechSynthesizer` (`SpeakAsync`, `Pause`, `Resume`, `Stop`) using installed local SAPI5 voices (`David`, `Zira`).
71. **How does `PdfReportService` work?** Uses `QuestPDF 2026.9.0` Community license to generate weekly reports locally from SQLite.
72. **Are Windows notifications / tray icon implemented?** `NotificationManager` calls `Debug.WriteLine` only; `SystemTrayManager` is an event wrapper without `Shell_NotifyIcon`.
73. **What blocks clean builds from a fresh clone?** Hardcoded `D:\MIRROR` paths in `AppServices.cs:105`, `privacy-audit.ps1`, `build.ps1`, `launch.ps1`, and `package-*.ps1`.
74. **What is wrong with `scripts/package-arm64.ps1`?** Logs "self-contained" while passing `--self-contained false`, contradicting `win-arm64.pubxml`.
75. **How did you run `Mirror.App` audits safely?** We did not modify or overwrite the user's personal `%LOCALAPPDATA%\Mirror\mirror.db` (inspected only its 16-byte header to prove plaintext SQLite) and used isolated tests/Python scripts for runtime evidence.
