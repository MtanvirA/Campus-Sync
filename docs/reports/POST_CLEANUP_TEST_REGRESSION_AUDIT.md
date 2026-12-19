# Campus Sync — Post-Cleanup Test Regression Audit

**Audit Date:** 2026-12-19 (`Asia/Dhaka` / Saturday)  
**Branch & HEAD:** `main` at `e67e26c` (following cleanup commit `637f6a4`)  
**Target Test Database:** `CampusSyncTestDB` (`Server=localhost;Database=CampusSyncTestDB;...`)  
**Mode:** Read-Only Diagnostic Investigation (zero source, SQL, test, or config edits)

---

## 1. Exact Initial Test Failures

During repository cleanup validation (`docs/REPOSITORY_CLEANUP_REPORT.md`):

1. **Initial run against pre-existing `CampusSyncTestDB` (`231/233` passed, 2 failed):**
   - `SchedulingAndReservationTests.ConflictBlockedReservation_PersistsAuditLogRecord`
     - `Assert.False() Failure` at `SchedulingAndReservationTests.cs:1163` (`Expected: False, Actual: True`).
   - `SchedulingAndReservationTests.ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit`
     - `Assert.All() Failure: 1 out of 2 items in the collection did not pass` at `SchedulingAndReservationTests.cs:1544` (`Teacher reservation conflict (BR-05): You already hold an active reservation for CCE-223 in PME Lab at 09:00-09:40 on 2026-12-20.`).
2. **Run immediately after `database/CREATE_TEST_DATABASE.sql` (`226/233` passed, 7 failed):**
   - Same 2 `SchedulingAndReservationTests` failures (second failure reported `Room double-booking conflict (BR-06): PME Lab is already reserved on 2026-12-20 at 09:00-09:40 by Dr. Md. Samsuzzaman for CCE-223.`).
   - `AuthenticationAndAuthorizationTests.Database_SeedUsers_HaveIdentityPasswordHashesAndRoles` (`System.FormatException: The input is not a valid Base-64 string` at `PasswordHasher.VerifyHashedPassword`, line 145).
   - `AuthenticationAndAuthorizationTests.LoginApi_MultiRoleCR_Returns_CRDashboardRedirect_And_RetainsBothRoles` (`Expected: OK, Actual: InternalServerError`, line 452).
   - `AuthenticationAndAuthorizationTests.LoginApi_StudentOnly_Returns_StudentDashboardRedirect` (`Expected: OK, Actual: InternalServerError`, line 483).
   - `AuthenticationAndAuthorizationTests.LoginApi_AdministratorAndTeacher_PreserveExistingRedirects` (`Expected: OK, Actual: InternalServerError`, line 507).
   - `IdentitySeedingRegressionTests.Development_PlaceholderReset_PreservesValidExistingDemoHash_AndDoesNotTouchNonDemoPlaceholder` (`Assert.Equal() Failure` at line 590: `Expected: "AQAAAAIAAYagAAAAEPrototypeHashAdmin2026!#..."`, `Actual: "AQAAAAIAAYagAAAAEMMoYQ4LXGBv5W1UjcyjyWNTK..."`).

---

## 2. Root Cause Summary & Classification

