"""
Qualcomm AI Hub Device Discovery for Mirror
Uses the official `qai_hub` SDK when credentials are configured (~/.qai_hub/client.ini or QAI_HUB_API_TOKEN).
Never fabricates device IDs or job results.
"""

import json
import os
import sys


def main():
    try:
        import qai_hub as hub
    except ImportError as exc:
        print(json.dumps({"status": "error", "error": f"qai_hub package not installed: {exc}"}, indent=2))
        sys.exit(1)

    try:
        devices = hub.get_devices()
        snapdragon_win = [
            {
                "name": d.name,
                "os": getattr(d, "os", ""),
                "form_factor": getattr(d, "form_factor", ""),
                "chipset": getattr(d, "chipset", ""),
            }
            for d in devices
            if "snapdragon" in d.name.lower() or "x elite" in d.name.lower() or "windows" in str(getattr(d, "os", "")).lower()
        ]
        print(json.dumps({
            "status": "ok",
            "total_devices": len(devices),
            "snapdragon_or_windows_devices": snapdragon_win[:20],
        }, indent=2))
    except Exception as exc:
        print(json.dumps({
            "status": "blocked_by_credentials",
            "message": "Qualcomm AI Hub API credentials are not configured. Run `qai-hub configure --api_token <TOKEN>` or set QAI_HUB_API_TOKEN.",
            "detail": str(exc),
        }, indent=2))
        sys.exit(2)


if __name__ == "__main__":
    main()
