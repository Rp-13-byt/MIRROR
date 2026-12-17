# 07 — Local LLM ("Ask Mirror") & Grounding Audit

## Verdict: **NOT a Running Local LLM (Deterministic Template Engine + Stub)**

| Claim | Actual Code Reality | Evidence |
|---|---|---|
| Runs `Qwen2.5-0.5B-Instruct` INT4 HTP locally | **FALSE.** No model weights, no tokenizer, no GenAI/ONNX Runtime package in `Mirror.LLM.csproj` | `src/Mirror.LLM/Mirror.LLM.csproj` (0 `<PackageReference>`s) |
| Executes neural inference when weights exist | **STUB.** Calls `await Task.Delay(40, ct)` and ignores `prompt`, then returns deterministic string | `src/Mirror.LLM/Copilot/AiHubModelRuntime.cs:74-81` |
| Detects Snapdragon NPU truthfully | **FLAWED.** Returns `QualcommSnapdragonNpu` on ANY ARM64 OS/process without checking NPU or QNN EP | `src/Mirror.LLM/Copilot/AiHubModelRuntime.cs:54-60` |
| `CopilotViewModel` shows real backend | **MISLEADING.** Initializes `_activeBackend = "Qualcomm Snapdragon NPU (QNN EP)"` on Intel x64 until first message | `src/Mirror.App/ViewModels/CopilotViewModel.cs:63` |
| `LocalLlmService` runs 4-hour SLM RAG | **FALSE.** Builds RAG `prompt`, discards it, returns `switch` template | `src/Mirror.LLM/LocalLlmService.cs:32-67` |
| `CopilotFactChecker` "mathematically prevents hallucination" | **OVERSTATED.** Flat regex `\b\d+(\.\d+)?\b` checked against context `HashSet<string>` + `proseNumbers` (`0,1,2,3,4,5,6,7,14,24,60,100`) and allows `discrepancies.Count <= 1` | `src/Mirror.LLM/Copilot/CopilotFactChecker.cs:13,48,63` |
| `CopilotPolicyGuard` blocks clinical diagnosis | **WORKS for regex-listed terms** (`adhd`, `depression`, `burnout`, `anxiety`, `addiction`, `diagnose`, `dopamine`, `trauma`, `stressed out`) — bypassable by paraphrase/typos | `src/Mirror.LLM/Copilot/CopilotPolicyGuard.cs:7-9` |

## What Actually Works Well
- `QuestionClassifier` + `LocalQueryPlanner` cleanly restrict data access to pre-approved SQLite aggregates (`MirrorCopilotContext`) — zero free-form SQL generation.
- `CopilotResponseValidator.GenerateDeterministicGroundedResponse` always cites real local SQLite numbers faithfully.
- `MirrorCopilotContext` passes `ForbiddenFieldGuard` (verified in `PromptInjectionTests.cs`).
- Safe non-clinical refusal response is well-written, neutral, and grounded in objective metrics.

## Known Grounding Gaps
1. **Swapped-metric blindness**: If Dev = 120m and Comm = 60m, a response saying *"You spent 120 minutes communicating"* would **PASS** `CopilotFactChecker.Verify` because `120` exists in the flat HashSet.
2. **Tolerance loophole**: `IsFactuallySound = discrepancies.Count <= 1` allows one completely fabricated number to pass unchallenged.
3. **Hardcoded DPAPI lie in Privacy intent**: `MirrorCopilotService.cs:81` tells users `"Database location: Local AppData (DPAPI encrypted)"`, which is false.
