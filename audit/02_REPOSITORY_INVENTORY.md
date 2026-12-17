# 02 — Repository & Solution Inventory

## Projects in `Mirror.sln` (11 `src/` + 7 `tests/`)

### Source Projects (`src/`)

| Project | Target Framework | Key Package Dependencies | Responsibility |
|---|---|---|---|
| `Mirror.Core` | `net8.0` | None | Domain enums, records (`ActivitySession`, `AdaptiveBaseline`, `FocusSession`, etc.), interfaces |
| `Mirror.Security` | `net8.0` | None | `AesGcmEncryptor`, `WalletService`, `PrivacyGuard`, `NetworkPolicy`, `PrivacyEnforcementGate`, `ForbiddenFieldGuard`, `ActivitySanitizer`, `PrivacyAuditService` |
| `Mirror.Persistence` | `net8.0` | `Microsoft.Data.Sqlite 8.0.10` | `SqliteConnectionFactory` (plaintext WAL), `DatabaseMigrator` (v1–v3), `MirrorRepository`, `ExportService` |
| `Mirror.Tracking` | `net8.0-windows10.0.19041.0` | (via SDK) | `Win32Api`, `ForegroundWindowMonitor`, `IdleDetector`, `ProcessResolver`, `ApplicationIdentityResolver`, `SessionBuilder`, `TrackingCoordinator` |
| `Mirror.Analytics` | `net8.0` | None | `FeatureExtractor`, `PatternDetector`, `PatternFusionEngine`, `FlowStateDetector`, `AdaptiveBaselineService`, `DigitalRhythmService`, `SessionStructureClassifier`, `ThresholdRecalibrator`, `EventReplayEngine`, `InsightExplorerService` |
| `Mirror.Inference` | `net8.0` | `Microsoft.ML.OnnxRuntime 1.19.2` | `QnnInferenceBackend`, `DirectMlInferenceBackend`, `CpuInferenceBackend`, `InferenceBackendManager`, bundled `Models/` |
| `Mirror.LLM` | `net8.0` | **None** | `LocalLlmService`, `PromptBuilder`, `Copilot/` (`AiHubModelRuntime`, `MirrorCopilotService`, `LocalQueryPlanner`, `QuestionClassifier`, `CopilotFactChecker`, `CopilotPolicyGuard`, `CopilotResponseValidator`) |
| `Mirror.Voice` | `net8.0-windows` | `System.Speech` | `LocalVoiceNarrator`, `DailyScriptGenerator` |
| `Mirror.Reporting` | `net8.0` | `QuestPDF 2026.9.0` | `PdfReportService`, `WeeklyReportData`, `WeeklyReportDocument` |
| `Mirror.Platform` | `net8.0-windows10.0.19041.0` | (Win SDK) | `StartupManager` (HKCU Run key), `NotificationManager` (Debug.WriteLine stub), `SystemTrayManager` (event wrapper) |
| `Mirror.App` | `net8.0-windows10.0.19041.0` | `Microsoft.WindowsAppSDK 1.6.241114003`, `CommunityToolkit.Mvvm 8.3.2`, `Microsoft.Extensions.DI/Hosting 8.0.1` | WinUI 3 Fluent desktop UI (`Overview`, `Copilot`, `Timeline`, `Patterns`, `Trends`, `Privacy`, `Diagnostics`, `Settings`) |

### Test Projects (`tests/`)

1. `Mirror.Core.Tests` (5 tests)
2. `Mirror.Tracking.Tests` (14 tests)
3. `Mirror.Persistence.Tests` (12 tests)
4. `Mirror.Analytics.Tests` (24 tests)
5. `Mirror.Inference.Tests` (3 tests)
6. `Mirror.Privacy.Tests` (31 tests)
7. `Mirror.AI.Tests` (27 tests)

**Total:** 116 tests across 7 test assemblies.

### ML & Qualcomm Artifacts (`ml/`)

- `ml/generate_dataset.py` — synthetic 5-class generator (2,000 samples, `[60, 10]`, uniform + `N(0, 0.02)` noise)
- `ml/dataset.npz` (3,958,437 B) — `(2000, 60, 10)` float32, 400 samples per class
- `ml/train.py` — `MirrorPatternCNN` (Conv1d 10→32→32 + AdaptiveAvgPool1d + Linear 32→16→5)
- `ml/export_onnx.py` — exports FP32 ONNX (`mirror_pattern_v1.onnx`)
- `ml/quantize_qdq.py` — static INT8 QDQ quantization (`mirror_pattern_v1.qdq.onnx`)
- `ml/models/mirror_pattern_model.pt` (22,787 B)
- `ml/models/mirror_pattern_v1.onnx` (20,780 B)
- `ml/models/mirror_pattern_v1.qdq.onnx` (13,867 B)
- `ml/qualcomm/discover_model.py`, `validate_model.py`, `benchmark_model.py` (none import `qai_hub`)
- `ml/qualcomm/model_metadata.json` (contains stale specs: `[1, 4]`, `activity_sequence`, `pattern_probabilities`)
- `ml/qualcomm/deployment_notes.md` (references nonexistent `OnnxPatternClassifier.cs`)
- `ml/benchmark_fp32.json` & `ml/benchmark_qdq.json` (historical runs: `AzureExecutionProvider`, P50 `0.02 ms`)
- `ml/metrics.json` & `ml/training_report.json` (1.0000 accuracy / macro F1 on synthetic test split)

### Automation Scripts (`scripts/`)

- `build.ps1`, `test.ps1`, `launch.ps1`, `privacy-audit.ps1`, `dependency-audit.ps1`, `hackathon-validate.ps1`, `package-arm64.ps1`, `package-x64.ps1`, `benchmark.ps1`, `generate-sbom.ps1`, `setup-dev.ps1`
- Note: `build.ps1`, `launch.ps1`, `privacy-audit.ps1`, `package-arm64.ps1`, `package-x64.ps1` contain hardcoded `D:\MIRROR\` paths.

### Submission Suite (`submission/`)

- `JUDGE_START_HERE.md`, `DEMO_SCRIPT.md`, `ARCHITECTURE_ONE_PAGER.md`, `BENCHMARK_SUMMARY.md`, `README_HACKATHON.md`
- `Mirror_Pitch_Deck.pptx` (11 slides), `Mirror_Pitch_Deck.pdf`
- `Mirror_Brief_Project_Description.docx` (29 paragraphs), `Mirror_Brief_Project_Description.pdf`
- Note: `submission/TECHNICAL_HIGHLIGHTS.md` is linked from `README.md:29` and `README_HACKATHON.md:33` — **NOT listed** in top-level `submission/` directory listing (verify missing file before interview!).
