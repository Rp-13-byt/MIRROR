# 08 — ONNX Runtime Execution Providers Report (`BUG-002`)

## Implemented Fixes
- **`src/Mirror.Inference/Mirror.Inference.csproj`**: Replaced standalone `Microsoft.ML.OnnxRuntime 1.19.2` with architecture-conditional packages:
  - `ARM64` / `win-arm64`: `Microsoft.ML.OnnxRuntime.QNN 1.20.1`
  - `x64` / `AnyCPU`: `Microsoft.ML.OnnxRuntime.DirectML 1.20.1` (includes CPU EP)
- **`src/Mirror.Inference/QnnInferenceBackend.cs`**: Fixed EP string from `"QnnExecutionProvider"` to `"QNN"` with `backend_path = "QnnHtp.dll"` and captured `LastError`.
- **`src/Mirror.Inference/DirectMlInferenceBackend.cs`**: Fixed EP registration from `"DmlExecutionProvider"` to `AppendExecutionProvider_DML(0)` with `EnableMemoryPattern = false` and `ExecutionMode.ORT_SEQUENTIAL`, capturing `LastError`.
- **`src/Mirror.Inference/InferenceBackendManager.cs`**: Surfaces exact `qnn.LastError` and `dml.LastError` in `FallbackReason`.

## Hardware Verification Status
- **CPU Fallback:** Verified via `Mirror.Inference.Tests` and Python ORT.
- **DirectML GPU (x64):** Tested via `DirectMlInferenceBackend_InitializesAndPredictsOnWindowsGpu_OrReportsErrorTruthfully` (see `16_AUTOMATED_TEST_REPORT.md` for live test result).
- **Qualcomm QNN / Hexagon NPU (ARM64):** Wired properly in code/packaging; **physical NPU execution remains blocked by lack of Snapdragon hardware**.
