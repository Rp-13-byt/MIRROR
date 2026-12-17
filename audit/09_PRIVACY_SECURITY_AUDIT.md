# 09 — Privacy, Offline Architecture & Security Audit

## 1. Zero-Content & Zero-Networking Architecture (Verified Positive)
- **Win32 APIs (`src/Mirror.Tracking/Win32Api.cs`)**: Uses ONLY `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)`, `UnhookWinEvent`, `GetForegroundWindow`, `GetWindowThreadProcessId`, `GetLastInputInfo`, `GetTickCount`. **Zero** `GetWindowText`, clipboard, keyboard hook, or screen-capture APIs.
- **Database Schema (`DatabaseMigrator.cs`)**: Stores `app_key`, `display_name`, `category`, timestamps, durations, close reason, switch pairs, baseline stats. **Zero** window titles, URLs, file paths, or keystrokes.
- **Static Privacy & Dependency Scans**: `scripts/privacy-audit.ps1` and `scripts/dependency-audit.ps1` both exit 0; independent `Select-String` across all `src/**/*.cs` confirmed zero `HttpClient`, `WebClient`, or `Socket` usage.
- **Runtime Network Monitoring**: Not performed with a packet sniffer/ETW trace (audit limitation), though static binary/source inspection confirms zero network references in production assemblies.

## 2. Database Encryption Claim (P0 Misleading Claim)
- `README.md:59,143`, `ARCHITECTURE_ONE_PAGER.md:23`, `DEMO_SCRIPT.md:22`, `Mirror_Pitch_Deck.pptx` Slide 3, and `MirrorCopilotService.cs:81` all claim SQLite is **"encrypted with Windows DPAPI key derivation"**.
- **Actual Reality**: `SqliteConnectionFactory.cs` uses `Microsoft.Data.Sqlite` with **no encryption, no SQLCipher, and no DPAPI key**.
- **Empirical Verification**: First 16 bytes of `C:\Users\RAJ\AppData\Local\Mirror\mirror.db` are `53 51 4C 69 74 65 20 66 6F 72 6D 61 74 20 33 00` (`SQLite format 3\0`) — standard plaintext SQLite readable by any SQLite client.

## 3. Wellbeing Wallet (`.mirrorwallet`) Cryptographic Audit
- `AesGcmEncryptor.cs` implements genuine **AES-256-GCM** with **PBKDF2-HMAC-SHA256** (`100,000` iterations, 32-byte random salt, 12-byte random nonce, 16-byte tag, magic header `MIRW`).
- **Gaps in `WalletService.cs`**:
  - `ImportWalletAsync` restores only `sessions`, `patterns`, `flow_sessions`, `baselines` — ignoring `settings`, `idle_periods`, `app_switch_events`, `pattern_feedback`, `recalibrated_thresholds`, `focus_sessions`, `user_contexts`, `pattern_preferences` (even though raw `mirror.db` is packaged in the zip!).
  - No SQLite transaction wrapping the entire import; importing into a populated DB duplicates rows.
  - PBKDF2 100,000 iterations is below OWASP 2023+ guidance for PBKDF2-HMAC-SHA256 (600,000 iterations), though acceptable for a prototype.

## 4. Data Deletion & Purge Bugs
- **`PrivacyViewModel.DeleteTodayDataAsync` (`PrivacyViewModel.cs:191-196`)**: Calls `PruneOlderThanAsync(DateTime.Today.ToUniversalTime())` — **INVERTED LOGIC** that deletes all history *before* today while keeping today's data!
- **`MirrorRepository.PurgeAllDataAsync` (`MirrorRepository.cs:462-490`)**: Deletes 8 tables and runs `VACUUM;`, **missing** `focus_sessions`, `recalibrated_thresholds`, `pattern_preferences`, `settings`, `app_category_overrides`, `app_context_mappings`, `user_contexts`, `crash_state`, and does not run `PRAGMA wal_checkpoint(TRUNCATE)`.

## 5. Runtime Privacy Audit Bug
- `PrivacyAuditService_PassesOnAllMirrorAssemblies` **FAILS** when run in `dotnet test Mirror.sln -c Release` because `Mirror.Analytics.ClassifiedSessionBlock.Title` matches `"Title"` in `ForbiddenFieldGuard.ForbiddenTerms`.

## 6. NuGet Vulnerability Audit (`dotnet list Mirror.sln package --vulnerable --include-transitive`)
- **Production projects (`Mirror.App`, `Mirror.Persistence`, `Mirror.Platform`, `Mirror.Tracking`)**:
  - `SQLitePCLRaw.lib.e_sqlite3 2.1.6` — **High** (`GHSA-2m69-gcr7-jv3q`)
  - `System.Text.Json 8.0.0` — **High** (`GHSA-hh2w-p6rv-4g7w`, `GHSA-8g4q-xg66-9fp4`)
- **Test projects**: `System.Net.Http 4.3.0` (High), `System.Text.RegularExpressions 4.3.0` (High).
- `scripts/dependency-audit.ps1` does **not** run vulnerability scanning.
