# 19 — Documentation Errata (Historical Submission Corrections)

Original hackathon submission documents under `submission/` (`Mirror_Pitch_Deck.pptx`, `Mirror_Pitch_Deck.pdf`, `Mirror_Brief_Project_Description.docx`, `Mirror_Brief_Project_Description.pdf`, `BENCHMARK_SUMMARY.md`, `DEMO_SCRIPT.md`, `JUDGE_START_HERE.md`, `ARCHITECTURE_ONE_PAGER.md`, `README_HACKATHON.md`) are preserved untouched as historical submission artifacts.

The following claims in those historical documents are **superseded** by the remediated codebase and verified evidence:

| Historical Claim | Corrected Truthful State |
|---|---|
| Ask Mirror runs `Qwen2.5-0.5B-Instruct` INT4 HTP locally | No LLM weights or tokenizer are bundled; `AiHubModelRuntime` runs `LocalLlmStatus.DeterministicFallback` with zero fake delays. |
| Layer 1 runs in `1.42 ms` / `140 mW` on NPU vs `18.7 ms` / `2,800 mW` on CPU | Power (`140 mW`) and TTFT/tok-s were never measured by repo scripts; on Intel G7400 CPU the 20.8 KB FP32 / 13.9 KB QDQ model runs in ~0.025–0.028 ms P50. |
| `mirror.db` was DPAPI-encrypted SQLite | Original `mirror.db` was plaintext `SQLite format 3\0`; SQLCipher + DPAPI key protection is now implemented for newly created DBs. |
| Layer 1 output shape `[1, 4]`, tensor `activity_sequence`, size `180 KB` | Actual ONNX graph: `[1, 60, 10]` (`behavioral_sequence`) → `[1, 5]` (`pattern_logits`), 20,780 B (FP32) / 13,867 B (QDQ). |
| `submission/TECHNICAL_HIGHLIGHTS.md` | File does not exist in `submission/`. |
