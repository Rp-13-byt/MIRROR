# 18 — Live Interview Demo Checklist

## Crucial Context
Because this audit host (and likely your interview laptop unless Qualcomm provides a Snapdragon X Elite device) is **x64 without a physical Hexagon NPU**, **DO NOT claim live NPU execution during the demo**. Show CPU execution truthfully and walk through the INT8 QDQ model artifacts and QNN integration code transparently.

---

## 2-Minute Demo (Safe, Verified Core)
1. **Problem & Privacy Architecture (20s)** — Show `src/Mirror.Tracking/Win32Api.cs` (only `SetWinEventHook`, `GetLastInputInfo`; zero `GetWindowText`/keystrokes).
2. **Real-Time Tracking & Analytics (35s)** — Show Overview / Timeline (with Demo Mode or live tracking), highlight Flow-State rule (`FlowStateDetector.cs`) and 14-day Adaptive Baseline (`AdaptiveBaselineService.cs`, Day 7 gate).
3. **Behavioral ONNX Model (35s)** — Run `python ml/qualcomm/validate_model.py` or `python ml/qualcomm/benchmark_model.py` in terminal to show real `[1, 60, 10] -> [1, 5]` ONNX inference on `mirror_pattern_v1.qdq.onnx` (7 `QuantizeLinear` + 15 `DequantizeLinear` nodes).
4. **Grounded Ask Mirror & Safety Guard (30s)** — Show `CopilotPage` ("Summarize today" + Evidence Drawer + "Am I burned out?" non-clinical refusal). Explicitly describe Layer 2 as a **deterministic grounded engine with a pluggable runtime seam (`IAiHubModelRuntime`)** ready for local SLM weights.

## 5-Minute Demo (Adds Privacy, Wallet & PDF)
- Everything in 2-min demo, plus:
- **Trends & Digital Rhythm (`TrendsPage`)** — 14-day median ± 2σ envelope + 4-period rhythm.
- **Encrypted Wellbeing Wallet (`SettingsPage`)** — Export `.mirrorwallet` (AES-256-GCM + PBKDF2 100k iterations in `AesGcmEncryptor.cs`).
- **Weekly PDF & Offline Voice** — Generate QuestPDF report (`PdfReportService.cs`) and trigger `System.Speech` narration (`LocalVoiceNarrator.cs`).
- **Offline Air-Gap Check** — Toggle Wi-Fi off / Airplane mode and show Ask Mirror, Timeline, ONNX inference, Voice, and PDF all work 100% locally.

## 10-Minute Technical Deep-Dive (For Principal Engineers)
- Walk through `Mirror.sln` 11-project separation of concerns.
- Show `FeatureExtractor.cs` (`[1, 60, 10]` min-by-min vector) matching `ml/generate_dataset.py` and `ml/train.py` (`MirrorPatternCNN`).
- Inspect `mirror_pattern_v1.qdq.onnx` ops (22 QDQ nodes) and explain how `InferenceBackendManager` attempts QNN -> DirectML -> CPU.
- Walk through `LocalQueryPlanner` -> `MirrorCopilotContext` -> `CopilotFactChecker` -> `CopilotPolicyGuard`, and candidly note current limitations (deterministic Layer 2, x64 CPU fallback on non-Snapdragon host, plaintext SQLite at rest vs encrypted `.mirrorwallet` export).

## Do NOT Include in Live Demo
- Do NOT click `Delete Today's Data` (`PrivacyViewModel.cs:196` has inverted date logic until fixed).
- Do NOT click `Run Comparative Hardware Benchmark` on `DiagnosticsPage` without fixing thread marshaling and removing the hardcoded `140 mW` string first.
- Do NOT claim `1.42 ms` NPU or `Qwen2.5-0.5B` live token generation.
