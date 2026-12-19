# Campus Sync — Independent Code Review: Post-Cleanup Test Repair

**Review Date:** 2026-12-19  
**Branch:** `main` (uncommitted working-tree changes over `e67e26c`)  
**Review Mode:** Read-Only Independent Architecture, SQL Concurrency & Security Review  
**Final Verdict:** **APPROVED WITH RECOMMENDATIONS** *(0 blockers; 4 minor non-blocking cleanup recommendations)*

---

## 1. Files Reviewed

| File | Scope | Status |
|---|---|---|
| `backend/CampusSync.Web/Services/ReservationService.cs` | Application concurrency & idempotency fix (`CreateReservationAsync`, `AcquireSlotReservationAppLockAsync`) | **APPROVED WITH RECOMMENDATIONS** |
| `backend/CampusSync.Tests/TestIdentityInitializer.cs` | New test-only Identity initializer | **APPROVED WITH RECOMMENDATIONS** |
| `backend/CampusSync.Tests/CampusSyncTestWebApplicationFactory.cs` | Test host Identity initialization wiring | **APPROVED** |
| `backend/CampusSync.Tests/AuthenticationAndAuthorizationTests.cs` | Pre-client Identity initialization call | **APPROVED** |
| `backend/CampusSync.Tests/IdentitySeedingRegressionTests.cs` | Shared demo-account snapshot & `finally` restoration | **APPROVED WITH RECOMMENDATIONS** |
| `backend/CampusSync.Tests/SchedulingAndReservationTests.cs` | Active-semester filter, 5-day `[Theory]`, different-offering test | **APPROVED WITH RECOMMENDATIONS** |
| `docs/reports/POST_CLEANUP_TEST_REPAIR_REPORT.md` | Repair & verification report | **APPROVED** |

---

## 2. Important Implementation Findings

1. **`ReservationService.cs` (`CreateReservationAsync` & `AcquireSlotReservationAppLockAsync`) — `APPROVED WITH RECOMMENDATIONS`**
   - `sp_getapplock` is correctly acquired inside `tx` (`IDbContextTransaction`) before `originalSchedule` and `existingActiveReservation` lookups, using `@LockOwner = 'Transaction'` and `@LockMode = 'Exclusive'`.
   - Minor recommendation: `tx.RollbackAsync(ct)` at line 195 (and in pre-existing catch blocks) passes the caller's `CancellationToken ct`. If `ct` is already cancelled, `RollbackAsync(CancellationToken.None)` is safer so explicit rollback completes before `await using var tx` disposes.
2. **`TestIdentityInitializer.cs` — `APPROVED WITH RECOMMENDATIONS`**
   - Lines 25–29 accept `string? connectionString = null`, then evaluate `string.IsNullOrWhiteSpace(connectionString) ? verifiedConn : verifiedConn`, ignoring the argument. While safe (it strictly forces `CampusSyncTestDB`), the unused parameter should be removed or validated directly to avoid caller confusion.
3. **`IdentitySeedingRegressionTests.cs` — `APPROVED WITH RECOMMENDATIONS`**
   - Lines 369 (`Production_WithResetPlaceholderFlagEnabled_DoesNotRepairPlaceholderDemoAccount`) and 422 (`NonDevelopment_Staging_DoesNotRepairPlaceholderDemoAccount`) declare `var snapshots = await SnapshotDemoAccountsAsync(sp);` but never use `snapshots` (their `finally` blocks still restore `originalHash`/`originalStamp` directly).
   - Lines 477–485 (`Development_PlaceholderReset_RepairsOnlyDemoPlaceholderIdempotently_WithoutLoggingSecrets`) still populate `originalHash` and `originalStamp` locals that became dead once `finally` was switched to `RestoreDemoAccountsAsync(sp, snapshots)`.
4. **`SchedulingAndReservationTests.cs` — `APPROVED WITH RECOMMENDATIONS`**
   - In `SameTeacher_DifferentTargetOffering_SameReleasedSlot_IsRejected` (lines 1740–1754), if `otherOffering == null`, a new `CourseOffering` is inserted into `CampusSyncTestDB`, but `finally` only deletes `SlotReservations` and `ClassConfirmations` and does not delete the newly created `CourseOffering`. (In the seeded PSTU CSE dataset, `teacher2` already has multiple active offerings, so this branch is not currently hit, but adding conditional cleanup keeps the test self-contained.)

---

## 3. SQL Concurrency Assessment (`APPROVED`)

