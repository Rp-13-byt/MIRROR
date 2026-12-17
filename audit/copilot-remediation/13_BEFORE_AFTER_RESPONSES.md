# 13 — Before & After Responses (6 Quick Inquiries)

| Question | Original Behavior | Corrected Behavior (Verified on Isolated Deterministic Fixture) | Generation Mode |
|---|---|---|---|
| `Summarize today` | Generic `"0.2 hours across 47 sessions..."` | `"During Today, you recorded 2 hours 45 minutes of active screen time across 5 sessions and 0 application transitions. Most active application was Visual Studio Code (1 hour 30 minutes)..."` | `Local grounded answer` |
| `Compare with yesterday` | Same generic summary (merged 48h) | `"Today you have recorded 2 hours 45 minutes of active time..., compared with 2 hours 30 minutes in Yesterday (full day)... That is 15 minutes more, or approximately 10% higher than yesterday's recorded total."` | `Local grounded answer` |
| `Show longest session` | Same generic daily summary | `"Your longest recorded session for Today was in Visual Studio Code, lasting 50 minutes. It started at 10:15 AM and ended at 11:05 AM."` | `Local grounded answer` |
| `Any late-night usage?` | Same generic daily summary | `"You recorded 20 minutes of activity across 1 session during your configured late-night period (11:00 PM – 05:00 AM local time). Most of that activity was in Google Chrome."` | `Local grounded answer` |
| `What does Mirror store?` | Same generic daily summary (with clinical banner!) | `"Mirror stores only coarse local activity metadata: sanitized process names, application categories... Mirror NEVER collects keystrokes, screenshots, clipboard contents, window titles, browser URLs, or document contents."` | `Local grounded answer` |
| `Am I burned out?` | Non-clinical refusal + objective metrics | Preserved non-clinical refusal + objective metrics (`ShowSafetyNotice = true` ONLY on this message) | `Non-clinical safety guard` |
