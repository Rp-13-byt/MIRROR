# 16 — Documentation & Pitch Claim Audit

## Contradictions Across README, Pitch Deck, Submission Docs & Source Code

| Claim | Where Stated | Actual Code / Runtime Reality | Verdict |
|---|---|---|---|
| "Qwen2.5-0.5B-Instruct (INT4 HTP)" runs locally | `README.md:63,80`, Deck S1/S3/S5, `JUDGE_START_HERE.md:33`, `DEMO_SCRIPT.md:28` | `Mirror.LLM.csproj` has 0 NuGet pkgs; no weights exist; `AiHubModelRuntime.cs:77` has `Task.Delay(40)` stub + deterministic template | **Misleading / Simulated** |
| "1.42 ms NPU P50, 18.70 ms CPU P50, 140 mW vs 2,800 mW, 68 ms TTFT, 42.5 tok/s" | `README.md:78,126-132`, `BENCHMARK_SUMMARY.md`, `docs/BENCHMARKS.md`, Deck S1/S9 | No raw logs exist; `ml/benchmark_*.json` shows `AzureExecutionProvider` at `0.02 ms`; live CPU bench = `0.025–0.028 ms` (750x faster than claimed CPU!) | **Unsupported** |
| "Local Encrypted SQLite Database (DPAPI Key Derivation)" | `README.md:59,143`, `ARCHITECTURE_ONE_PAGER.md:23`, Deck S3, `MirrorCopilotService.cs:81` | Plaintext SQLite (`SQLite format 3\0` verified on `%LOCALAPPDATA%\Mirror\mirror.db`) | **False** |
| "116/116 Passing (100%)" (or "115" in `README_HACKATHON.md:43`) | `README.md:10,167,222`, Deck S1/S10 | Debug isolated (`scripts/test.ps1`): 116/116 pass; Release full solution: **115/116 pass, 1 FAILED** (`PrivacyAuditService_PassesOnAllMirrorAssemblies`) | **Inconsistent / Fails in Release** |
| "Qualcomm AI Hub integration (`ml/qualcomm/`)" | `README.md:176`, `README_HACKATHON.md:42` | Zero `import qai_hub` calls in `ml/qualcomm/*.py` | **Unimplemented** |
| "Active Recalibration +15% teaches Mirror personal habits" | `README.md:113`, Deck S6 | Stored in `recalibrated_thresholds` DB table, never read by `PatternDetector.EvaluateRules` | **Disconnected** |
| "Flow-state >=60m in productivity or development app" | `README.md:112`, DOCX | `FlowStateDetector.cs` checks `ActiveSeconds >= 3600` & `distractionCount == 0` with **no category filter** | **Inaccurate detail** |
| "Zero-Residue Purge (<50 ms)" | `README.md:145` | `PurgeAllDataAsync` skips 8 tables (`focus_sessions`, `recalibrated_thresholds`, etc.) and no WAL checkpoint; `DeleteTodayDataAsync` deletes *prior* days | **Broken** |
| "Layer 1 output `[1, 4]`, `activity_sequence`, `180 KB`" | `ml/qualcomm/model_metadata.json:21-23`, `docs/BENCHMARKS.md:10-11,48` | Actual ONNX: `[1, 5]`, `behavioral_sequence`, `pattern_logits`, `20.8 KB` / `13.9 KB` | **Stale docs** |
| "`submission/TECHNICAL_HIGHLIGHTS.md`" | `README.md:29`, `README_HACKATHON.md:33` | File does not exist in `submission/` | **Broken link** |