- **Transaction & Connection Binding:** `AcquireSlotReservationAppLockAsync` opens `_dbContext.Database.GetDbConnection()` if needed and binds `cmd.Transaction = tx.GetDbTransaction()` before executing `sp_getapplock`.
- **Lock Ordering & Ownership:** The lock is acquired immediately after `BeginTransactionAsync(ct)`—**before** any `ClassSchedules`, `ClassConfirmations`, `SlotReservations`, or `ConflictDetectionService` queries—with `@LockOwner = 'Transaction'`, guaranteeing automatic release on commit, rollback, exception, or connection close.
- **Lock Resource Key:** `$"CampusSync:ReserveSlot:{request.OriginalScheduleId}:{request.ClassDate:yyyy-MM-dd}"` (~36–40 chars, well within SQL Server's 255-character `@Resource` limit) uniquely identifies a single released schedule occurrence.
- **Failure & Timeout Handling:** `@LockTimeout = 10000` (10 s). Any return code `< 0` (`-1` timeout, `-2` cancelled, `-3` deadlock victim, `-999` parameter/system error) rolls back `tx` and returns `(false, "Unable to process the reservation right now due to high concurrency. Please try again.", null)`—never falling through to success.
- **Deadlock & Distributed Safety:** Because only one `sp_getapplock` resource is acquired per transaction and it is acquired prior to any table reads/writes, lock-order inversion deadlocks between competing `CreateReservationAsync` calls cannot occur. Enforcement lives in SQL Server, so it works across multiple application instances.
- **Domain Semantics Preserved:**
  - Same teacher + same `TargetOfferingId` -> idempotent replay (`(true, null, dto)`) with `isNewlyCreated = false` (no duplicate `SlotReservation`, `AuditLog`, or `Notification`).
  - Same teacher + different `TargetOfferingId` -> rejected (`(false, "You have already reserved this released slot for a different course offering.", null)`).
  - Different teacher -> rejected (`(false, "This released slot has already been reserved by another teacher (First-Come, First-Served).", null)`).
  - BR-05, BR-06, and filtered unique indexes (`UQ_SlotReservations_Room_Date_Slot_Active`, `UQ_SlotReservations_Teacher_Date_Slot_Active`) remain fully active.

---

## 4. Identity Isolation Assessment (`APPROVED WITH RECOMMENDATIONS`)

- **Database Guardrail:** `TestIdentityInitializer.EnsureTestAccountsInitializedAsync` unconditionally calls `TestConfiguration.GetTestConnectionString()`, which throws `InvalidOperationException` if `InitialCatalog` is not `CampusSyncTestDB`. It cannot touch `CampusSyncDB` or production.
- **Password & Role Integrity:** Uses `PasswordHasher<ApplicationUser>` with `TestConfiguration.GetDemoPassword()`, sets `SecurityStamp`/`ConcurrencyStamp` if missing, and ensures all 4 canonical roles plus the CR + Student dual role on `2302014@student.pstu.ac.bd`.
- **Production Safeguards Intact:** `IdentityDataSeeder.cs` was not modified; `Production` and `Testing` environments still refuse placeholder password repair.
- **Regression Test Cleanup:** Both `Development` placeholder-reset tests snapshot and restore `PasswordHash`, `SecurityStamp`, and `ConcurrencyStamp` for all 4 `IdentityDataSeeder.DemoAccounts` in `finally`, eliminating cross-test state contamination regardless of execution order or assertion failures.

---

## 5. Scheduling Regression Coverage Assessment (`APPROVED WITH RECOMMENDATIONS`)

- **`ConflictBlockedReservation_PersistsAuditLogRecord`:** Now filters `conflictingSchedule` by `cs.IsVerified && cs.CourseOffering.IsActive && cs.CourseOffering.Semester.IsActive`, preventing inactive-semester seeded schedules (such as `ScheduleId = 20` in `SemesterId = 3`) from masking active-semester conflicts.
- **`ConflictBlockedReservation_PersistsAuditLogRecord_AcrossAllTeachingDays`:** Parameterized `[Theory]` covering all 5 teaching days (`DayOfWeek` `1..5`) using deterministic future dates independent of the current calendar weekday. `finally` uses `ExecuteDeleteAsync()` on `SlotReservations`, `ClassConfirmations`, and temporary `ClassSchedules`, avoiding EF Core `ChangeTracker` severed-relationship exceptions.
- **`SameTeacher_DifferentTargetOffering_SameReleasedSlot_IsRejected`:** Directly verifies that a same-teacher request with a different `TargetOfferingId` is rejected and leaves exactly 1 active reservation.

---

## 6. Security Findings (`APPROVED`)

- **SQL Injection:** None. `sp_getapplock` uses `CommandType.StoredProcedure` with strongly typed `DbParameter` bindings (`@Resource`, `@LockMode`, `@LockOwner`, `@LockTimeout`, `@ReturnValue`).
- **Sensitive Data in Logs:** None. Lock failure warning logs only `lockResource` (`OriginalScheduleId` + `ClassDate`) and `sp_getapplock` integer return code.
- **Authorization & Seeding:** No relaxation of role authorization, CSRF, or `IdentityDataSeeder` `Development`-only safeguards.

---

## 7. Issues Requiring Fixes

- **MUST FIX BEFORE COMMIT:** **None** (0 blocking issues).
- **Recommended Minor Cleanups (Non-Blocking):**
  1. Remove unused `snapshots` calls at `IdentitySeedingRegressionTests.cs:369, 422` and dead `originalHash`/`originalStamp` locals at lines 477–485.
  2. Remove the unused `connectionString` parameter in `TestIdentityInitializer.EnsureTestAccountsInitializedAsync`.
  3. Clean up `otherOffering` in `finally` if created in `SameTeacher_DifferentTargetOffering_SameReleasedSlot_IsRejected`.
  4. Use `CancellationToken.None` in `tx.RollbackAsync(CancellationToken.None)` inside `ReservationService.CreateReservationAsync`.

---

## 8. Final Commit Recommendation

**APPROVED WITH RECOMMENDATIONS.**  
The concurrency fix, test isolation improvements, and regression coverage are architecturally sound, secure, and verified (`239/239` passing across repeated runs on `CampusSyncTestDB`). The changes are ready to be committed to `main` (either as-is or after applying the 4 minor non-blocking cleanups above).
