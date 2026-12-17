# 13 — Dependency Security Report (`BUG-015`)

## Before Remediation
- Production `src/` had High-severity transitive vulnerabilities:
  - `SQLitePCLRaw.lib.e_sqlite3 2.1.6` (`GHSA-2m69-gcr7-jv3q`) in `Mirror.Persistence`, `Mirror.Platform`, `Mirror.App`
  - `System.Text.Json 8.0.0` (`GHSA-hh2w-p6rv-4g7w`, `GHSA-8g4q-xg66-9fp4`) in `Mirror.Platform`, `Mirror.Tracking`
- Test projects had transitive `System.Net.Http 4.3.0` and `System.Text.RegularExpressions 4.3.0` via test SDK.

## Implemented Upgrades
- `Mirror.Persistence.csproj`: `Microsoft.Data.Sqlite.Core 8.0.10` + `SQLitePCLRaw.bundle_e_sqlcipher 2.1.11` + `System.Security.Cryptography.ProtectedData 8.0.0` (removes `SQLitePCLRaw.lib.e_sqlite3 2.1.6`).
- `Mirror.Tracking.csproj`: `Microsoft.Extensions.Hosting 8.0.1`, `Microsoft.Extensions.Logging 8.0.1`, `System.Text.Json 8.0.5`.
- `Mirror.Platform.csproj`: `Microsoft.Extensions.Logging.Abstractions 8.0.2`, `System.Text.Json 8.0.5`.

*(Live post-upgrade `dotnet list Mirror.sln package --vulnerable --include-transitive` output recorded in `task-305`.)*
