# 11 — Qualcomm AI Hub Integration Report (`BUG-005`)

## Implemented `qai_hub` Tooling (`ml/qualcomm/`)
- `discover_devices.py` — Calls `qai_hub.get_devices()` and filters Snapdragon / Windows devices.
- `compile_behavior_model.py` — Calls `qai_hub.submit_compile_job` on `ml/models/mirror_pattern_v1.onnx` (`input_specs={"behavioral_sequence": ((1, 60, 10), "float32")}`).
- `profile_behavior_model.py` — Calls `qai_hub.submit_profile_job` on `ml/models/mirror_pattern_v1.qdq.onnx`.
- `generate_deployment_manifest.py` — Inspects ONNX graphs and writes verified `ml/qualcomm/model_metadata.json`.

## Live Execution Result
- Executed `python ml/qualcomm/discover_devices.py` → exited with code `2`, `status: "blocked_by_credentials"` (`C:\Users\RAJ/.qai_hub/client.ini` not found).
- Remote compilation and profiling remain blocked pending a Qualcomm AI Hub API token (`qai-hub configure --api_token <TOKEN>`). No job IDs or profiling numbers were fabricated.
