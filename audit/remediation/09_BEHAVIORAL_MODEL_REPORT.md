# 09 — Behavioral AI Model Report

- **Artifacts:** `ml/models/mirror_pattern_v1.onnx` (20,780 B FP32) and `ml/models/mirror_pattern_v1.qdq.onnx` (13,867 B static INT8 QDQ, 7 `QuantizeLinear` + 15 `DequantizeLinear` nodes).
- **Verified Graph Contract:** Input `behavioral_sequence` `[1, 60, 10]` float32 → Output `pattern_logits` `[1, 5]` float32 (Opset 17).
- **Metadata Fixed:** `ml/qualcomm/generate_deployment_manifest.py` regenerated `ml/qualcomm/model_metadata.json` directly from inspected ONNX graphs, correcting the prior stale `[1, 4]` / `180 KB` / `activity_sequence` claims and recording SHA-256 hashes.
- **Training Provenance:** Trained on 2,000 synthetic sequences (`ml/generate_dataset.py`, `ml/train.py`). Explicitly documented as a synthetic-data-trained proof of concept; real-world behavioral generalization is unverified.