| Failure / Group | Classification | Root Cause |
|---|---|---|
| `ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit` | **CONFIRMED DEFECT** + **INTERMITTENT FAILURE** | `ReservationService.CreateReservationAsync` runs under SQL Server `READ COMMITTED SNAPSHOT`. When two identical concurrent requests pass the initial `existingActiveReservation` check, Request 1 commits first and Request 2 hits `CheckTeacherConflictAsync` / `CheckRoomConflictAsync`, returning a BR-05/BR-06 conflict error instead of reaching `SaveChangesAsync()` -> `DbUpdateException` -> idempotent replay. |
| `ConflictBlockedReservation_PersistsAuditLogRecord` | **TEST DESIGN DEFECT** | Calendar/DayOfWeek-dependent query bug in test setup: on Saturday `2026-12-19`, `GetNextTeachingDate()` resolves to Sunday `2026-12-20` (`DayOfWeek = 1`). The test queries `ClassSchedules` for `teacher2` at `(DayOfWeek = 1, SlotNumber = 1)` without filtering by active semester (`Semester.IsActive`), finds seeded `ScheduleId = 20` in inactive `SemesterId = 3`, and skips creating an active-semester conflicting schedule. `ConflictDetectionService` rightly ignores inactive semesters (BR-14), so the reservation succeeds. |
| 4 `AuthenticationAndAuthorizationTests` + 1 `IdentitySeedingRegressionTests` failure | **TEST DESIGN DEFECT** + **ENVIRONMENT ISSUE** (No `IdentityDataSeeder` defect) | `CREATE_TEST_DATABASE.sql` seeds `PrototypeHash*` placeholders, and `CampusSyncTestWebApplicationFactory` runs in `"Testing"` (not `"Development"`), so `IdentityDataSeeder` intentionally does not repair placeholders. `AuthenticationAndAuthorizationTests` assumes valid PBKDF2 hashes already exist in `CampusSyncTestDB` (including `samsuzzaman@pstu.ac.bd`, which is not even in `IdentityDataSeeder.DemoAccounts`). Meanwhile, `IdentitySeedingRegressionTests` line 551 mutates `tanvir@admin.pstu.ac.bd` (and the other 3 demo accounts) to `"DifferentDevPassword2026!#"` on a fresh DB without restoring them, poisoning subsequent `AuthenticationAndAuthorizationTests` runs. |

---

## 3. Scheduling Failure Analysis

### 3.1 `ConflictBlockedReservation_PersistsAuditLogRecord`
- **Calendar Dependency:** `SetupTestScheduleAsync` (`SchedulingAndReservationTests.cs:51, 68-69`) sets `SemesterId = 1` as active (`IsActive = 1`, all others `0`) and calls `calendar.GetNextTeachingDate()`. On `2026-12-19` (Saturday), this returns Sunday `2026-12-20` (`sqlDayOfWeek = 1`).
- **Database Evidence (`CampusSyncTestDB`):**
  ```text
  ScheduleId | TeacherId | Email                     | OfferingId | OfferingActive | SemesterId | SemesterActive | RoomId
  1          | 1         | muradul.bashir@pstu.ac.bd | 1          | 1              | 1          | 1              | 11
  14         | 8         | abdul.masud@pstu.ac.bd    | 42         | 1              | 4          | 0              | 13
  20         | 2         | samsuzzaman@pstu.ac.bd    | 38         | 1              | 3          | 0              | 1
  ```
- **Exact Fault (`SchedulingAndReservationTests.cs:1123-1124`):**
  - `teacher2` is `TeacherId = 2` (`samsuzzaman@pstu.ac.bd`).
  - The test queries `context.ClassSchedules.FirstOrDefaultAsync(cs => cs.TeacherId == teacher2.TeacherId && cs.DayOfWeek == sqlDayOfWeek && cs.SlotNumber == schedule.SlotNumber)` **without** checking `cs.CourseOffering.IsActive && cs.CourseOffering.Semester.IsActive`.
  - It matches `ScheduleId = 20` (`SemesterId = 3`, `SemesterActive = 0`), so `conflictingSchedule != null` and the test does not create an active-semester schedule.
  - `ConflictDetectionService.CheckTeacherConflictAsync` (`ConflictDetectionService.cs:55-56`) filters `cs.CourseOffering.IsActive && cs.CourseOffering.Semester.IsActive`, so it rightly finds no conflict and `CreateReservationAsync` succeeds (`success == true`), failing `Assert.False(success)` at line 1163.
- **Why it passed previously:** On other days of the week where `samsuzzaman@pstu.ac.bd` had no seeded Slot 1 schedule in any inactive semester, `conflictingSchedule` was `null`, so the test created a temporary active-semester schedule and passed.

