# 13 — Clean Installation & Deployment Readiness

## Target Environment Matrix

| Target Environment | Can Build? | Can Run? | Notes / Blockers |
|---|---|---|---|
| **Windows 11 x64 PC (no NPU)** | **Yes** | **Yes (CPU fallback)** | Builds & runs with `Microsoft.ML.OnnxRuntime 1.19.2` CPU EP; no DirectML EP package bundled |
| **Windows 11 x64 PC (with GPU)** | **Yes** | **CPU only** | `DirectMlInferenceBackend` fails silently because `Microsoft.ML.OnnxRuntime.DirectML` is missing |
| **Windows 11 Snapdragon ARM64 PC** | Cross-compile possible | **CPU only (unverified)** | `QnnInferenceBackend` fails silently (`Microsoft.ML.OnnxRuntime.QNN` missing + wrong EP name `"QnnExecutionProvider"`) |
| **Fresh Clone on Another Machine** | **Script failures** | **Manual workarounds** | `privacy-audit.ps1`, `build.ps1`, `launch.ps1`, `package-*.ps1`, and `AppServices.cs:105` hardcode `D:\MIRROR\` |
| **Offline Windows PC (post-install)** | N/A | **Yes** | Zero runtime network calls; local SQLite, local SAPI5 voices, local QuestPDF, local ONNX CPU |

## Packaging Defects Found
1. `scripts/package-arm64.ps1:32` logs `"Publishing self-contained win-arm64 binaries..."` but executes `--self-contained false`, contradicting `win-arm64.pubxml` (`<SelfContained>true</SelfContained>`).
2. `scripts/privacy-audit.ps1:15,79,92` hardcodes `D:\MIRROR\src\...` — fails on any other checkout path.
3. `src/Mirror.App/Services/AppServices.cs:105` hardcodes `@"D:\MIRROR\ml\models"`.
4. `submission/TECHNICAL_HIGHLIGHTS.md` is linked in `README.md:29` and `submission/README_HACKATHON.md:33` but is **missing** from `submission/`.
