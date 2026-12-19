# Campus Sync — Post-Cleanup Test Repair Report

**Date:** 2026-12-19 (`Asia/Dhaka`)  
**Branch:** `main` (at `e67e26c`, unstaged working-tree changes ready for review)  
**Target Test Database:** `CampusSyncTestDB` exclusively (`Server=localhost;Database=CampusSyncTestDB;...`)

---

## 1. Initial State and Baseline

- **Starting Baseline:**
  - `docs/REPOSITORY_CLEANUP_REPORT.md` & `docs/reports/POST_CLEANUP_TEST_REGRESSION_AUDIT.md`
  - Previous full-suite baseline: `233/233` passing
  - Post-cleanup full-suite baseline: `228/233` passing (`231/233` on initial DB, `226/233` immediately after `CREATE_TEST_DATABASE.sql`)
- **Working Tree Safety:** Verified clean `main` branch (`e67e26c`), inspected `database/CREATE_TEST_DATABASE.sql` (confirmed it exclusively targets `CampusSyncTestDB`), and preserved both existing audit reports.

---

## 2. Exact Root Causes Discovered

1. **Application Concurrency Defect (`ReservationService.CreateReservationAsync`):** Under SQL Server `READ_COMMITTED_SNAPSHOT` (RCSI), two simultaneous identical requests from the same teacher for the same released slot could both pass the initial `existingActiveReservation` lookup. Once Request 1 committed, Request 2 saw Request 1's committed reservation in `CheckTeacherConflictAsync` (BR-05) or `CheckRoomConflictAsync` (BR-06) and returned a conflict error instead of reaching `SaveChangesAsync()` -> `DbUpdateException` -> idempotent replay.
2. **Scheduling Test Setup Defect (`ConflictBlockedReservation_PersistsAuditLogRecord`):** On Saturday `2026-12-19`, `GetNextTeachingDate()` resolved to Sunday `2026-12-20` (`DayOfWeek = 1`). The test queried `ClassSchedules` for `teacher2` (`samsuzzaman@pstu.ac.bd`) without filtering by active offering/semester, matched seeded `ScheduleId = 20` in inactive `SemesterId = 3`, and skipped creating an active-semester conflicting schedule. `ConflictDetectionService` rightly ignored the inactive-semester schedule (BR-14), causing the reservation to succeed unexpectedly.
3. **Test Database Identity Initialization & State Contamination (`AuthenticationAndAuthorizationTests` & `IdentitySeedingRegressionTests`):** `CREATE_TEST_DATABASE.sql` seeds `PrototypeHash*` placeholders and `CampusSyncTestWebApplicationFactory` runs in `"Testing"` (preventing `IdentityDataSeeder` from repairing placeholders). `AuthenticationAndAuthorizationTests` assumed valid PBKDF2 hashes already existed (including on `samsuzzaman@pstu.ac.bd`, which is not in `IdentityDataSeeder.DemoAccounts`), while `IdentitySeedingRegressionTests.Development_PlaceholderReset_PreservesValidExistingDemoHash_AndDoesNotTouchNonDemoPlaceholder` overwrote the 4 demo accounts to `"DifferentDevPassword2026!#"` on a fresh DB without restoring them in `finally`.

---

## 3. Reservation Concurrency Strategy