### 3.2 `ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit`
- **Transaction & Isolation Level:** `CampusSyncTestDB` has `READ_COMMITTED_SNAPSHOT ON` (`CREATE_TEST_DATABASE.sql:26`). `ReservationService.CreateReservationAsync` (`ReservationService.cs:184`) starts a default `ReadCommitted` transaction.
- **Race Condition:**
  1. Request A and Request B both enter `CreateReservationAsync` for the same `(OriginalScheduleId, ClassDate, TargetOfferingId)` and same `teacherUserId`.
  2. Both execute `existingActiveReservation` (`ReservationService.cs:232-241`) before either commits; both see `null`.
  3. Request A passes `CheckTeacherConflictAsync` (line 256) and `CheckRoomConflictAsync` (line 272), inserts `SlotReservation`, and commits at line 303.
  4. Request B then executes `CheckTeacherConflictAsync` or `CheckRoomConflictAsync` (which reads the latest committed snapshot under RCSI), detects Request A's committed reservation, and returns `(false, "Teacher reservation conflict (BR-05)...", null)` or `(false, "Room double-booking conflict (BR-06)...", null)`.
  5. Request B never reaches `SaveChangesAsync()` (line 302) -> `DbUpdateException` -> idempotent replay (lines 329–346).
- **Repeatability:** Failed in both full-suite runs during cleanup (once with BR-05, once with BR-06), then passed **5/5** in isolated runs (`task-184`), confirming timing-dependent concurrency behavior.

---

## 4. Identity Seeding Failure Analysis

1. **Fresh DB State (`CREATE_TEST_DATABASE.sql`):** All 94 users are seeded with non-Base64 `PrototypeHash*` strings (e.g., `AQAAAAIAAYagAAAAEPrototypeHashAdmin2026!#`).
2. **Test Host Environment (`CampusSyncTestWebApplicationFactory.cs:16`):** Sets `builder.UseEnvironment("Testing")`.
3. **Seeder Guardrails (`IdentityDataSeeder.cs:236-241`):** `SeedDemoAccountsAsync` restricts placeholder repair strictly to `Development` + explicit `ResetPlaceholderDemoPasswords=true` + configured `DemoPassword`. Thus, startup seeding in `Testing` intentionally leaves `PrototypeHash*` untouched.
4. **Why `AuthenticationAndAuthorizationTests` Fails:**
   - `Database_SeedUsers_HaveIdentityPasswordHashesAndRoles` (`AuthenticationAndAuthorizationTests.cs:127-147`) calls `passwordHasher.VerifyHashedPassword(...)` against 5 accounts including `samsuzzaman@pstu.ac.bd` (which is **not** in `IdentityDataSeeder.DemoAccounts` and still holds `AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#` in `CampusSyncTestDB`). Passing `PrototypeHash*` to `PasswordHasher` throws `FormatException` (invalid Base-64).
   - `LoginApi_*` tests (`lines 449, 480, 506, 520`) POST to `/Account/LoginApi`, where `SignInManager.PasswordSignInAsync` throws the same `FormatException` -> unhandled 500 `InternalServerError`.
5. **Why `IdentitySeedingRegressionTests` Failed Once, Then Passed & Poisoned Subsequent Runs:**
   - `Development_PlaceholderReset_PreservesValidExistingDemoHash_AndDoesNotTouchNonDemoPlaceholder` (`IdentitySeedingRegressionTests.cs:540-605`) assumes `tanvir@admin.pstu.ac.bd` already has a non-placeholder hash, then runs `IdentityDataSeeder.SeedAsync` in `Development` with `ResetPlaceholderDemoPasswords=true` and `DemoPassword = "DifferentDevPassword2026!#"`.
   - On a fresh DB, `IdentityDataSeeder` rightly repairs `PrototypeHashAdmin2026!#` (and the other 3 demo accounts) to `"DifferentDevPassword2026!#"`—causing line 590 (`Assert.Equal(validDemoOriginalHash, adminAfter.PasswordHash)`) to fail **and** leaving all 4 demo accounts in `CampusSyncTestDB` with `"DifferentDevPassword2026!#"` (never restored in `finally`).
   - On subsequent runs (e.g., `task-190`), `IdentitySeedingRegressionTests` passes **12/12**, while `AuthenticationAndAuthorizationTests` fails **4/35** (`Password hash verification failed for tanvir@admin.pstu.ac.bd`) because `TestConfiguration.GetDemoPassword()` defaults to `"CampusSync2026!#"`.

