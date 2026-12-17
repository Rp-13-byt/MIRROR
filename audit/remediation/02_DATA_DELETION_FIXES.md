# 02 — Data Deletion & Privacy Purge Fixes (`BUG-007`, `BUG-009`)

## Root Causes
1. `PrivacyViewModel.DeleteTodayDataAsync` (`PrivacyViewModel.cs:195-196`) called `PruneOlderThanAsync(DateTime.Today.ToUniversalTime())`, deleting all records *before* today.
2. `MirrorRepository.PurgeAllDataAsync` (`MirrorRepository.cs:470-479`) deleted only 8 of 15 user tables and omitted `PRAGMA wal_checkpoint(TRUNCATE)`.

## Implemented Fixes
- **`IMirrorRepository.DeleteActivityRangeAsync(DateTimeOffset startInclusive, DateTimeOffset endExclusive, CancellationToken ct)`** (`src/Mirror.Core/Interfaces/IPersistenceAndSecurityContracts.cs`, `src/Mirror.Persistence/MirrorRepository.cs`):
  - Uses half-open UTC ISO-8601 bounds `[startInclusive.UtcDateTime, endExclusive.UtcDateTime)` across `activity_sessions`, `idle_periods`, `app_switch_events`, `pattern_events`, `flow_state_sessions`, `focus_sessions`, and local date bounds for `daily_metrics` inside a single SQLite transaction, followed by `PRAGMA wal_checkpoint(TRUNCATE);`.
- **`PrivacyViewModel.DeleteTodayDataAsync`** (`src/Mirror.App/ViewModels/PrivacyViewModel.cs`):
  - Computes local midnight `[today, tomorrow)` via `TimeZoneInfo.Local.GetUtcOffset(...)` and calls `DeleteActivityRangeAsync`.
- **`MirrorRepository.PurgeAllDataAsync`** (`src/Mirror.Persistence/MirrorRepository.cs`):
  - Clears all 15 user-data tables (`activity_sessions`, `idle_periods`, `app_switch_events`, `pattern_events`, `daily_metrics`, `flow_state_sessions`, `adaptive_baselines`, `pattern_feedback`, `recalibrated_thresholds`, `focus_sessions`, `app_context_mappings`, `app_category_overrides`, `pattern_preferences`, `user_contexts`, `settings`), resets `crash_state`, commits, runs `VACUUM;`, and checkpoints WAL (`PRAGMA wal_checkpoint(TRUNCATE);`).

## Regression Tests (`tests/Mirror.Persistence.Tests/DataLifecycleAndEncryptionTests.cs`)
- `DeleteActivityRangeAsync_RemovesOnlyToday_PreservesYesterdayAndTomorrow`
- `PurgeAllDataAsync_ClearsAllUserTables_PreservesSchema`