- **Chosen Mechanism:** SQL Server transaction-owned application lock via `sp_getapplock` (`@LockMode = 'Exclusive'`, `@LockOwner = 'Transaction'`, `@LockTimeout = 10000`) keyed on `CampusSync:ReserveSlot:{OriginalScheduleId}:{ClassDate:yyyy-MM-dd}`.
- **Why Safe Under `READ_COMMITTED_SNAPSHOT`:**
  - Under RCSI, `SELECT` statements see committed snapshots without taking shared locks, allowing two concurrent transactions to both observe `existingActiveReservation == null`.
  - Acquiring an exclusive `Transaction`-owned `sp_getapplock` immediately after `BeginTransactionAsync` serializes all competing attempts for the same `(OriginalScheduleId, ClassDate)` across all application instances.
  - Because SQL Server releases the lock automatically when the transaction commits or rolls back, Request 2 cannot execute `existingActiveReservation` until Request 1's transaction has completed—so Request 2's snapshot reflects Request 1's committed row.
  - On idempotent replay (matching `ReservingTeacherId` and `TargetOfferingId`), `CreateReservationAsync` returns `(true, null, MapToDto(existingActiveReservation))` with `isNewlyCreated = false`, preventing duplicate reservations, audit logs, and notifications.
  - If the same teacher requests a **different** `TargetOfferingId` for that already-reserved slot, it is rejected with `"You have already reserved this released slot for a different course offering."`.
  - Competing teachers continue to be rejected with `"This released slot has already been reserved by another teacher (First-Come, First-Served)."`, and all BR-05/BR-06 conflict checks and filtered unique indexes remain intact.

---

## 4. Changes to `ReservationService` (Application Fix)

- **`backend/CampusSync.Web/Services/ReservationService.cs`:**
  - Added `AcquireSlotReservationAppLockAsync` using `sp_getapplock` on the active `IDbContextTransaction` (with safe lock-failure rollback and error return if `sp_getapplock < 0`).
  - Distinguished same-teacher/same-offering idempotent replay from same-teacher/different-offering rejection.

---

## 5. Scheduling Test Setup Correction (Test Infrastructure Fix)

- **`backend/CampusSync.Tests/SchedulingAndReservationTests.cs`:**
  - Filtered `conflictingSchedule` in `ConflictBlockedReservation_PersistsAuditLogRecord` by `cs.IsVerified && cs.CourseOffering.IsActive && cs.CourseOffering.Semester.IsActive`, and cleaned up test confirmations/reservations/temp schedules in `finally` using `ExecuteDeleteAsync()`.
  - Added `[Theory]` test `ConflictBlockedReservation_PersistsAuditLogRecord_AcrossAllTeachingDays(int sqlDayOfWeek)` (`1..5`, Sunday–Thursday) using deterministic future dates independent of the current calendar weekday.
  - Added `[Fact]` test `SameTeacher_DifferentTargetOffering_SameReleasedSlot_IsRejected` verifying that different target offerings by the same teacher on the same released slot are not treated as idempotent replays.

---

## 6. Identity Fixture Changes (Test Infrastructure Fix)

- **`backend/CampusSync.Tests/TestIdentityInitializer.cs` (New):**
  - Test-only initializer strictly guarded by `TestConfiguration.GetTestConnectionString()` (`CampusSyncTestDB` only).
  - Uses ASP.NET Core Identity's `PasswordHasher<ApplicationUser>` to ensure the 5 accounts required by integration tests (`tanvir@admin.pstu.ac.bd`, `muradul.bashir@pstu.ac.bd`, `samsuzzaman@pstu.ac.bd`, `2302002@student.pstu.ac.bd`, `2302014@student.pstu.ac.bd`) have valid PBKDF2 hashes matching `TestConfiguration.GetDemoPassword()`, valid stamps, and canonical `AspNetUserRoles` rows.
- **`backend/CampusSync.Tests/CampusSyncTestWebApplicationFactory.cs` & `AuthenticationAndAuthorizationTests.cs`:**
  - Invoked `TestIdentityInitializer.EnsureTestAccountsInitializedAsync` in `CreateHost` and in `Database_SeedUsers_HaveIdentityPasswordHashesAndRoles`.
  - Production `IdentityDataSeeder.cs` and its `Development`-only guardrails were **not** modified.

---

## 7. Test Cleanup and Isolation Improvements (Test Infrastructure Fix)