---

## 5. Test Database Isolation Analysis

- `backend/CampusSync.Tests/appsettings.Test.json` targets `Server=localhost;Database=CampusSyncTestDB;...`.
- `TestConfiguration.GetTestConnectionString()` (`TestConfiguration.cs:37-43`) parses `InitialCatalog` and throws `InvalidOperationException` if it is anything other than `CampusSyncTestDB`.
- `CampusSyncTestWebApplicationFactory.cs` overrides both `ConnectionStrings:CampusSyncConnection` and `ConnectionStrings:TestDatabase` with `TestConfiguration.GetTestConnectionString()`.
- **Isolation Status:** **Verified intact.** `CampusSyncDB` was never touched.

---

## 6. Test-Order and Parallel Execution Findings

- `backend/CampusSync.Tests/TestCollectionOrder.cs` sets `[assembly: CollectionBehavior(DisableTestParallelization = true)]` (sequential xUnit execution).
- Despite sequential execution, multiple test classes share the single persistent `CampusSyncTestDB` instance and mutate shared rows (`Users.PasswordHash`, `Semesters.IsActive`, `ClassSchedules`, `SlotReservations`, `ClassConfirmations`) without full transactional rollback or `finally` restoration.
- As a result, `IdentitySeedingRegressionTests` and `AuthenticationAndAuthorizationTests` are **order-dependent** after a fresh `CREATE_TEST_DATABASE.sql` run.

---

## 7. Exact Commands Executed & External Log Locations

All diagnostic logs were saved outside the repository in `C:\Users\tanvi\CampusSync_Test_Audit_Logs_20261219\`:

1. `sqlcmd -S . -d CampusSyncTestDB -E -C -W -Q "..."` -> `db_state.txt`
2. `dotnet restore CampusSync.slnx` & `dotnet build CampusSync.slnx -c Release --no-restore` (0 warnings, 0 errors, 12.08 s)
3. `dotnet test backend\CampusSync.Tests\CampusSync.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~ConflictBlockedReservation_PersistsAuditLogRecord"` (3x) -> `conflict_blocked_run_1..3.log`
4. `dotnet test backend\CampusSync.Tests\CampusSync.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit"` (5x) -> `concurrent_dup_run_1..5.log`
5. `dotnet test backend\CampusSync.Tests\CampusSync.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~SchedulingAndReservationTests"` -> `SchedulingAndReservationTests.log`
6. `dotnet test backend\CampusSync.Tests\CampusSync.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~AuthenticationAndAuthorizationTests"` -> `AuthenticationAndAuthorizationTests.log`
7. `dotnet test backend\CampusSync.Tests\CampusSync.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~IdentitySeedingRegressionTests"` -> `IdentitySeedingRegressionTests.log`
8. `dotnet test CampusSync.slnx -c Release --no-build` -> `full_suite.log`

---

## 8. Full Test Results and Repeatability

| Scope | Runs | Result | Repeatability |
|---|---:|---|---|
| `ConflictBlockedReservation_PersistsAuditLogRecord` (isolated) | 3 | **0/3 PASS** (3/3 FAIL) | Deterministic failure on Saturday `2026-12-19` (`testDate = 2026-12-20`) |
| `ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit` (isolated) | 5 | **5/5 PASS** | Intermittent (failed in 2/2 prior full-suite runs, passed 5/5 isolated) |
| `SchedulingAndReservationTests` (class) | 1 | **40/41 PASS** (1 FAIL) | `ConflictBlockedReservation_PersistsAuditLogRecord` failed |
| `AuthenticationAndAuthorizationTests` (class) | 1 | **31/35 PASS** (4 FAIL) | 4 demo-account hash/login failures (`DifferentDevPassword2026!#` left by prior run) |
| `IdentitySeedingRegressionTests` (class) | 1 | **12/12 PASS** | Passes once demo accounts no longer hold `PrototypeHash*` |
| Full Suite (`CampusSync.slnx`) | 1 | **228/233 PASS** (5 FAIL, 18 s) | `ConflictBlockedReservation_PersistsAuditLogRecord` + 4 `AuthenticationAndAuthorizationTests` |

