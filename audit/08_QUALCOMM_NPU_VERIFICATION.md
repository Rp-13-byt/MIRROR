# 08 — Qualcomm NPU, QNN EP & AI Hub Verification

## Hardware Execution Matrix

| Provider | Integration Present | Session Created | Real Inference | Physical Execution Verified | Evidence |
|---|---|---|---|---|---|
| **Qualcomm QNN EP (Hexagon HTP)** | Partial (code stub/call only) | **No** | **No** | **No (Blocked + Broken)** | `Mirror.Inference.csproj` lacks `Microsoft.ML.OnnxRuntime.QNN`; `bin/` has no `QnnHtp.dll` / QNN provider DLL; wrong EP string `"QnnExecutionProvider"` (should be `"QNN"`); host is Intel x64 |
| **DirectML GPU EP** | Partial (code stub/call only) | **No** | **No** | **No (Broken)** | `Mirror.Inference.csproj` lacks `Microsoft.ML.OnnxRuntime.DirectML`; `bin/` has no `DirectML.dll`; uses string `"DmlExecutionProvider"` instead of `AppendExecutionProvider_DML(0)` |
| **CPU Execution Provider** | **Yes** | **Yes** | **Yes** | **Yes (Host Intel G7400)** | Verified via `Mirror.Inference.Tests` (3/3 pass) and Python ORT 1.29.0 (500 iters, P50 `0.0249–0.0284 ms`) |

## Qualcomm AI Hub Integration Audit

- Python package `qai-hub 0.55.0` IS installed in the local Python environment.
- **ZERO scripts in `ml/qualcomm/` (or anywhere in the repo) import `qai_hub` or call Qualcomm AI Hub APIs.**
  - `ml/qualcomm/discover_model.py`: Reads local `model_metadata.json`, checks `platform.machine()`, walks `ml/models/` for `.onnx` files (`is_qdq = "qdq" in file.lower()`).
  - `ml/qualcomm/validate_model.py`: Runs `CPUExecutionProvider` on one random `[1, 60, 10]` tensor; does not inspect QNN operator support or QDQ nodes.
  - `ml/qualcomm/benchmark_model.py`: Benchmarks local ONNX Runtime on whatever provider Python ORT exposes (here `CPUExecutionProvider`).
- `ml/qualcomm/deployment_notes.md` references a nonexistent file `src/Mirror.Inference/OnnxPatternClassifier.cs` (while showing the *correct* `"QNN"` and `AppendExecutionProvider_DML(0)` API calls that `QnnInferenceBackend.cs` and `DirectMlInferenceBackend.cs` failed to use!).

## QDQ Quantization Verification
- `ml/models/mirror_pattern_v1.qdq.onnx` **IS genuinely INT8 QDQ quantized**:
  - **7 `QuantizeLinear` nodes**
  - **15 `DequantizeLinear` nodes**
  - Validated with `onnx.checker.check_model(...)` and executed cleanly in ONNX Runtime 1.29.0.
- Note: On Snapdragon QNN HTP, operator support and graph partitioning for this exact graph (`Transpose`, `Conv`, `GlobalAveragePool`, `Squeeze`, `Gemm` + QDQ) must be verified empirically on real Snapdragon hardware with `Microsoft.ML.OnnxRuntime.QNN` before claiming zero CPU fallback.

## What Needs to Happen for True NPU Proof
1. Add `Microsoft.ML.OnnxRuntime.QNN` (and `DirectML` for GPU fallback) to `Mirror.Inference.csproj` with proper RID/platform conditions.
2. Fix `QnnInferenceBackend.cs:42` to use `"QNN"` (with real logging instead of silent `catch`).
3. Fix `DirectMlInferenceBackend.cs:28` to use `AppendExecutionProvider_DML(0)`.
4. Actually run on a Snapdragon X Elite/Plus PC, capture ONNX Runtime profiling JSON showing QNN EP node placement (`provider == QNNExecutionProvider`), and record reproducible latency + power telemetry.
