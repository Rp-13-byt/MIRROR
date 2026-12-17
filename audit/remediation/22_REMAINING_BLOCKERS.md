# 22 — Remaining Blockers & Hardware/Credential Limitations

1. **Physical Snapdragon Hexagon NPU Verification (Hardware Blocker):** Host is Intel Pentium Gold G7400 (x64). `QnnInferenceBackend` (`"QNN"` + `QnnHtp.dll`) is wired in code and `Mirror.Inference.csproj` (`win-arm64`), but physical execution, node placement, and NPU latency/power cannot be verified without a Snapdragon X Elite/Plus PC.
2. **Qualcomm AI Hub Remote Compile/Profile (Credential Blocker):** `ml/qualcomm/discover_devices.py`, `compile_behavior_model.py`, and `profile_behavior_model.py` use real `qai_hub` APIs, but execution returned `blocked_by_credentials` because `C:\Users\RAJ/.qai_hub/client.ini` / `QAI_HUB_API_TOKEN` is not configured.
3. **Local LLM Weights (Asset Size / Approval Blocker):** `Qwen2.5-0.5B-Instruct` ONNX GenAI weights (~310–450 MB) were not downloaded without user approval. `AiHubModelRuntime` cleanly runs `DeterministicFallback` without fake delays.
4. **Existing Plaintext User DB Migration:** User's personal `%LOCALAPPDATA%\Mirror\mirror.db` was preserved untouched in plaintext per safety rules; new DBs are encrypted with SQLCipher + DPAPI.
5. **Test Project Transitive Advisories:** `System.Net.Http 4.3.0` and `System.Text.RegularExpressions 4.3.0` appear transitively in test projects via xunit/test SDK (0 vulnerable packages remain in production `src/` projects).
