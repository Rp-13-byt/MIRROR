# 16 — Automated Test Report (Post-Remediation)

## Summary

| Configuration | Command | Passed | Failed | Skipped | Total | Exit Code |
|---|---|---:|---:|---:|---:|---:|
| **Release (Full Solution)** | `dotnet test Mirror.sln -c Release --no-restore --verbosity minimal` | **124** | **0** | 0 | **124** | `0` |
| **Debug (Full Solution)** | `dotnet test Mirror.sln -c Debug --no-restore --verbosity minimal` | **124** | **0** | 0 | **124** | `0` |

## Per-Suite Breakdown
- `Mirror.Core.Tests`: 5/5 passed
- `Mirror.Analytics.Tests`: 25/25 passed (+1 new recalibration integration test)
- `Mirror.Inference.Tests`: 4/4 passed (+1 new DirectML GPU / truthful fallback test)
- `Mirror.Tracking.Tests`: 15/15 passed (+1 new idle recovery state-machine test)
- `Mirror.Persistence.Tests`: 15/15 passed (+3 new tests: date-range deletion, 15-table purge, SQLCipher + DPAPI encryption)
- `Mirror.Privacy.Tests`: 31/31 passed (previously failed in Release due to `ClassifiedSessionBlock.Title`)
- `Mirror.AI.Tests`: 29/29 passed (+2 new tests: swapped-metric rejection & honest `AiHubModelRuntime` fallback)