- **`backend/CampusSync.Tests/IdentitySeedingRegressionTests.cs`:**
  - Added `SnapshotDemoAccountsAsync` and `RestoreDemoAccountsAsync` (capturing and restoring `PasswordHash`, `SecurityStamp`, and `ConcurrencyStamp` for all 4 `IdentityDataSeeder.DemoAccounts`).
  - Wrapped both `Development_PlaceholderReset_RepairsOnlyDemoPlaceholderIdempotently_WithoutLoggingSecrets` and `Development_PlaceholderReset_PreservesValidExistingDemoHash_AndDoesNotTouchNonDemoPlaceholder` in snapshot/restore `finally` blocks.
  - Ensured `tanvir@admin.pstu.ac.bd` starts with a valid PBKDF2 hash in `Development_PlaceholderReset_PreservesValidExistingDemoHash_AndDoesNotTouchNonDemoPlaceholder` regardless of prior DB seed state.

---

## 8. Files Changed

| File | Category | Change Summary |
|---|---|---|
| `backend/CampusSync.Web/Services/ReservationService.cs` | **Application Fix** | Added transaction-owned `sp_getapplock` serialization and different-offering guard |
| `backend/CampusSync.Tests/SchedulingAndReservationTests.cs` | **Test Fix + Coverage** | Fixed active-semester filter, added 5-day `[Theory]` and different-offering test |
| `backend/CampusSync.Tests/TestIdentityInitializer.cs` | **Test Infrastructure (New)** | Deterministic test-only PBKDF2 & role initialization for `CampusSyncTestDB` |
| `backend/CampusSync.Tests/CampusSyncTestWebApplicationFactory.cs` | **Test Infrastructure** | Invoked `TestIdentityInitializer` in `CreateHost` |
| `backend/CampusSync.Tests/AuthenticationAndAuthorizationTests.cs` | **Test Infrastructure** | Invoked `TestIdentityInitializer` in `Database_SeedUsers_HaveIdentityPasswordHashesAndRoles` |
| `backend/CampusSync.Tests/IdentitySeedingRegressionTests.cs` | **Test Infrastructure** | Added snapshot/restore of all 4 demo accounts in `finally` |
| `docs/reports/POST_CLEANUP_TEST_REPAIR_REPORT.md` | **Report (New)** | This repair report |

---

## 9. Database Assumptions and Safeguards

- `TestConfiguration.GetTestConnectionString()` and `appsettings.Test.json` strictly enforce `InitialCatalog == "CampusSyncTestDB"`.
- `CampusSyncDB` and production databases were never accessed or modified.
- `CREATE_TEST_DATABASE.sql` was verified to drop/recreate exclusively `CampusSyncTestDB`.

---

## 10. Exact Build Commands and Outputs

