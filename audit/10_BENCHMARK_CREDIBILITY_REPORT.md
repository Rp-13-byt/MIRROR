# 10 — Benchmark Credibility Report

## Benchmark Credibility Matrix

| Published Claim (`README.md`, `BENCHMARK_SUMMARY.md`, `docs/BENCHMARKS.md`, Pitch Deck S9) | Original Evidence in Repo | Reproduced Value (This Audit) | Hardware / Method | Credibility Status |
|---|---|---|---|---|
| Layer 1 NPU P50: **1.42 ms** (P95: **2.08 ms**, **704 inf/s**) | **None** (`ml/benchmark_*.json` shows `AzureExecutionProvider` at `0.02 ms`!) | Cannot run NPU | Snapdragon X Elite claimed; no raw log | **Unsupported / Blocked by hardware** |
| Layer 1 DirectML P50: **3.85 ms** (P95: **5.12 ms**, **260 inf/s**) | **None** | Cannot run DirectML (no DML package in `.csproj`) | Adreno / Iris Xe claimed | **Unsupported** |
| Layer 1 CPU P50: **18.70 ms** (P95: **24.10 ms**, **53 inf/s**) | **None** | **0.0249 ms (FP32) / 0.0284 ms (QDQ)**; **35,583 / 31,658 QPS** | Intel Pentium G7400 CPU, ORT 1.29.0, 20 warmup + 500 iters | **Unsupported (contradicted by 750x!)** |
| Active Power: **140 mW NPU vs 2,800 mW CPU (20x)** | **None** (hardcoded string in `DiagnosticsViewModel.cs:133`!) | Not measured (no power meter) | No power measurement script exists | **Unsupported / Fabricated estimate** |
| Daily Battery Impact: **<0.2% NPU vs ~4.5% CPU** | **None** | Not measured | No battery drain test exists | **Unsupported** |
| Layer 2 TTFT: **68 ms NPU / 115 ms DML / 340 ms CPU** | **None** | **N/A** (no LLM exists in `Mirror.LLM`) | `AiHubModelRuntime.cs:77` has `Task.Delay(40)` stub | **Unsupported / Nonexistent model** |
| Layer 2 Speed: **42.5 tok/s NPU / 28.0 DML / 11.2 CPU** | **None** | **N/A** (no LLM exists in `Mirror.LLM`) | No autoregressive token generator exists | **Unsupported / Nonexistent model** |
| Zero-Residue Purge: **<50 ms** | **None** | Not benchmarked | `PurgeAllDataAsync` skips 8 tables | **Unsupported** |

## Critical Technical Observation
The actual Layer 1 model (`mirror_pattern_v1.onnx`, 20.8 KB; `mirror_pattern_v1.qdq.onnx`, 13.9 KB) is a tiny 2-layer 1D-CNN. On a modest 2-core Intel Pentium G7400 CPU, it executes in **25–28 microseconds (0.025–0.028 ms)** per inference — **50x faster than the claimed NPU latency (1.42 ms)** and **750x faster than the claimed CPU latency (18.70 ms)**. Anyone on a Qualcomm engineering panel familiar with ONNX Runtime / QNN will immediately recognize that `18.70 ms` CPU latency for a 20 KB Conv1D model is not a real measurement.
