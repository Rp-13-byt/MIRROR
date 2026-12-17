# 18 — Deployment & Packaging Report

- **Portable Scripts (`BUG-016`):** Removed hardcoded `D:\MIRROR` paths from `AppServices.cs`, `scripts/build.ps1`, `scripts/launch.ps1`, `scripts/privacy-audit.ps1`, `scripts/package-arm64.ps1`, and `scripts/package-x64.ps1`.
- **Self-Contained Packaging:** Fixed `--self-contained false` → `--self-contained true` in `package-arm64.ps1` and `package-x64.ps1`.
- **Isolated DB CLI Flag:** Added `--db-path <path>` support to `AppServices.ResolveDatabasePath`.
- **Architecture-Specific ONNX Runtime:** `Mirror.Inference.csproj` selects `Microsoft.ML.OnnxRuntime.DirectML 1.20.1` for `x64`/`AnyCPU` and `Microsoft.ML.OnnxRuntime.QNN 1.20.1` for `ARM64`/`win-arm64`.
- **Remaining Limitation:** ARM64 package cross-compilation has not been executed on physical Snapdragon hardware.
