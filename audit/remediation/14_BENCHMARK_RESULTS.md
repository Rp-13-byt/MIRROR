# 14 — Benchmark Results & Methodology

## Python ONNX Runtime Reference Benchmark (CPUExecutionProvider)
- **Host:** Intel Pentium Gold G7400 (x64, 2C/4T), Windows 11 Build 26300, ONNX Runtime 1.29.0
- **Methodology:** 20 warm-up iterations, 500 measured iterations, `[1, 60, 10]` float32

| Model | Provider | P50 (ms) | P95 (ms) | P99 (ms) | Mean (ms) | Std (ms) | Throughput (QPS) |
|---|---|---:|---:|---:|---:|---:|---:|
| `mirror_pattern_v1.onnx` (FP32) | `CPUExecutionProvider` | 0.0249 | 0.0383 | 0.0776 | 0.0281 | 0.0134 | 35,583.4 |
| `mirror_pattern_v1.qdq.onnx` (QDQ INT8) | `CPUExecutionProvider` | 0.0284 | 0.0388 | 0.0766 | 0.0316 | 0.0169 | 31,658.2 |

## Removed / Superseded Unsupported Claims
All hardcoded power claims (`140 mW`, `2,800 mW`, `20x`), unverified NPU numbers (`1.42 ms`, `704 inf/s`), and unverified LLM metrics (`68 ms TTFT`, `42.5 tok/s`) were removed from `DiagnosticsViewModel.cs` and `README.md`.
