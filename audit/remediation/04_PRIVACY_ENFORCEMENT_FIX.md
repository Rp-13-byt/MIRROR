# 04 — Privacy Enforcement Fix (`BUG-006`)

## Root Cause
`ClassifiedSessionBlock.Title` (`src/Mirror.Analytics/SessionStructureClassifier.cs:18`) was a safe UI classification heading (e.g. `"Cohesive Focused Block"`), not a Windows window title, but matched `"Title"` in `ForbiddenFieldGuard`. Because `PrivacyAuditService.PerformAudit()` only scanned already-loaded `AppDomain` assemblies, `Mirror.Privacy.Tests` passed when run alone in Debug (`scripts/test.ps1`) and failed in `dotnet test Mirror.sln -c Release`.

## Implemented Fixes
1. Renamed `ClassifiedSessionBlock.Title` → `ClassificationLabel` in `src/Mirror.Analytics/SessionStructureClassifier.cs`.
2. Updated `src/Mirror.Security/Privacy/PrivacyAuditService.cs` to explicitly load `Mirror.*.dll` assemblies (excluding `*.Tests`) from `AppContext.BaseDirectory` before scanning, making `PrivacyAuditService_PassesOnAllMirrorAssemblies` deterministic in both Debug and Release.
3. Left `"Title"` in `ForbiddenFieldGuard.ForbiddenTerms` intact so actual forbidden properties remain blocked.
