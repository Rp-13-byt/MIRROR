# 03 — Tracking State Machine Repair (`BUG-008`)

## Root Cause
`TrackingCoordinator.CheckIdleState` (`src/Mirror.Tracking/TrackingCoordinator.cs:267`) returned early whenever `CurrentState != TrackingState.Running`. Once idle, `CurrentState` became `TrackingState.Idle`, permanently blocking transition back to `TrackingState.Running`.

## Implemented Fixes (`src/Mirror.Tracking/TrackingCoordinator.cs`)
- Extracted `public void EvaluateIdleStateNow(DateTime utcNow)` accepting an injectable `utcNowProvider` (`Func<DateTime>?`).
- Permitted evaluation when `stateSnapshot == TrackingState.Running || stateSnapshot == TrackingState.Idle` (respecting `_pauseUntilUtc`).
- Allowed `OnForegroundChanged` to process foreground events when `Running` or `Idle`.

## Regression Test (`tests/Mirror.Tracking.Tests/TrackingStateMachineTests.cs`)
- `TrackingCoordinator_TransitionsRunningToIdleAndBackToRunning`: verifies `Running -> Idle -> Running` and confirms `IdlePeriodCompleted` records the 300-second idle interval cleanly.
