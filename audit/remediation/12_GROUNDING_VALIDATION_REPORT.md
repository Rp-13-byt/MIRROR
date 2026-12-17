# 12 — Grounding & Factual Validation Report (`BUG-011`)

## Implemented Hardening (`src/Mirror.LLM/Copilot/CopilotFactChecker.cs`)
1. Closed the `discrepancies.Count <= 1` loophole → now requires `discrepancies.Count == 0`.
2. Added proximity metric-binding validation for `context.TopCategories` and `context.TopApps`: if `<number> min(utes)` appears next to a category or app name, it must match that entity's verified `ActiveMinutes` in `MirrorCopilotContext`.
3. Updated `MirrorCopilotService.cs:81` privacy response to accurately describe SQLite WAL storage and `.mirrorwallet` AES-256-GCM encryption rather than unconditionally claiming DPAPI DB encryption.

## Regression Tests (`tests/Mirror.AI.Tests/CopilotGroundingTests.cs`)
- `FactChecker_RejectsSwappedMetric_EvenWhenNumberExistsInContext`
- `AiHubModelRuntime_WithoutWeights_TruthfullyReportsDeterministicFallback`
