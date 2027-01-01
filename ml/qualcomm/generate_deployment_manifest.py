"""
Generates truthful deployment metadata directly from inspected ONNX model files.
"""

import hashlib
import json
import os
from collections import Counter
from datetime import datetime, timezone
import onnx


def sha256_file(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def inspect_onnx(path):
    m = onnx.load(path)
    onnx.checker.check_model(m)
    ops = Counter(n.op_type for n in m.graph.node)
    inp = m.graph.input[0]
    out = m.graph.output[0]
    return {
        "file": os.path.relpath(path).replace("\\", "/"),
        "size_bytes": os.path.getsize(path),
        "sha256": sha256_file(path),
        "opset": [o.version for o in m.opset_import],
        "input_name": inp.name,
        "input_shape": [d.dim_value or d.dim_param for d in inp.type.tensor_type.shape.dim],
        "output_name": out.name,
        "output_shape": [d.dim_value or d.dim_param for d in out.type.tensor_type.shape.dim],
        "quantize_linear_nodes": ops.get("QuantizeLinear", 0),
        "dequantize_linear_nodes": ops.get("DequantizeLinear", 0),
        "total_nodes": len(m.graph.node),
    }


def main():
    repo_root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    fp32 = inspect_onnx(os.path.join(repo_root, "ml", "models", "mirror_pattern_v1.onnx"))
    qdq = inspect_onnx(os.path.join(repo_root, "ml", "models", "mirror_pattern_v1.qdq.onnx"))

    manifest = {
        "generated_utc": datetime.now(timezone.utc).isoformat(),
        "qualcomm_ai_hub": {
            "sdk_package": "qai-hub",
            "remote_compilation_status": "Pending API token and Snapdragon target verification",
            "target_hardware": "Qualcomm Snapdragon X Elite / Hexagon NPU (ARM64)"
        },
        "models": {
            "behavioral_classifier_fp32": {
                **fp32,
                "architecture": "1D-CNN (Conv1d 10->32->32 + AdaptiveAvgPool1d + Linear 32->16->5)",
                "classes": ["NORMAL", "HIGH_SWITCHING", "EXTENDED_SESSION", "RAPID_REOPEN", "LATE_NIGHT_OR_SCROLL_LIKE"],
                "training_provenance": "Synthetic uniform-random dataset (ml/generate_dataset.py); real-world generalization unverified"
            },
            "behavioral_classifier_qdq": {
                **qdq,
                "architecture": "1D-CNN Static INT8 QDQ",
                "classes": ["NORMAL", "HIGH_SWITCHING", "EXTENDED_SESSION", "RAPID_REOPEN", "LATE_NIGHT_OR_SCROLL_LIKE"],
                "quantization": "INT8 QDQ (QuantizeLinear / DequantizeLinear)"
            },
            "local_llm_copilot": {
                "status": "Not bundled (deterministic grounded fallback active)",
                "runtime_seam": "IAiHubModelRuntime"
            }
        }
    }

    out_path = os.path.join(repo_root, "ml", "qualcomm", "model_metadata.json")
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2)
    print(f"Wrote verified manifest to {out_path}")


if __name__ == "__main__":
    main()
