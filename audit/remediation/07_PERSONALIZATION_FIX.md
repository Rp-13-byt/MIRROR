# 07 — Personalization & Recalibration Fix (`BUG-010`)

## Root Cause
`ThresholdRecalibrator` persisted `+15%` bumps into `recalibrated_thresholds`, but `PatternDetector.EvaluateRules` only read `UserSettings` and `TrackingCoordinator` passed `null` for `baseline`.

## Implemented Fix
- Added `IReadOnlyDictionary<string, double>? recalibratedThresholds = null` to `IPatternDetector.EvaluateRules` (`src/Mirror.Core/Interfaces/IAnalyticsContracts.cs`, `src/Mirror.Analytics/PatternDetector.cs`).
- Applied bounded clamping (`HighSwitch: [3, 100]`, `ExtendedSession: [15, 240]`, `RapidReopen: [2, 30]`, `LateNight: [20, 180]`) and capped `ThresholdRecalibrator` escalation at `4x` default.
- Updated `TrackingCoordinator.EvaluateRecentPatternsAsync` to fetch `recalibrated_thresholds` and `UserBaseline` when `_baselineAnalyzer` is available.

## Verification
`RecalibrationIntegrationTests.PatternDetector_AppliesRecalibratedThresholds_AndIsolatesCategories` proves a `+15%` bump (`10 -> 12`) suppresses a 10-switch `HighSwitchingBurst` trigger while isolating `RapidReopenPattern` at `4`.
