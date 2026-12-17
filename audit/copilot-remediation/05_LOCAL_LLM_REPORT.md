# 05 — Local LLM Integration Report
- **Selected Runtime:** `LLamaSharp 0.30.0` + `LLamaSharp.Backend.Cpu 0.30.0` (supports Windows x64 CPU & ARM64 CPU without conflicting with `onnxruntime.dll`).
- **Target Model (User-Approved Setup):** `Qwen2.5-0.5B-Instruct-Q4_K_M.gguf` (Apache-2.0, ~398 MB download, ~550–700 MB RAM, Hugging Face `Qwen/Qwen2.5-0.5B-Instruct-GGUF`) via `scripts/download-copilot-model.ps1`.
- **Current State:** Runtime is wired, lazy-loads any `.gguf` in `%LOCALAPPDATA%\Mirror\Models\Copilot\`, and truthfully reports `"Local Grounded Mode (Model Not Installed)"` when absent without fake delays.