---

## 9. Whether Any Application Defect Exists

- **Confirmed Application Defect (`ReservationService.cs`):** Yes — `CreateReservationAsync` (`backend/CampusSync.Web/Services/ReservationService.cs:232-285`) does not serialize or short-circuit idempotent same-teacher/same-offering duplicate requests before `CheckTeacherConflictAsync` / `CheckRoomConflictAsync` under `READ COMMITTED SNAPSHOT`, causing concurrent duplicate clicks to intermittently return BR-05/BR-06 conflict errors instead of idempotent success.
- **No Defect in `IdentityDataSeeder.cs`:** `IdentityDataSeeder` is behaving **exactly as designed** (restricting placeholder repair to `Development` and repairing `PrototypeHash*` on demo accounts when `ResetPlaceholderDemoPasswords=true`).

---

## 10. Recommended Narrowly Scoped Repair Plan

1. **Fix `ReservationService.CreateReservationAsync` idempotency under concurrency:**
   - Either acquire an explicit transaction-scoped lock (e.g., `UPDLOCK, HOLDLOCK` / `sp_getapplock` keyed on `(OriginalScheduleId, ClassDate)`) before `existingActiveReservation`, or handle same-teacher/same-offering active reservations cleanly inside the conflict/idempotency path so concurrent duplicate requests consistently return `(true, null, dto)` and create 1 reservation + 1 audit log.
2. **Fix `ConflictBlockedReservation_PersistsAuditLogRecord` (`SchedulingAndReservationTests.cs:1123-1124`):**
   - Filter `conflictingSchedule` by `cs.CourseOffering.IsActive && cs.CourseOffering.Semester.IsActive` so an inactive-semester schedule (`ScheduleId = 20`) never masks creating an active-semester conflicting schedule.
3. **Fix Test DB Identity Initialization & Test Isolation:**
   - Seed/repair the 4 demo accounts to `TestConfiguration.GetDemoPassword()` once in a shared test-suite fixture (or `TestDatabaseFixture`) when initializing `CampusSyncTestDB`.
   - Update `Database_SeedUsers_HaveIdentityPasswordHashesAndRoles` to either exclude `samsuzzaman@pstu.ac.bd` (not in `DemoAccounts`) or initialize it explicitly in test setup.
   - Update `IdentitySeedingRegressionTests.Development_PlaceholderReset_PreservesValidExistingDemoHash_AndDoesNotTouchNonDemoPlaceholder` to restore `tanvir@admin.pstu.ac.bd`'s original hash/stamp (or run against an isolated non-demo/cloned user) in `finally`.

---

## 11. Recommended Additional Regression Tests

1. **Day-of-Week Parameterized Conflict Test:** Run `ConflictBlockedReservation_PersistsAuditLogRecord` across all 5 teaching days (`DayOfWeek` 1..5) using `[Theory]` so inactive-semester schedules on any day (including Sunday `DayOfWeek = 1`) are covered.
2. **Deterministic Concurrency Barrier Test:** Use a `TaskCompletionSource` / barrier or stress loop (e.g., 10x repeated concurrent duplicate requests) on `ReservationService.CreateReservationAsync` to verify 100% idempotent replay under `READ COMMITTED SNAPSHOT`.
3. **Fresh-DB Test Order Independence Check:** Verify `AuthenticationAndAuthorizationTests` and `IdentitySeedingRegressionTests` pass in any order immediately after `CREATE_TEST_DATABASE.sql`.
