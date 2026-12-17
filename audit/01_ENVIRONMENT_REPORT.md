# 01 — Environment Discovery Report

## Repository State

| Field | Value |
|---|---|
| Local Path | `d:\MIRROR` |
| Remote (`origin`) | `https://github.com/Rp-13-byt/MIRROR.git` |
| Branch | `main` (up to date with `origin/main`) |
| HEAD Commit | `9227dbf6300dc9f23c66bb652a509a274218586b` |
| Working Tree | Clean (no uncommitted changes at audit start) |

Recent commits:
- `9227dbf` — docs: upgrade README.md with Dual-AI architecture, Qualcomm AI Hub Copilot, benchmarks, and submission index
- `579b238` — docs(submission): update pitch deck (pptx, pdf) and project description (docx, pdf)
- `25044f5` — feat(qualcomm): complete championship edge-AI expansion, AI Hub Copilot, NPU diagnostics, and submission suite
- `b5c8d8b` — Hardening & Master Implementation: Privacy Gate, AI Abstention, Fusion Diagnostics, Focus Sessions, Data Inventory, SBOM, and Event Replay
- `644e0be` — feat: Mirror — Production-Grade On-Device Digital Wellbeing Companion for Windows 11 & Snapdragon X

## Environment Capability Matrix

| Component | Required | Available | Version | Verification Method | Limitation |
|---|---|---|---|---|---|
| OS | Windows 11 (22H2+ / 22621+) | Yes | Windows 11 Home Single Language, Build 26300 (10.0.26300, 64-bit) | `Get-CimInstance Win32_OperatingSystem` | x64 only, not ARM64 |
| CPU | Snapdragon X ARM64 (target) / x64 (fallback) | x64 fallback | Intel(R) Pentium(R) Gold G7400 (2C / 4T) | `Get-CimInstance Win32_Processor` | Not Snapdragon / ARM64 |
| RAM | 4+ GB | Yes | 7.79 GB | `Get-CimInstance Win32_ComputerSystem` | Modest for running large local LLMs |
| GPU | DirectML-compatible (optional) | Yes | Intel UHD Graphics 710 (2048 MB), NVIDIA GeForce GTX 1650 (4095 MB) | `Get-CimInstance Win32_VideoController` | No DirectML EP package bundled in app |
| Qualcomm Hexagon NPU | Snapdragon X Elite / Plus | **No** | N/A | `Get-PnpDevice` filter | **Physical NPU execution CANNOT be verified on this host** |
| Disk Space | ~1 GB | Yes | C: 3.53 GB free / D: 47.85 GB free | `Get-PSDrive` | C: drive low on free space |
| .NET SDK | 8.0+ | Yes | 8.0.406 (`D:\dotnet\sdk\8.0.406\`) | `dotnet --info` | x64 runtime only; no ARM64 runtime installed |
| PowerShell | 5.1+ | Yes | 5.1.26100.9818 | `$PSVersionTable.PSVersion` | Standard Windows PowerShell |
| Python | 3.10+ | Yes | Python 3.13.14 | `python --version` | Installed via WindowsApps |
| PyTorch | Training | Yes | 2.12.1 | `python -m pip list` | CPU |
| ONNX / ONNX Runtime (Py) | Model tooling | Yes | `onnx 1.22.0`, `onnxruntime 1.29.0` | `python -m pip list` | Providers: `['AzureExecutionProvider', 'CPUExecutionProvider']` |
| Qualcomm AI Hub SDK | Optional tooling | Yes | `qai-hub 0.55.0` | `python -m pip list` | Unused by repo scripts |
| ONNX Runtime (QNN EP) | Snapdragon NPU | **No** | Not referenced in `.csproj` | `Mirror.Inference.csproj` & `bin/` | Not bundled |
| DirectML EP (.NET) | GPU fallback | **No** | Not referenced in `.csproj` | `Mirror.Inference.csproj` & `bin/` | Not bundled |
| Windows Speech Voices | Local TTS | Yes | `Microsoft David Desktop (en-US)`, `Microsoft Zira Desktop (en-US)` | `System.Speech.Synthesis.SpeechSynthesizer` | Local SAPI5 voices |
| Layer 1 Model Artifacts | Required | Yes | `mirror_pattern_v1.onnx` (20,780 B), `mirror_pattern_v1.qdq.onnx` (13,867 B) | `Get-ChildItem` & `onnx.checker` | Trained on synthetic data only |
| Layer 2 LLM Weights | Optional/Claimed | **No** | None present | Recursive repo & bin scan | `Qwen2.5-0.5B-Instruct` not present anywhere |

## Hardware Blocker Statement

Because this machine runs an **Intel Pentium Gold G7400 (x64)** with **no Qualcomm Snapdragon SoC and no Hexagon NPU**, **physical NPU execution via QNN HTP cannot be verified here**. All non-NPU audits (source inspection, build, tests, ONNX graph validation, CPU inference execution, privacy/security inspection, documentation claim verification) were completed normally.
