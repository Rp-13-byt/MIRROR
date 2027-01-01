"""
Qualcomm AI Hub Model Compilation Script for Mirror Behavioral Classifier
Submits ml/models/mirror_pattern_v1.onnx (or .qdq.onnx) to qai_hub.submit_compile_job
targeting a Snapdragon Windows device. Does not fabricate job IDs if unauthenticated.
"""

import argparse
import json
import os
import sys


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--model", default="ml/models/mirror_pattern_v1.onnx")
    parser.add_argument("--device", default="Snapdragon X Elite CRD")
    parser.add_argument("--target-runtime", default="onnx", choices=["onnx", "qnn_context_binary", "qnn_dlc"])
    args = parser.parse_args()

    if not os.path.exists(args.model):
        print(json.dumps({"status": "error", "error": f"Model not found: {args.model}"}))
        sys.exit(1)

    try:
        import qai_hub as hub
    except ImportError as exc:
        print(json.dumps({"status": "error", "error": f"qai_hub not installed: {exc}"}))
        sys.exit(1)

    try:
        device = hub.Device(args.device)
        job = hub.submit_compile_job(
            model=args.model,
            device=device,
            input_specs={"behavioral_sequence": ((1, 60, 10), "float32")},
            options=f"--target_runtime {args.target_runtime}",
        )
        print(json.dumps({
            "status": "submitted",
            "compile_job_id": job.job_id,
            "device": args.device,
            "target_runtime": args.target_runtime,
            "url": getattr(job, "url", None),
        }, indent=2))
    except Exception as exc:
        print(json.dumps({
            "status": "blocked_by_credentials_or_device",
            "message": "Configure Qualcomm AI Hub token via `qai-hub configure --api_token <TOKEN>` before submitting compile jobs.",
            "detail": str(exc),
        }, indent=2))
        sys.exit(2)


if __name__ == "__main__":
    main()