- `dotnet restore CampusSync.slnx` — **PASS**
- `dotnet build CampusSync.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, `9.01 s`)
- `dotnet build CampusSync.slnx -c Debug --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`)

---

## 11. Targeted Test Results

- `ConflictBlockedReservation_PersistsAuditLogRecord` + `ConflictBlockedReservation_PersistsAuditLogRecord_AcrossAllTeachingDays` (5 days) + `SameTeacher_DifferentTargetOffering_SameReleasedSlot_IsRejected` — **7/7 PASS** (`6 s`)
- `ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit` (20x loop) — **20/20 PASS**
- `SchedulingAndReservationTests` (full class) — **47/47 PASS** (`12 s`)
- Identity order-independence on fresh `CampusSyncTestDB`:
  - **Order 1:** `IdentitySeedingRegressionTests` (**12/12 PASS**, `6 s`) -> `AuthenticationAndAuthorizationTests` (**35/35 PASS**, `13 s`)
  - **Order 2 (after `CREATE_TEST_DATABASE.sql`):** `AuthenticationAndAuthorizationTests` (**35/35 PASS**, `15 s`) -> `IdentitySeedingRegressionTests` (**12/12 PASS**, `4 s`)

---

## 12. Full-Suite Results for Each Execution

Executed back-to-back against freshly reset `CampusSyncTestDB`:

| Execution | Command | Result | Duration |
|---|---|---|---:|
| **Run 1** | `dotnet test CampusSync.slnx -c Release --no-build` | **239/239 PASS** (`0` failed, `0` skipped) | 50 s |
| **Run 2** | `dotnet test CampusSync.slnx -c Release --no-build` | **239/239 PASS** (`0` failed, `0` skipped) | 42 s |

---

## 13. Repeatability Evidence

- **20/20** consecutive passes on `ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit`.
- **2/2** consecutive full-suite passes (**239/239**) on freshly reset `CampusSyncTestDB`.
- **2/2** execution orders verified for `AuthenticationAndAuthorizationTests` and `IdentitySeedingRegressionTests` on freshly reset `CampusSyncTestDB`.

---

## 14. Remaining Issues and Recommendations

- **Unresolved Failures:** None (`0` failing tests).
- **Build Outputs Cleaned:** Regenerated `bin/` and `obj/` folders were removed after verification to keep the working tree clean.
- **Next Step:** Review the unstaged `git diff` across the changed files and authorize commit/push when ready.

---

## 15. Finalization (Code Review Recommendations Applied)

Following the independent code review (`docs/reports/POST_CLEANUP_TEST_REPAIR_CODE_REVIEW.md`, verdict `APPROVED WITH RECOMMENDATIONS`), all four non-blocking recommendations were implemented and re-verified:

1. **Recommendations Addressed:**
   - `backend/CampusSync.Tests/IdentitySeedingRegressionTests.cs`: Removed unused `SnapshotDemoAccountsAsync` calls in `Production_WithResetPlaceholderFlagEnabled_DoesNotRepairPlaceholderDemoAccount` and `NonDevelopment_Staging_DoesNotRepairPlaceholderDemoAccount`, and removed dead `originalHash`/`originalStamp` locals in `Development_PlaceholderReset_RepairsOnlyDemoPlaceholderIdempotently_WithoutLoggingSecrets` while preserving `finally` restoration.
   - `backend/CampusSync.Tests/TestIdentityInitializer.cs` & `AuthenticationAndAuthorizationTests.cs`: Removed the unused `connectionString` parameter from `EnsureTestAccountsInitializedAsync()` while keeping strict `TestConfiguration.GetTestConnectionString()` (`CampusSyncTestDB` only) enforcement.
   - `backend/CampusSync.Tests/SchedulingAndReservationTests.cs`: Added `createdOtherOffering` tracking and `ExecuteDeleteAsync()` cleanup in `finally` inside `SameTeacher_DifferentTargetOffering_SameReleasedSlot_IsRejected` so any test-created `CourseOffering` is removed even on assertion failure without touching seeded records.
   - `backend/CampusSync.Web/Services/ReservationService.cs`: Updated all `tx.RollbackAsync(...)` calls inside `CreateReservationAsync` to pass `CancellationToken.None` so an already-cancelled request token cannot prevent explicit transaction rollback.
2. **Exact Final Build Results:**
   - `dotnet restore CampusSync.slnx` — **PASS**
   - `dotnet build CampusSync.slnx -c Release --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, `13.24 s`)
   - `dotnet build CampusSync.slnx -c Debug --no-restore` — **PASS** (`0 Warning(s)`, `0 Error(s)`, `9.42 s`)
3. **Exact Focused Suite Results (after final edits):**
   - `SchedulingAndReservationTests`: **47/47 PASS** (`14 s`)
   - `AuthenticationAndAuthorizationTests`: **35/35 PASS** (`15 s`)
   - `IdentitySeedingRegressionTests`: **12/12 PASS** (`2 s`)
4. **Exact Full-Suite Results (after final edits, back-to-back on `CampusSyncTestDB`):**
   - **Run 1 (`dotnet test CampusSync.slnx -c Release --no-build`):** **239/239 PASS** (`0` failed, `0` skipped, `44 s`)
   - **Run 2 (`dotnet test CampusSync.slnx -c Release --no-build`):** **239/239 PASS** (`0` failed, `0` skipped, `41 s`)
5. **Remaining Issues:** None (`0` failing tests, `0` blockers).
