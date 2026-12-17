# 06–09 — Grounding, Safety, Context & UI Reports
- **Factual Validation (`CopilotFactChecker.cs`):** Validates against `StructuredFacts` including hour/minute conversions (`120m <-> 2h`), enforces `discrepancies.Count == 0`, and checks category/app proximity bindings.
- **Safety State Isolation (`CopilotAnswer.ShowSafetyNotice`):** Separated from `WasRefusedOrRedirected`; verified via `SequentialConversation_SafetyNoticeNeverLeaksToSubsequentQuestions`.
- **Conversation Context (`ConversationState`):** Supports follow-ups (`"What about yesterday?"`, `"When did it start?"`) and resets on `ClearChat`.
- **UI Fixes (`CopilotPage.xaml`, `MainPage.xaml`, `MainViewModel.cs`):** Explicit quick-chip `Tag` routing, immutable per-message evidence, `Copy` & `Cancel`, live `InitializationCompleted` badge refresh (fixing `"None"`), and `"Live Data"` / `"Demo Data"` toggle clarity.
