# Campus Sync — Forensic Restoration Audit (Read-Only)

**Audit Date:** 2026-12-15  
**Repository:** `e:\Projects\System Analysis and Design\Campus_Sync`  
**Audit Mode:** Strictly read-only forensic inspection (zero code, SQL, dependency, configuration, or UI changes made)  
**Production Readiness Verdict:** **NOT PRODUCTION-READY** — Critical security vulnerabilities (arbitrary file read/delete, 14 state-changing endpoints missing CSRF validation, hardcoded login credentials in Razor view), widespread active-semester (BR-14) leakage, broken student/CR notification mark-read and course workspace bindings, conflicting SQL setup paths with non-loginable `PrototypeHash*` seeds, and EOL `.NET 8` multi-targeting with `8.0.11` packages must be remediated before release.

> **Proposal Source-of-Truth Note:** No standalone CIT-222 proposal document (PDF/DOCX/MD) was attached or present inside the workspace during this audit (the only `.pdf` in the repository is a sample uploaded resource at `backend/CampusSync.Web/App_Data/Resources/offerings/1/98e0fec9a0ae4c13a789830389ea4933.pdf`). Proposal requirements and `BR-01` through `BR-15` below were traced against the repository's CIT-222 specification artifacts (`README.md`, `database/README.md`, `database/BACKEND_RULES.md`, `docs/BUSINESS_RULE_TRACEABILITY.md`, `docs/PHASE_3D_BUSINESS_RULE_MAPPING.md`, `docs/PHASE_3E_BUSINESS_RULE_MAPPING.md`, `docs/FINAL_FEATURE_SET.md`). Re-verify against the original uploaded CIT-222 proposal PDF once provided.

---

## 1. Executive Summary & Actual Current Build Result

### 1.1 Git & Working Tree Snapshot State
- **Current Branch:** `main` at `2665753` (`fix: restore admin CRUD and reservation picker UX`), up to date with `origin/main`.
- **Recent Commits (3 total):**
  - `2665753` — `fix: restore admin CRUD and reservation picker UX`
  - `21febc9` — `Add GitHub Pages deployment`
  - `5d7fbc6` — `Front end finished`
- **Tracked Unstaged Modifications:** **36 files** (`+6,728 / -363` lines), covering `.gitignore`, `README.md`, and 34 files under `frontend/`.
- **Untracked Working Tree Assets (substantial uncommitted implementation):**
  - Root: `CampusSync.slnx`, `START.bat`, `start-campus-sync.bat` (plus empty `scratch/` and `tmp_validation/` folders).
  - Backend: Entire `backend/CampusSync.Web/` (15 controllers, 20 services, 20 entities, 4 keyless views, Razor views, `appsettings*.json`) and `backend/CampusSync.Tests/` (11 test classes + harness).
  - Database: `database/01_create_database.sql` through `12_course_discussions.sql`, `CREATE_TEST_DATABASE.sql`, `RESET_DATABASE.sql`, `database/README.md`, `database/BACKEND_RULES.md`, `database/EF_CORE_MAPPING_PLAN.md`, `database/erd.mmd` (while older `database/schema.sql`, `seed.sql`, `queries.sql` are tracked).
  - Frontend API Layer: `frontend/js/{admin-api,api-client,auth,config,cr-api,student-api,teacher-api}.js`.
  - Docs: 50 pre-existing markdown files under `docs/`.

### 1.2 Installed .NET Toolchain & Actual Build/Discovery Results
Executed directly on the current working tree (2026-12-15):

| Check | Exact Command | Result | Observed Evidence |
| :--- | :--- | :---: | :--- |
| SDKs | `dotnet --list-sdks` | **PASS** | `10.0.405 [C:\Program Files\dotnet\sdk]` (**only .NET 10 SDK installed; no .NET 8 SDK**) |
| Runtimes | `dotnet --list-runtimes` | **PARTIAL** | `Microsoft.AspNetCore.App 10.0.16`, `Microsoft.NETCore.App 6.0.36 / 8.0.34 / 10.0.16`, `Microsoft.WindowsDesktop.App 6.0.36 / 8.0.34 / 10.0.16`. **Missing: `Microsoft.AspNetCore.App 8.0.x`!** |
| Restore | `dotnet restore CampusSync.slnx` | **PASS** | Exit `0` (2.39 min). Restored `CampusSync.Web.csproj` and `CampusSync.Tests.csproj` for `net8.0;net10.0`. |
| Build | `dotnet build CampusSync.slnx --no-restore` | **PASS** | Exit `0` (15.30s), **0 Warning(s), 0 Error(s)** across both `net8.0` and `net10.0` (compiled `net8.0` using NuGet targeting pack). |
| Test Discovery (`net10.0`) | `dotnet test backend\CampusSync.Tests\CampusSync.Tests.csproj --no-build -f net10.0 --list-tests` | **PASS** | Exit `0`. Discovered **183 executable test cases** across 11 classes (163 `[Fact]` + 3 `[Theory]` with 20 `[InlineData]` rows). |
| Test Discovery (`net8.0`) | `dotnet test backend\CampusSync.Tests\CampusSync.Tests.csproj --no-build -f net8.0 --list-tests` | **FAIL (Host Crash)** | `TestPlatformException`: `testhost.exe` exited — **missing framework `'Microsoft.AspNetCore.App', version '8.0.0' (x64)`** (only `10.0.16` present). |
| Integration Test Execution | *(Not executed — read-only audit)* | **NOT RUN** | Per read-only audit scope, no mutating test run was executed. Historic reports claiming "140/140 PASS" are **not** current proof. |
| SQL Server Availability | `Get-Service *SQL*` & read-only `sqlcmd` | **ONLINE** | `MSSQLSERVER` is `Running`. Both `CampusSyncDB` (94 users, `IDENTITY_V3_PBKDF2`) and `CampusSyncTestDB` (97 users, `IDENTITY_V3_PBKDF2`) are `ONLINE` on `localhost`. `sqllocaldb` is **not installed**. |

### 1.3 Target Framework & Package Incompatibility Analysis (`.NET 10 LTS` Evaluation)
- **Current State (`backend/CampusSync.Web/CampusSync.Web.csproj:4,11-16`, `backend/CampusSync.Tests/CampusSync.Tests.csproj:4,11-15`):**
  - Both projects multi-target `<TargetFrameworks>net8.0;net10.0</TargetFrameworks>`.
  - Both projects pin **EOL .NET 8 packages** across *both* TFMs:
    - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` `8.0.11`
    - `Microsoft.EntityFrameworkCore.Design` `8.0.11`
    - `Microsoft.EntityFrameworkCore.SqlServer` `8.0.11`
    - `Microsoft.AspNetCore.Mvc.Testing` `8.0.11`
  - **Contradiction:** `README.md:13` and `docs/FINAL_PROJECT_STATUS.md:29` falsely claim **EF Core 10.0**, while actual packages are `8.0.11`.
  - **Runtime Failure:** Running `dotnet test CampusSync.slnx` or `dotnet run` targeting `net8.0` crashes on this machine because `Microsoft.AspNetCore.App 8.0.0` is absent.
- **Coherent `.NET 10 LTS` Target Evaluation (Recommended):**
  - `.NET 8` reached End of Support in **November 2026**. `.NET 10` is the active **LTS** release (supported through November 2028) and SDK `10.0.405` + `Microsoft.AspNetCore.App 10.0.16` are already installed.
  - Consolidating both projects to single `<TargetFramework>net10.0</TargetFramework>` and upgrading `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, and `Microsoft.AspNetCore.Mvc.Testing` to coherent `10.0.x` releases removes the broken `net8.0` test host failure, aligns runtime and package security baselines, and eliminates multi-TFM build overhead.
  - **Migration Risks to Verify When Executing (not in this prompt):** EF Core 10 breaking changes (e.g., parameterized collection translation, `ExecuteUpdate`/JSON changes, Identity API signatures, `WebApplicationFactory` hosting behavior) must be validated via full `CampusSyncTestDB` integration test execution after the upgrade.

---

## 2. Architecture Map

```text
Browser (Vanilla HTML5 / ES2022 JS / Modular CSS)
  ├── Static Frontend: frontend/{index.html, login.html, admin/*, teacher/*, student/*, cr/*}
  │   └── Shared JS: config.js -> api-client.js (credentials:"include", X-CSRF-TOKEN) -> auth.js -> dashboard.js
  │   └── Role APIs: admin-api.js (+ admin.js), teacher-api.js (+ teacher-workflow.js), student-api.js, cr-api.js
  │   └── Dead/Orphaned JS: mock-data.js (83 KB), navigation.js, schedule.js (0 HTML references)
  └── Legacy Razor Views: Views/Home/{Index,Status,Privacy}, Views/Account/{Login,AccessDenied}, Views/Admin/*, Views/{Teacher,Student,CR}/Dashboard
        │
        ▼ HTTP/HTTPS (Same-Origin Static + MVC/JSON Controllers)
ASP.NET Core Web Host (backend/CampusSync.Web/Program.cs)
  ├── Static Files: wwwroot + physical mount of ../../frontend at RequestPath="" (NO UseDefaultFiles!)
  ├── Middleware: HttpsRedirection -> StaticFiles -> Routing -> CORS ("FrontendDevCors" ALWAYS ON) -> Auth -> AuthZ
  ├── Default Route: "/" -> HomeController.Index (Razor "Phase 3A" scaffold, NOT frontend/index.html!)
  ├── Identity: Cookie "CampusSync.Auth" (HttpOnly, SameSite=Lax, 8h sliding, NO SecurePolicy=Always, 302 on API 401/403)
  ├── 15 Controllers: Home, Account, Admin, Teacher, Student, CR, Schedule, Reservation, Course, Resource,
  │                   Assignment, AssignmentSubmission, Notice, Notification, Discussion
  ├── 20 Services + 1 Hosted Worker:
  │   ├── Core/Auth: CurrentUserService, ApplicationUserClaimsPrincipalFactory, AuditService, CourseAccessService
  │   ├── Scheduling: CampusCalendarService, ScheduleConfirmationService, ScheduleReleaseService,
  │   │               ScheduleCutoffBackgroundService (1-min PeriodicTimer), ReservationService, ConflictDetectionService
  │   ├── Academic/Workspace: AcademicManagementService, CourseWorkspaceService, ResourceService,
  │   │                       AssignmentService, AssignmentSubmissionService, NoticeService, NotificationService, DiscussionService
  │   └── Analytics: DashboardService, ReportingService
  └── Data Layer: CampusSyncDbContext (EF Core 8.0.11 -> SQL Server)
        ├── 22 Domain Entities + 6 ASP.NET Identity Tables (extending dbo.Users)
        └── 4 Keyless Views (mapped in DbContext, NEVER queried anywhere in application)
              │
              ▼ SQL Server (localhost)
        CampusSyncDB (Dev/App)  |  CampusSyncTestDB (Isolated Tests)
```

### 2.1 Root URL `/` vs `frontend/index.html` & GitHub Pages Audit
- **Root URL `/` Mismatch (`Program.cs:154-174`, `Controllers/HomeController.cs:21-24`, `Views/Home/Index.cshtml:1-56`):**
  - `Program.cs:157-162` serves `frontend/` via `UseStaticFiles` without calling `UseDefaultFiles()`.
  - Therefore `GET /index.html` serves `frontend/index.html`, whereas **`GET /`** falls through to MVC `{controller=Home}/{action=Index}` and renders the developer scaffold `Views/Home/Index.cshtml` ("Phase 3A: Backend Foundation") with direct buttons to unauthenticated `/Home/Status` and `/health`.
  - Additionally, `frontend/index.html:38` loads only `js/app.js` (missing `config.js`, `api-client.js`, `auth.js`), so authenticated users landing on `/index.html` are not redirected to their portal.
- **GitHub Pages Deployment (`.github/workflows/deploy.yml:28-35`):**
  - **Static files only — NOT a functional full-stack system.** The workflow uploads only `./frontend` to GitHub Pages. There is no ASP.NET Core host and no SQL Server database on GitHub Pages. Because `frontend/js/config.js` defaults API calls to same-origin relative URLs (`/Account/LoginApi`, `/Admin/Api/...`), every login and data fetch fails with 404/405 on GitHub Pages.

### 2.2 Demo Authentication Mismatch Investigation
| Artifact | State / Behavior | Impact |
| :--- | :--- | :--- |
| `database/06_seed_data.sql:121-223` & `CREATE_TEST_DATABASE.sql:1527-1629` | Seeds 94 PSTU CSE users with **invalid non-Base64 placeholder strings** (`AQAAAAIAAYagAAAAEPrototypeHash...`). | **No user can authenticate** on any freshly built DB from SQL scripts alone. |
| `backend/CampusSync.Web/Data/IdentityDataSeeder.cs:96-102, 213-283` | `SeedDemoAccounts` defaults to `false` (`appsettings.json:16`). Even when enabled, `:98` & `:279-283` **refuse to overwrite** existing users or `PrototypeHash*` strings (only logs a warning). Also `:258` writes `Role = "Administrator"` / `"ClassRepresentative"` when inserting new users, **violating `CK_Users_Role`** (`03_create_constraints.sql:89` allows only `'admin','teacher','student','cr'`). | Turning on `SeedDemoAccounts` cannot repair SQL-seeded `PrototypeHash*` users, and crashes on an empty DB with a SQL `CHECK` constraint violation. |
| Existing Local `CampusSyncDB` & `CampusSyncTestDB` | Read-only check confirmed all 94 users in local `CampusSyncDB` and 97 users in `CampusSyncTestDB` currently hold `IDENTITY_V3_PBKDF2` hashes (`AQAAAA...` without `PrototypeHash`), likely migrated manually in an earlier session. | Works *only* on this developer's pre-migrated local DB; **breaks on every fresh DB setup or CI rebuild**. |
| `README.md:81-86` & `start-campus-sync.bat:45-53` | Publishes plaintext password `CampusSync2026!#` for `tanvir@admin.pstu.ac.bd`, `muradul.bashir@pstu.ac.bd`, `2302002@student.pstu.ac.bd`, `2302014@student.pstu.ac.bd` as "VERIFIED DEMO CREDENTIALS". | Misleading on fresh DBs; also exposes plaintext credentials in `start-campus-sync.bat` and `Views/Account/Login.cshtml:59-78` (which lists deleted prototype emails `admin@pstu.ac.bd`, `dr.ayesha@pstu.ac.bd`, etc. without `IsDevelopment()` guard). |
| `docs/DEMO_ACCOUNTS.md:15-20` & `docs/KNOWN_LIMITATIONS.md:12` | Lists completely obsolete/non-existent prototype emails (`dr.ayesha@pstu.ac.bd`, `nafis.ahmed@pstu.ac.bd`, `cr.rafiul@pstu.ac.bd`). | Contradicts `06_seed_data.sql` and `README.md`. |

---

## 3. Schedule Lifecycle End-to-End Trace

1. **Next-Day Class List Generation**
   - `CampusCalendarService.cs:9-94` resolves `Bangladesh Standard Time` -> `Asia/Dhaka` -> fixed `UTC+6`; `IsTeachingDay` excludes Fri/Sat (Sun–Thu teaching week); `GetNextTeachingDate` maps Thu/Fri/Sat -> Sunday.
   - `ScheduleController.NextTeachingDay` (`:31-48`) -> `ScheduleConfirmationService.GetTeacherNextTeachingDayScheduleAsync` (`:30-118`) queries `ClassSchedules` by `TeacherId`, `DayOfWeek`, `IsVerified`, defaulting missing `ClassConfirmations` rows to `"Pending"` (or in-memory `"AutoReleased"` if past 9 PM).
   - **Gaps:** Omits `Semester.IsActive` & `CourseOffering.IsActive` (`:53`), leaking 4 inactive seeded semesters onto the teacher's list; ignores `SecondaryTeacherId`.
2. **Confirm / Decline Flow**
   - `ScheduleController.Confirm` (`:63-92`) & `Decline` (`:94-123`) -> `ScheduleConfirmationService.ConfirmClassAsync` (`:120-243`) & `DeclineClassAsync` (`:245-376`). Both enforce `schedule.TeacherId == teacher.TeacherId` and `IsPastConfirmationDeadline` (9:00 PM Dhaka on `classDate - 1`).
   - **Defects:** `ConfirmClassAsync` (`:173-198`) **never calls `SaveChangesAsync()`** (persisted only accidentally via `NotificationService.CreateNotificationAsync:67` on the shared `DbContext`); `DeclineClassAsync` (`:260-278`) omits BR-14 `Semester.IsActive` check and allows overwriting `AutoReleased` (`:290-297`); neither validates that `classDate`'s weekday matches `schedule.DayOfWeek` or is a teaching day (`:151, :273`).
3. **9:00 PM Dhaka Cutoff & Automatic Release**
   - `ScheduleCutoffBackgroundService.cs:17-62` runs on startup (missed-cutoff recovery for `today` and `nextTeachingDate`) and polls every 1 minute via `PeriodicTimer`.
   - `ScheduleReleaseService.ExecuteAutomaticReleaseAsync` (`:30-217`) marks unconfirmed (`null`/`Pending`) schedules `AutoReleased` inside an execution strategy + transaction.
   - **Defects:** No `Semester.IsActive` / `CourseOffering.IsActive` filter (`:79-86`), releasing inactive semesters; no `UPDLOCK` or `DbUpdateException` (`2601`/`2627`) catch for manual+background races (`:75, 210-215`); runs N+1 `SELECT`s inside a SQL transaction every minute for ~27h/day after cutoff; manual admin `TriggerAutoRelease` logs `ActorName="Campus Sync System"` instead of the admin actor (`:183-193`).
4. **Released-Slot Inventory**
   - `ReservationController.AvailableSlots` (`:28-39`) -> `ReservationService.GetAvailableReleasedSlotsAsync` (`:41-125`) queries `ClassConfirmations` in `Declined`/`AutoReleased`, rejecting past dates and elapsed same-day slots.
   - **Defects:** Does **not** exclude already-reserved slots (`:122` returns them with `ReservationStatus="Reserved"`), and omits `Semester.IsActive`, `CourseOffering.IsActive`, and `Room.IsAvailable` filters (`:67`).
5. **FCFS Reservation & Conflict Checks**
   - `ReservationService.CreateReservationAsync` (`:135-374`) verifies active teacher, active offering/semester, `PrimaryTeacherId == teacher.TeacherId`, future slot, available room, released status, and no active reservation for `(OriginalScheduleId, ClassDate)`. Relies on SQL Server filtered unique indexes (`04_create_indexes.sql:55-71`) caught at `:361-366` (no `UPDLOCK`; EF `EntityConfigurations.cs:372-413` omits these 3 unique indexes).
   - `ConflictDetectionService.cs:23-220` checks teacher (including `SecondaryTeacherId`) and room overlaps against `ClassSchedules` (skipping `Declined`/`AutoReleased`) and active `SlotReservations` using strict interval overlap (allowing back-to-back).
   - **Defects:** **Zero section/student double-booking check** (a makeup class can overlap the target section's own routine!); `ConflictDetectionService` lacks `Semester.IsActive` filter (`:52, :139`), causing false conflicts from inactive semesters; conflict-blocked `AuditLogs` writes at `ReservationService.cs:244-256, 270-282` are **rolled back and lost** when the transaction disposes without commit; `CancelReservationAsync` (`:398-404`) permits cancelling past or completed reservations; `"Completed"` status is never transitioned anywhere.
6. **Notifications & Audit Trail**
   - Confirm -> teacher + enrolled students (`ScheduleConfirmationService.cs:198-227`) + Audit (`Schedule`).
   - Decline -> enrolled students + all other active teachers (`:322-360`) + Audit (`Schedule`).
   - Auto-Release -> deduplicated enrolled students (generic message) + all active teachers (`ScheduleReleaseService.cs:149-180`) + Audit (`System`).
   - Reserve -> reserving teacher + target offering students (`ReservationService.cs:303-332`) + Audit (`Reservation`).
   - Cancel Reservation -> reserving teacher + target offering students (`:407-436`) + Audit (`Reservation`); **other teachers are not notified** that the slot re-entered open inventory.

---

## 4. Proposal & Business Rule Traceability Matrix (`BR-01` – `BR-15` + Core Workflows)

> **Documentation Numbering Conflict Found:** `docs/BUSINESS_RULE_TRACEABILITY.md:75,134,145` defines BR-07 (Teacher-Offering Reservation), BR-12 (Extensions), and BR-13 (Resubmission), conflicting with `README.md:37-42`, `database/README.md:101-107`, and `docs/PHASE_4F_BUSINESS_RULE_FINAL_AUDIT.md:17-23` (BR-07 Admin Authority, BR-12 Resource Ownership, BR-13 Auth/RBAC). Both definitions are traced below.

| Requirement / Rule | Controller(s) | Service(s) | Entity / Schema | Frontend Page(s) | Automated Test(s) (Declared; **NOT RUN**) | Classification | Key Evidence / Gaps |
| :--- | :--- | :--- | :--- | :--- | :--- | :---: | :--- |
| **BR-01** Confirmation before 9:00 PM BST | `ScheduleController` (`:31-123`) | `CampusCalendarService`, `ScheduleConfirmationService` | `ClassConfirmations`, `UQ_ClassConfirmations_Schedule_ClassDate` | `teacher/confirmations.html`, `teacher-workflow.js` | `SchedulingAndReservationTests`, `TeacherWorkflowIntegrationTests`, `BackendHardeningAndValidationTests` | **PARTIAL** | `ConfirmClassAsync` lacks `SaveChangesAsync`; no weekday-vs-date validation; `vw_TeacherTomorrowSchedule` uses 9 PM UTC; inactive semesters leak into next-day list. |
| **BR-02** Auto-release unconfirmed after 9 PM | `ScheduleController.TriggerAutoRelease` (`:125`) | `ScheduleCutoffBackgroundService`, `ScheduleReleaseService` | `ClassConfirmations` (`AutoReleased`) | `teacher/confirmations.html` | `SchedulingAndReservationTests` (`:219,244,703,803`), `BackendHardeningAndValidationTests` (`:417`) | **PARTIAL** | Missing `Semester.IsActive` filter; no lock/unique-violation catch for concurrent manual+worker run; 1-min N+1 DB polling churn; manual trigger loses admin actor attribution. |
| **BR-03** Released-slot inventory | `ReservationController.AvailableSlots` (`:28`) | `ReservationService.GetAvailableReleasedSlotsAsync` (`:41`) | `ClassConfirmations`, `vw_AvailableReleasedSlots` (unused) | `teacher/reservations.html`, `teacher-workflow.js` | `SchedulingAndReservationTests` (`:148,261,618`), `TeacherWorkflowIntegrationTests` (`:217`) | **PARTIAL** | Returns already-reserved slots in list; omits `Semester.IsActive`, `CourseOffering.IsActive`, and `Room.IsAvailable` filters; `DeclineClassAsync` omits BR-14 check. |
| **BR-04** FCFS reservation & concurrency | `ReservationController.Reserve`, `Cancel` (`:90,115`) | `ReservationService` (`:135-452`) | `SlotReservations`, 3 filtered unique indexes (`04_create_indexes.sql:55-71`) | `teacher/reservations.html`, `admin/reservations.html` | `SchedulingAndReservationTests` (`:346,391,744,835`), `TeacherWorkflowIntegrationTests` (`:217,435`), `BackendHardeningAndValidationTests` (`:280`) | **PARTIAL** | Works against SQL-scripted DB via unique indexes, but EF config omits all 3 unique indexes; conflict audit logs roll back; `CancelReservationAsync` permits cancelling past slots; no `"Completed"` transition. |
| **BR-05** Teacher overlap conflict prevention | `ReservationController.CheckConflicts`, `Reserve`; `AdminController.ApiCreateSchedule/Update` | `ConflictDetectionService.CheckTeacherConflictAsync` (`:23-107`) | `ClassSchedules`, `SlotReservations`, `UQ_SlotReservations_Teacher_Date_Slot_Active` | `teacher/reservations.html`, `admin/schedules.html` | `SchedulingAndReservationTests` (`:280,324`), `TeacherWorkflowIntegrationTests` (`:267`), `AdminApiIntegrationTests` (`:471`) | **PARTIAL** | `ConflictDetectionService` leaks inactive semesters; `AdminController` ignores `SecondaryTeacherId`; `CheckConflicts` has cross-teacher IDOR (`ReservationController.cs:50`). |
| **BR-06** Room double-booking prevention | `ReservationController`, `AdminController` | `ConflictDetectionService.CheckRoomConflictAsync` (`:109-195`) | `UQ_ClassSchedules_Day_Slot_Room`, `UQ_SlotReservations_Room_Date_Slot_Active` | `teacher/reservations.html`, `admin/schedules.html` | `SchedulingAndReservationTests` (`:302,324`), `BackendHardeningAndValidationTests` (`:401`), `AdminApiIntegrationTests` (`:471`) | **PARTIAL** | Inactive-semester leakage in `ConflictDetectionService`; **no section/student double-booking check anywhere** in reservation or admin schedule creation. |
| **BR-07** Admin master authority & offering ownership | `AdminController` (`[Authorize(Roles="Administrator")]`), `ReservationController` | `AcademicManagementService`, `ReservationService` (`:165`) | `Departments`, `Semesters`, `Courses`, `Sections`, `Rooms`, `CourseOfferings`, `ClassSchedules` | `admin/{users,teachers,students,courses,rooms,schedules}.html` | `AcademicManagementTests` (`:38-488`), `AdminApiIntegrationTests`, `SchedulingAndReservationTests` (`:662`) | **PARTIAL** | Backend RBAC & offering ownership exist, but **frontend lacks Admin CRUD UIs** for Departments, Semesters, Sections/AssignCR, Offerings, Enrollments, and Course Edit; admin schedule modal only offers slots 1–6 (08:00–13:00) instead of 1–7 (09:00–15:40). |
| **BR-08** CR section-only notice scope | `NoticeController`, `CRController.SectionNotices`, `AdminController.ApiNotices` | `NoticeService` (`:164-264`), `CourseAccessService` | `Notices`, `Sections.ClassRepUserId` | `cr/notices.html`, `admin/notices.html`, `student/notices.html` | `AcademicManagementTests` (`:121`), `CourseWorkspaceTests` (`:270,293`), `StudentAndCrWorkflowIntegrationTests` (`:541-639`) | **PARTIAL** | CR restriction works, **but** `NoticeService.cs:238-264` fails to block non-admin **Teachers** from publishing campus-wide `"All"` and arbitrary `"Semester"` notices; `NoticeController.Create/Deactivate` lack `[ValidateAntiForgeryToken]`; CR removal never revokes `ClassRepresentative` role. |
| **BR-09** Student enrollment isolation | `CourseController`, `StudentController`, `ResourceController`, `AssignmentController`, `AssignmentSubmissionController`, `DiscussionController` | `CourseAccessService`, `CourseWorkspaceService`, `ResourceService`, `AssignmentService`, `AssignmentSubmissionService`, `DiscussionService` | `CourseEnrollments`, `UQ_CourseEnrollments_Student_Offering` | `student/{dashboard,timetable,courses,resources,assignments,notices}.html` | `CourseWorkspaceTests`, `CourseDiscussionTests`, `StudentAndCrWorkflowIntegrationTests`, `AcademicManagementTests` | **PARTIAL** | Server-side isolation is solid across controllers/services, **but** `student/courses.html:294` reads wrong DTO fields (`dueDate`/`totalMarks` -> `Invalid Date`); `student/dashboard.html` shows hardcoded `"Scheduled"` from `DashboardService.cs:284` (ignores cancellations/makeups). |
| **BR-10** Event-driven notifications | `NotificationController` | `NotificationService` + scheduling/workspace services | `Notifications` | `*/notifications.html`, `dashboard.js` popover | `SchedulingAndReservationTests` (`:455`), `CourseWorkspaceTests` (`:636`), `StudentAndCrWorkflowIntegrationTests` (`:693`), `TeacherWorkflowIntegrationTests` (`:354`) | **BROKEN** | **Student & CR `MarkAsRead` is 100% broken (`400 Bad Request`)**: `student-api.js:115` & `cr-api.js:76` send `?notificationId=`, while `NotificationController.cs:59` expects `[FromForm] notificationId` or `[FromQuery] qNotificationId`. Bell inline `onclick` breaks popover on 4 pages. `NotificationController.List` has unclamped `limit`. |
| **BR-11** Assignment deadlines & extensions | `AssignmentController`, `AssignmentSubmissionController` | `AssignmentService`, `AssignmentSubmissionService` | `Assignments`, `AssignmentExtensions`, `AssignmentSubmissions` | `teacher/assignments.html`, `student/assignments.html` | `CourseWorkspaceTests` (`:402-574,843-919`), `StudentAndCrWorkflowIntegrationTests` (`:411`), `BackendHardeningAndValidationTests` (`:437`) | **PARTIAL** | Server deadline + extension checks exist, **but**: `AssignmentController` & `AssignmentSubmissionController` lack `[ValidateAntiForgeryToken]`; **no grading endpoint exists** (despite `README.md:25`); **no file upload** for submissions (metadata/URL string only); resubmission leaves stale `MarksAwarded`/`Feedback`; `student/courses.html` `?assignmentId=` deep-link is ignored. |
| **BR-12** Resource upload/download & ownership | `ResourceController` | `ResourceService` | `CourseResources` + `App_Data/Resources/` | `teacher/resources.html`, `student/resources.html` | `CourseWorkspaceTests` (`:164,199,223,674-759`) | **BROKEN** | **CRITICAL arbitrary file read/delete vulnerability** in `ResourceService.cs:227-238, 351-360, 435, 510-528` (`Path.IsPathRooted` bypass + missing trailing separator); `Create`/`Update`/`Delete` lack `[ValidateAntiForgeryToken]`; `/Resource/Download/{id}` route param mismatch (`:99`). |
| **BR-13** Auth, RBAC, CSRF, & IDOR | `AccountController` + all role controllers | `IdentityDataSeeder`, `CurrentUserService`, `ApplicationUserClaimsPrincipalFactory` | `Users` + `AspNet*` tables | `login.html`, `auth.js`, `api-client.js` | `AuthenticationAndAuthorizationTests` (28 cases), `IdentitySeedingRegressionTests` (7), `BackendHardeningAndValidationTests` (18) | **BROKEN** | Fresh SQL DB has un-loginable `PrototypeHash*`; `Views/Account/Login.cshtml:59-78` exposes plaintext creds unconditionally; `auth.js:109-120` bypasses `requireRole()` via stale `sessionStorage` on 401; 14 mutating endpoints lack CSRF validation + `LogoutApi` allows `GET`; user deactivation doesn't rotate security stamp; API 401/403 returns 302 redirect. |
| **BR-14** Active semester operational boundary | `AdminController`, `ScheduleController`, `ReservationController` | `AcademicManagementService`, `ScheduleConfirmationService`, `ReservationService`, `AssignmentService` | `Semesters.IsActive`, `UX_Semesters_SingleActive` | `admin/dashboard.html`, `teacher/*.html`, `student/*.html` | `AcademicManagementTests` (`:60`), `SchedulingAndReservationTests` (`:512,529`) | **BROKEN** | Enforced only in `ConfirmClassAsync`, `CreateReservationAsync`, and `CreateAssignmentAsync`; **missing in 12+ read/write paths** including next-day schedule list, `DeclineClassAsync`, `ScheduleReleaseService`, `GetAvailableReleasedSlotsAsync`, `ConflictDetectionService`, `CRController.SectionSchedule`, `DashboardService`, `ReportingService`, `AdminController` schedules, offerings, enrollments, resources, and submissions. |
| **BR-15** Immutable audit trail & 365-day retention | `AdminController.AuditLogs`, `Admin/Api/AuditLogs` | `AuditService` (`:77-141`) | `AuditLogs` | `admin/audit-log.html` | `AcademicManagementTests` (`:488`), `SchedulingAndReservationTests` (`:473`), `BackendHardeningAndValidationTests` (`:230-266`) | **PARTIAL** | No update/delete endpoints and 365-day guard exists in C#, **but**: zero login/logout/failed-auth audits; conflict-blocked reservation audits roll back; `AdminController.cs:1809,1881` swaps `category`/`entityType`; `AuditService.cs:137-140` silently swallows DB failures; `PurgeAuditLogsOlderThanOneYearAsync` is unwired and loads all rows in memory. |
| **Course Workspace & Discussions** *(extended feature)* | `CourseController`, `DiscussionController` | `CourseWorkspaceService`, `DiscussionService` | `CourseDiscussions` (`12_course_discussions.sql`) | `teacher/courses.html`, `student/courses.html` | `CourseDiscussionTests` (6), `CourseWorkspaceTests` (31) | **PARTIAL** | Backend discussions & workspace work, **but**: `DiscussionController` POST actions lack `[ValidateAntiForgeryToken]`; `teacher/courses.html:219` reads `ws.recentNotices` (backend sends `notices` -> always empty); `student/courses.html:294` reads `a.dueDate`/`a.totalMarks` (backend sends `deadline`/`maxMarks`); replies allowed on hidden threads. |
| **Dashboards & Reporting** | `AdminController` reports/dashboard, `Teacher/Student/CR` `DashboardData` | `DashboardService`, `ReportingService` | Domain tables (`vw_AdminDashboardKPIs` unused) | `*/dashboard.html` | `AdminApiIntegrationTests`, `BackendHardeningAndValidationTests`, `StudentAndCrWorkflowIntegrationTests`, `TeacherWorkflowIntegrationTests` | **BROKEN** | `admin/dashboard.html:106` off-by-one weekday (`yesterday` shown as today); `DashboardService` hard-codes `"Confirmed"`/`"Scheduled"` for today's classes, reports `0` pending confirmations, counts all-time reservations; `ReportingService` hard-codes 25 slots/week instead of 35 (+40% inflation), mixes recurring schedules with cumulative reservations, defaults 0-row confirmation rate to 100%. |
| **User Profiles (Teacher/Student/CR)** | `TeacherController`, `StudentController`, `CRController` (`ProfileData`/`UpdateProfile`) | Direct `DbContext` + `AuditService` | `Users`, `Teachers`, `Students` | `teacher/profile.html`, `student/profile.html`, `cr/profile.html` | `TeacherWorkflowIntegrationTests` (`ProfileData`), `StudentAndCrWorkflowIntegrationTests` (`Test_10`) | **PARTIAL** | Backend endpoints work, **but** `teacher/profile.html` and `student/profile.html` have **zero navigation links** in `dashboard.js` or any sidebar (completely unreachable from UI). |

---

## 5. Confirmed (Verified) Defects

### Critical (P0 — Immediate Security / Data-Safety / Core-Access Blockers)
1. **Arbitrary File Read & Arbitrary File Delete via Path Traversal Bypass** — `backend/CampusSync.Web/Services/ResourceService.cs:201, 227-238, 351-360, 426-441, 510-528` & `Controllers/ResourceController.cs:75, 115-119`. `CreateResourceAsync` (when `File == null`) and `UpdateResourceAsync` accept arbitrary client-supplied `StoragePath`; `ResolvePhysicalPath` (`:522-525`) explicitly returns any rooted server path (`Path.IsPathRooted(storagePath)`), and `:201, :517` check `StartsWith(_storageRoot)` without a trailing path separator. Any authenticated teacher or admin can download or delete arbitrary server files.
2. **14 State-Changing Endpoints Missing `[ValidateAntiForgeryToken]` + GET-Allowed Logout CSRF** — `Program.cs:10` (no global antiforgery filter); `Controllers/AccountController.cs:82, 156-159` (`LoginApi`, `LogoutApi` accepts `GET`), `ResourceController.cs:59, 127, 148`, `AssignmentController.cs:59, 80`, `AssignmentSubmissionController.cs:20`, `NoticeController.cs:44, 65`, `DiscussionController.cs:42, 68, 98, 125`.
3. **Hardcoded Plaintext Credentials Rendered Unconditionally in Razor Login View & Scripts** — `Views/Account/Login.cshtml:59-78` embeds `CampusSync2026!#` without `IsDevelopment()` guard; `frontend/js/admin.js:267, 449, 658` pre-fills `value="CampusSync2026!#"` in Admin create modals; `start-campus-sync.bat:49-52` and `README.md:83-86` print plaintext passwords.
4. **Fresh Database Login Blocker + `IdentityDataSeeder` `CHECK` Constraint Crash** — `database/06_seed_data.sql:121-223` and `database/CREATE_TEST_DATABASE.sql:1527-1629` seed invalid non-Base64 `PrototypeHash*` strings; `Data/IdentityDataSeeder.cs:96-102, 279-283` refuses to replace them; and `IdentityDataSeeder.cs:21-27, 258` inserts `Role = "Administrator"` / `"ClassRepresentative"` on empty DBs, violating `CK_Users_Role CHECK (Role IN ('admin','teacher','student','cr'))` (`database/03_create_constraints.sql:89`).
5. **Client-Side Auth Guard Bypass on 401 / Network Error** — `frontend/js/auth.js:109-120`: `getCurrentUser()` catches `401 Unauthorized` and returns stale `sessionStorage.campusSyncUser` instead of `null`, letting expired sessions bypass `requireRole()`. Also `frontend/js/api-client.js:130, 132` dispatches `campusSyncUnauthorized` / `campusSyncForbidden` with zero listeners anywhere.

### High (P0/P1 — Functional Breakage, Authorization Overreach, Data Integrity)
6. **Student & CR Notification `MarkAsRead` Always Returns `400 Bad Request`** — `frontend/js/student-api.js:115` and `frontend/js/cr-api.js:76` call `POST /Notification/MarkAsRead?notificationId=<id>` with empty body, while `Controllers/NotificationController.cs:59-70` binds `[FromForm] long? notificationId, [FromQuery] long? qNotificationId` -> `targetId == 0` -> `400`.
7. **Broken Course Workspace DTO Bindings on Both Teacher & Student Pages** — `ViewModels/CourseWorkspaceViewModels.cs:28, 157-158` serializes `notices`, `deadline`, `maxMarks`; `frontend/teacher/courses.html:219` reads `ws.recentNotices` (always empty); `frontend/student/courses.html:294` reads `a.dueDate` and `a.totalMarks` (`Invalid Date` / `undefined`).
8. **Teacher Notice Scope Overreach (`"All"` and `"Semester"` Broadcast)** — `Services/NoticeService.cs:238-264` restricts non-admin teachers only for `"Section"` and `"Department"`, allowing any teacher to publish campus-wide `"All"` notices (notifying every user in the database) or arbitrary `"Semester"` notices.
9. **Widespread Active-Semester (BR-14) Leakage Across Scheduling, Conflicts, Dashboards & Admin** — `ScheduleConfirmationService.cs:53, 260-278`, `ScheduleReleaseService.cs:79-86`, `ReservationService.cs:67`, `ConflictDetectionService.cs:52, 139`, `CRController.cs:97`, `DashboardService.cs:57-61, 141, 168, 269, 297, 414, 442`, `AcademicManagementService.cs:1250, 1294, 1407`, `AdminController.cs:1758, 1821`, `ResourceService.cs:155`, `AssignmentService.cs:263, 322`, `AssignmentSubmissionService.cs:49`. Directly breaks seeded DB (4 inactive semesters with active offerings and verified schedules).
10. **Missing Section / Student Double-Booking Check** — `ConflictDetectionService.cs:23-220`, `ReservationService.cs:232-283`, and `AdminController.cs:1774-1786, 1852-1864` never check whether the target section already has a class or reservation at `(Date/Day, TimeSlot)`.
11. **`ConfirmClassAsync` Missing `SaveChangesAsync()`** — `Services/ScheduleConfirmationService.cs:173-198` never calls `_dbContext.SaveChangesAsync()`, relying accidentally on `NotificationService.CreateNotificationAsync:67` sharing the same `DbContext`.
12. **Conflict-Blocked Reservation Audit Logs Silently Rolled Back & Lost** — `Services/ReservationService.cs:244-256, 270-282` logs to `AuditLogs` inside an uncommitted transaction before returning `(false, ...)`; transaction disposal rolls back the audit record.
13. **SQL Execution-Order Trap & Corrupted Role Mapping** — `database/06_seed_data.sql:120-223` requires `UserName`/`NormalizedUserName`/`NormalizedEmail` added by `database/10_identity_tables.sql`, so running `01..06` in order fails. Running `10_identity_tables.sql` *after* `06_seed_data.sql` executes stale `UserId 2..9` mappings (`10_identity_tables.sql:195-213`), misassigning 3 CSE teachers to `Student` and 1 professor to `ClassRepresentative`. Both `RESET_DATABASE.sql:35-44` and `database/README.md:222` omit `10_identity_tables.sql`.
14. **Broken Dashboard & Reporting Metrics** — `frontend/admin/dashboard.html:106` shifts weekday `(getDay() + 6) % 7` (displays yesterday's schedule as today); `Services/DashboardService.cs:63-73, 155-156, 283-284, 428-429, 479-482` hard-codes `"Confirmed"`/`"Scheduled"` for today's classes, reports `0` pending confirmations, counts all-time reservations, and returns fake CR fallbacks; `Services/ReportingService.cs:26-31, 66-74, 112, 129-138` hard-codes 25 slots/week instead of 35 (+40% inflation), mixes recurring schedules with cumulative reservations, and defaults 0-row confirmation rate to `100.0%`.
15. **Root URL `/` Serves Dev Scaffold + Unauthenticated Public Diagnostics & Exception Leakage** — `Program.cs:154-174`, `Controllers/HomeController.cs:21-89`, `Views/Home/Index.cshtml:1-56`, `Views/Home/Status.cshtml:1-119`: `/` serves "Phase 3A" scaffold instead of `frontend/index.html`; `/Home/Status` and `/health` have no `[Authorize]`, leak live DB counts and raw `ex.Message` (`:58, :87`). Raw `ex.Message` also returned in `ReservationService.cs:371` and `AcademicManagementService.cs:772`.
16. **Missing Assignment Grading & File Submission Capabilities** — `Controllers/AssignmentSubmissionController.cs` and `Services/IAssignmentSubmissionService.cs` have no grading/return action (contradicting `README.md:25`) and no file upload support (contradicting `docs/FINAL_PROJECT_STATUS.md:52`). Resubmitting a graded assignment (`AssignmentSubmissionService.cs:93-101`) resets status to `"Submitted"` without clearing `MarksAwarded`/`Feedback`.
17. **XSS via Unescaped `innerHTML`** — Unescaped server fields interpolated directly into `innerHTML` in `frontend/js/admin.js` (all views except notices), `frontend/admin/dashboard.html:114-150`, `frontend/teacher/courses.html:204-251`, `frontend/js/teacher-workflow.js:181-188, 752-755, 832-838, 881-883`, `frontend/student/dashboard.html:253-276`.

### Medium (P1/P2 — Security Hardening, UX/Navigation Gaps, Schema Parity, Concurrency)
18. **Cross-Teacher Schedule Reconnaissance (IDOR) in `CheckConflicts`** — `Controllers/ReservationController.cs:41-59` trusts caller-supplied `request.ReservingTeacherId` for non-Admin `Teacher` callers.
19. **Auth Cookie, API 302 Redirect, & Unconditional Dev CORS Misconfigurations** — `Program.cs:53-63, 100-103, 106-121, 167`: missing `Cookie.SecurePolicy = Always` (for HTTPS/prod); no `OnRedirectToLogin`/`OnRedirectToAccessDenied` returning 401/403 JSON on API endpoints; `FrontendDevCors` (`AllowCredentials`) enabled in all environments, not just Development.
20. **Stale Sessions After Deactivation & Persistent CR Role After Removal** — `AdminController.cs:1230` toggles `IsActive` without calling `UpdateSecurityStampAsync`; `AcademicManagementService.cs:557-564, 583-601` never removes the `ClassRepresentative` role when replacing/removing a section CR.
21. **Audit Trail Gaps, Swapped Categories, & Exception Swallowing** — `AccountController.cs` has zero login/logout/failure audit logging; `AdminController.cs:1809-1810, 1881-1882` swaps `category`/`entityType`; `AcademicManagementService.cs` passes non-canonical categories silently coerced to `"User/Admin"` (`AuditService.cs:114-118`); `AuditService.cs:137-140` swallows all exceptions; `ScheduleReleaseService.cs:183-193` omits admin actor on forced release.
22. **EF Core vs SQL Schema Drift** — `Data/Configurations/EntityConfigurations.cs:372-413` omits all 3 SQL filtered unique indexes on `SlotReservations` (`04_create_indexes.sql:55-71`); `FK_CourseDiscussions_HiddenByUser` delete behavior differs (`SetNull` at `:611` vs `NO ACTION` in `12_course_discussions.sql:61-63`); `IX_ClassSchedules_Day_Slot_Teacher` column order differs from `04_create_indexes.sql:20-21`; `Models/Enums.cs:14,30,80` diverges from SQL `CHECK` literals.
23. **Lifecycle Guard & Concurrency Gaps** — `ScheduleConfirmationService.cs:151, 273, 290-297` (missing weekday validation, `Decline` overwrites `AutoReleased`); `ReservationService.cs:122, 398-404` (already-reserved returned in inventory, past reservation cancellable); `ScheduleReleaseService.cs:75-215` (no concurrency catch, 1-min N+1 DB polling churn); `CRController.cs:103-117` (pulls latest confirmation across all historical dates and all historical reservations).
24. **Missing Admin CRUD UIs & Broken Frontend Flows** — `admin-api.js` exposes unused CRUD for Departments, Semesters, Sections/AssignCR, Offerings, Enrollments, and `updateCourse` (zero UI); `admin/courses.html:1` headers mismatch `admin.js:718-731` cells; `admin/users.html:1` role filter omits `Administrator`/`ClassRepresentative`; `admin.js:669` hardcodes `enrollmentSession: "2021-22"`; `admin.js:1059-1066, 1160-1168` limits schedule slots to 1–6 (08:00–13:00) instead of 1–7 (09:00–15:40); Admin search input missing on 7 of 9 pages.
25. **Broken Navigation, Unreachable Pages, & Popover Conflict** — `teacher/profile.html` and `student/profile.html` have zero nav links; CR/Student cross-workspace links live only in `.sidebar` (`display:none` on desktop `layout.css:22`); inline `onclick="window.location.href='notifications.html'"` breaks `#campus-notifications-popover` on `student/notices.html:21`, `student/notifications.html:18`, `cr/dashboard.html:22`, `cr/notices.html:18`.
26. **Hard-Coded Persona Strings, Inert Controls, Listener Leaks, & Contrast/CSS Bugs** — Un-updated static strings (`admin/dashboard.html:4`, `admin/users.html:1`, `admin/reservations.html:1`, `teacher/schedule.html:54`, `teacher/courses.html:29`, `student/dashboard.html:93`, `student/courses.html:27`); inert `#forgot` (`login.html:10`), inert topbar search boxes (`admin/student/cr` dashboards), leftover `Simulate 9:00 PM cutoff` button (`teacher/confirmations.html:58`), ignored `?assignmentId=` (`student/courses.html:296`); dark `#0f172a` text/icons on `#17263b`/`#111` (`global.css:27,38,85`, `layout.css:11-13`); undefined `--color-bg-secondary`, `.status-badge.primary`, `.spinner`, `.form-message-info`/`success`; duplicate listeners in `teacher-workflow.js:548-560,675-680` and double notification init across `dashboard.js:40` + `admin.js:10`.
27. **Severe Documentation & Test-Count Drift** — `README.md:94`, `docs/FINAL_PROJECT_STATUS.md:62`, `docs/TEST_DATABASE_SETUP.md:71`, `docs/PHASE_4F_TEST_REPORT.md:35` claim **140 tests**, while actual code has **166 test methods / 183 executable cases**; `docs/BUSINESS_RULE_TRACEABILITY.md`, `docs/PHASE_4F_BUSINESS_RULE_FINAL_AUDIT.md`, `docs/PHASE_4F_DATABASE_AUDIT.md`, and `docs/DATABASE.md` cite non-existent test names, non-existent tables (`AspNetUsers`, `Enrollments`, `ScheduleConfirmations`, `ReleasedSlotInventory`, `TeacherCourseAssignments`), and omit `CourseDiscussions`; `docs/TEST_DATABASE_SETUP.md:110-115` falsely claims `06_seed_data.sql` is idempotent.

### Low (P2 — Cleanup & Minor Defects)
28. **Minor Controller / Query Bugs** — `Controllers/NotificationController.cs:23` -> `NotificationService.cs:105-113` unclamped `limit`; `Controllers/ResourceController.cs:99, 104` `[FromRoute] int? routeId` breaks `/Resource/Download/5`; `frontend/js/teacher-workflow.js:705-706` slices greeting name to `"Md."`; `frontend/js/{mock-data.js, navigation.js, schedule.js}` are dead unreferenced files; `database/05_create_views.sql:67-112` (`vw_TeacherTomorrowSchedule`) uses UTC and ignores weekends (currently unused); `database/07_test_queries.sql` and `08_business_rule_tests.sql` reference deleted prototype personas/constraints (and `08` mutates `SlotReservations` on BR-04); duplicate `10_` SQL prefix (`10_identity_tables.sql` & `10_pstu_cse_validation.sql`).

---

## 6. Probable Defects (Separated From Verified Defects)

These require runtime reproduction or specific conditions to trigger (not yet triggered in this read-only audit):
1. **Unvalidated `AttachmentPath` Stored XSS / Future File Risk** — `Services/AssignmentSubmissionService.cs:97, 110` persists raw client `AttachmentPath` without URI scheme validation (`javascript:` risk if rendered as `<a href>`).
2. **Test DB Isolation Blacklist Bypass** — `backend/CampusSync.Tests/TestConfiguration.cs:36-37` checks literal substrings `"Database=CampusSyncDB;"` / `"Initial Catalog=CampusSyncDB;"` (requiring trailing `;` and no spaces) instead of parsing via `SqlConnectionStringBuilder` and allowlisting `CampusSyncTestDB`. Also `CampusSyncTestWebApplicationFactory.cs` does not disable `ScheduleCutoffBackgroundService`, which may race with scheduling tests around 9:00 PM Dhaka time.
3. **CR Dual-Role Gap via Admin User Creation API** — `Controllers/AdminController.cs:1174-1200` assigns only `ClassRepresentative` (without secondary `Student` role, unlike `IdentityDataSeeder.cs:181`), likely blocking newly created CRs from `StudentController` (`[Authorize(Roles="Student")]`).
4. **CSRF Cache Staleness & Missing 400 Retry** — `frontend/js/api-client.js:8, 40-60` never clears `cachedCsrfToken` on login/logout and never retries on HTTP 400 after token rotation.
5. **Sub-Path Deployment Breakage & Lowercase Role Redirect** — `frontend/js/auth.js:68, 161, 171` assumes hosting at root `/`; `frontend/js/app.js:13-16` lacks lowercase key normalization for `"administrator"`.
6. **Bootstrap 5 Late Stylesheet Override & FOUC** — `frontend/js/dashboard.js:83-90, 131-146` appends Bootstrap 5.3.3 CDN *after* local CSS and rewrites local `<link>` hrefs on `DOMContentLoaded`.
7. **Orphaned Resource Files on Metadata Update & Missing `[RequestSizeLimit]`** — `Services/ResourceService.cs:360` doesn't delete prior physical file; `Controllers/ResourceController.cs:59` lacks `[RequestSizeLimit]`.
8. **Fragile EF Fixup Null-Reference in `CancelReservationAsync`** — `Services/ReservationService.cs:381, 441` dereferences `teacher.User.FullName` without `.Include(t => t.User)`.
9. **Enrollment Status Literal Drift (`"Active"` vs `"Enrolled"`)** — Scheduling notifications accept `"Enrolled" || "Active"` (`ScheduleConfirmationService.cs:212`) while workspace/access checks require strictly `"Enrolled"` (`CourseAccessService.cs:45`).
10. **Concurrent Double-Click Confirm/Decline Race** — `ScheduleConfirmationService.cs:157-192, 279-316` lacks `DbUpdateException` handling for `UQ_ClassConfirmations_Schedule_ClassDate`.
11. **In-Memory OOM Risk on Audit Purge** — `Services/AuditService.cs:89-96` loads all rows >365 days into memory via `ToListAsync()` instead of `ExecuteDeleteAsync()`.
12. **Replying to Hidden Discussion Threads & Missing Teacher Row on Notice** — `DiscussionService.cs:139-155` allows replies to `IsHidden == true` threads; `NoticeService.cs:259-262` silently nulls `DepartmentId` if a `Teacher`-role user lacks a `Teachers` row.

---

## 7. Build/Test Blockers, SQL Setup Conflicts, & Environment Prerequisites

### 7.1 SQL Script Conflicts & Single Safe Setup Path
- **Conflict:** `database/schema.sql`, `database/seed.sql`, and `database/queries.sql` are **obsolete ANSI/SQLite 5-table prototype scripts** (`users`, `courses`, `rooms`, `schedules`, `enrollments`, snake_case, no passwords, no Identity, no reservations/confirmations/audit). They are **100% incompatible** with the active 28-table SQL Server schema (`01..12`) and must never be run against `CampusSyncDB`.
- **Single Safe Setup Path for Clean `CampusSyncDB` (DO NOT run `RESET_DATABASE.sql` on a DB with preserved data):**
  1. `database/01_create_database.sql`
  2. `database/02_create_tables.sql` *(already includes `CourseDiscussions`)*
  3. **`database/10_identity_tables.sql` *(MUST execute BEFORE `06_seed_data.sql` while `Users` is empty to avoid corrupting UserIds 2–9!)***
  4. `database/03_create_constraints.sql`
  5. `database/04_create_indexes.sql`
  6. `database/05_create_views.sql`
  7. `database/06_seed_data.sql` *(non-destructive; aborts if tables non-empty)*
  8. Optional read-only checks: `09_integrity_checks.sql`, `10_pstu_cse_validation.sql`, `11_occupancy_and_conflict_audit.sql` *(do NOT run `08_business_rule_tests.sql` — stale and mutates `SlotReservations`)*.
  9. **Prerequisite gap:** Out-of-band PBKDF2 password provisioning is currently required after step 7 because `06_seed_data.sql` seeds `PrototypeHash*`.
- **Single Safe Setup Path for `CampusSyncTestDB`:** Run `database/CREATE_TEST_DATABASE.sql` (drops/recreates `CampusSyncTestDB` only, in the correct order `02 -> 10 -> 03 -> 04 -> 05 -> 06`), plus PBKDF2 password provisioning for the test accounts until the `PrototypeHash*` defect is fixed. *(Note: `CREATE_TEST_DATABASE.sql`'s embedded `06_seed_data` block uses older `DELETE`+`CHECKIDENT` logic rather than the newer transactional standalone `06_seed_data.sql`.)*

### 7.2 Environment Prerequisites & Blockers
1. **`.NET 8` Test Host Blocker:** Running `dotnet test` without `-f net10.0` fails on `net8.0` due to missing `Microsoft.AspNetCore.App 8.0.0`.
2. **Launcher vs Connection String Mismatch:** `start-campus-sync.bat:23-27` attempts `sqllocaldb start MSSQLLocalDB` (`sqllocaldb` is not installed on this machine), while `appsettings.json:11` connects to full SQL Server `Server=localhost;Database=CampusSyncDB` (which *is* running via `MSSQLSERVER`).
3. **Fresh DB Auth Blocker:** 4 tests in `AuthenticationAndAuthorizationTests.cs:117-154, 438, 469, 495` will fail on any newly rebuilt `CampusSyncTestDB` until `PrototypeHash*` provisioning is resolved cleanly.

---

## 8. Prioritized Repair Plan

### P0 — Critical Security, Data Safety, & Build/Auth Foundation
- **P0.0 Recoverable Working-Tree Snapshot:** Archive/snapshot the entire uncommitted working tree (all 36 modified files + all untracked backend/database/frontend/docs files) before editing a single file.
- **P0.1 Coherent `.NET 10 LTS` Target & Package Alignment:** Move `CampusSync.Web.csproj` and `CampusSync.Tests.csproj` to single `<TargetFramework>net10.0</TargetFramework>` and upgrade EF Core / Identity / `Mvc.Testing` packages from `8.0.11` to `10.0.x`. Harden `TestConfiguration.cs` with `SqlConnectionStringBuilder` allowlisting `CampusSyncTestDB`.
- **P0.2 Critical Security Remediation:**
  - Lock down `ResourceService.ResolvePhysicalPath`, `CreateResourceAsync`, `UpdateResourceAsync`, and `DeleteResourceAsync` to strictly confine paths under `_storageRoot + Path.DirectorySeparatorChar`, reject client-supplied absolute/traversal `StoragePath`, and enforce file upload/download validation + fix `/Resource/Download/{id}` route binding.
  - Add `[ValidateAntiForgeryToken]` (or global `AutoValidateAntiforgeryTokenAttribute` with explicit policy) to all 14 unprotected mutating endpoints; restrict `/Account/LogoutApi` to `[HttpPost]` only; clear/refresh CSRF token in `api-client.js` on auth transitions and retry once on 400.
  - Remove unconditional hardcoded passwords from `Views/Account/Login.cshtml`, `frontend/js/admin.js`, and `start-campus-sync.bat`; gate any dev-only helpers strictly behind `IsDevelopment()`.
  - Fix `frontend/js/auth.js:109-120` so `401`/error never falls back to stale `sessionStorage`, and handle `campusSyncUnauthorized`/`campusSyncForbidden` events.
  - Gate `/Home/Status` and `/health` (remove DB counts and raw `ex.Message` from anonymous responses); restrict `FrontendDevCors` to `IsDevelopment()`; configure cookie `SecurePolicy` and API 401/403 responses (instead of 302 redirects); call `UpdateSecurityStampAsync` on user deactivation; restrict `NoticeService` teacher scopes (block `"All"` / unauthorized `"Semester"`); fix `ReservationController.CheckConflicts` teacher IDOR.
- **P0.3 Clean Demo Auth & SQL Setup Stabilization:** Fix `IdentityDataSeeder.cs:258` `CK_Users_Role` mapping (`admin`/`teacher`/`student`/`cr`); establish a safe, documented, non-production dev password initialization command/path without overwriting existing valid hashes or committing secrets; fix `database/10_identity_tables.sql` ordering/stale UserId 2–9 block, archive/mark legacy `schema.sql`/`seed.sql`/`queries.sql` as obsolete, and align `CREATE_TEST_DATABASE.sql` and `database/README.md`.

### P1 — Core Academic Workflow & Business Rule Integrity
- **P1.1 Active Semester (BR-14) & Schedule Lifecycle Integrity:** Add `Semester.IsActive` / `CourseOffering.IsActive` filters across `ScheduleConfirmationService`, `ScheduleReleaseService`, `ReservationService`, `ConflictDetectionService`, `CRController`, `DashboardService`, `ReportingService`, and admin mutations; add explicit `SaveChangesAsync()` to `ConfirmClassAsync`; fix conflict-blocked audit log rollback in `ReservationService`; add section/student double-booking checks in `ConflictDetectionService` and `AdminController`; validate `classDate` weekday vs `schedule.DayOfWeek`; guard `DeclineClassAsync` against `AutoReleased` and `CancelReservationAsync` against past slots; add `SlotReservations` filtered unique indexes to EF `EntityConfigurations.cs`; fix `ScheduleReleaseService` concurrency and 1-min N+1 polling.
- **P1.2 Broken Frontend-to-Backend Functional Contracts:**
  - Fix `NotificationController.MarkAsRead` / `student-api.js` / `cr-api.js` parameter binding (`400` bug) and remove conflicting inline `onclick` on notification bells.
  - Fix `/Course/Workspace` DTO mismatches in `teacher/courses.html` (`notices`) and `student/courses.html` (`deadline`, `maxMarks`).
  - Fix `admin/dashboard.html:106` day-of-week off-by-one bug, `DashboardService` today-class confirmation status / pending count / active reservation date scoping, and `ReportingService` 35-slot weekly capacity & utilization formulas.
  - Route `/` to `frontend/index.html` (via `UseDefaultFiles` or explicit root redirect) and load auth scripts on `frontend/index.html`; clarify GitHub Pages workflow is static preview only (or disable/document clearly).
- **P1.3 Navigation, Missing Admin CRUD, & Assignment Workflow Completeness:**
  - Wire navigation links to `teacher/profile.html`, `student/profile.html`, and desktop CR <-> Student workspace switchers.
  - Fix `admin/courses.html` columns, `admin/users.html` role filter, `admin.js` 7-slot schedule modal (`09:00–15:40`), and expose Admin UI for Departments, Semesters, Sections/AssignCR, Offerings, Enrollments, and Course Edit (matching existing `admin-api.js` endpoints).
  - Add server-side assignment grading endpoint + clear stale grades on resubmission + support assignment file submission (if required by proposal) + escape all `innerHTML` templates to eliminate XSS.

### P2 — Polish, Audit Completeness, & Documentation Truthfulness
- **P2.1 Audit & Role Polish:** Add login/logout/failed-login audits in `AccountController`; fix swapped `category`/`entityType` in `AdminController.cs:1809,1881` and canonicalize categories in `AcademicManagementService`; log admin actor on forced auto-release; revoke `ClassRepresentative` role when CR is removed; assign secondary `Student` role when Admin creates CR via API; clamp `NotificationController.List` `limit`.
- **P2.2 Frontend CSS & Cleanup:** Fix dark-on-dark contrast on `login.html` and active top-nav icons; define missing CSS tokens/classes (`.spinner`, `.status-badge.primary`, `--color-bg-secondary`, `.form-message-*`); remove dead `mock-data.js`/`navigation.js`/`schedule.js` and stale hardcoded persona/KPI strings; remove duplicate event listeners and Bootstrap late-injection FOUC; remove inert `#forgot` / cutoff button / inert search inputs.
- **P2.3 Documentation & Test Hygiene:** Reconcile `BR-07`/`BR-12`/`BR-13` definitions, update actual test counts (183 cases, not 140), remove fabricated test/table names in `docs/`, fix `vw_TeacherTomorrowSchedule`, and run full verified regression suite against `CampusSyncTestDB`.

---

## 9. Existing Working Assets That Must NOT Be Rewritten

Preserve and build incrementally upon these substantial, already-engineered modules:
1. **Relational SQL Server Schema (`database/01..05, 10_identity_tables, 12_course_discussions`) & Authentic PSTU CSE Dataset (`06_seed_data.sql`):** 22 domain tables + 6 Identity tables, 3NF normalization, 94 real PSTU CSE users/teachers/students, 5 semesters, 47 courses, 13 rooms, 7 time slots, and 127 verified schedules.
2. **EF Core `CampusSyncDbContext` & Entity Models (`backend/CampusSync.Web/Data/`, `Models/Entities/`):** Cleanly maps all 22 domain tables and Identity on `dbo.Users` (only surgical parity fixes needed).
3. **Core Backend Domain Architecture (`Services/` & `Controllers/`):**
   - `CampusCalendarService` (Dhaka timezone, Sun–Thu teaching calendar, 9 PM cutoff math).
   - `CourseAccessService` (clean centralized enrollment & CR ownership verification).
   - `ScheduleConfirmationService`, `ScheduleReleaseService`, `ScheduleCutoffBackgroundService`, `ReservationService`, `ConflictDetectionService` (sound architecture needing targeted bug/BR-14/transaction fixes, not a rewrite).
   - `AcademicManagementService`, `CourseWorkspaceService`, `DiscussionService`, `AssignmentService`, `AssignmentSubmissionService`, `NoticeService`, `NotificationService`, `AuditService`.
   - Complete Admin JSON API surface in `AdminController` (`Admin/Api/*`) and `frontend/js/admin-api.js`.
4. **Vanilla HTML5 / CSS3 / ES2022 Frontend Architecture (`frontend/`):** Zero-framework modular API client layer (`config.js`, `api-client.js`, `auth.js`, `admin-api.js`, `teacher-api.js`, `student-api.js`, `cr-api.js`), 32 role portal pages, and CSS token design system (`variables.css`, `layout.css`, `components.css`, `global.css`).
5. **Isolated Integration Test Suite (`backend/CampusSync.Tests/`):** 11 test classes / 183 executable cases with `CampusSyncTestWebApplicationFactory` targeting `CampusSyncTestDB` (harden isolation and add regression tests for audited bugs; do not discard).

---

## 10. Recommended Exact Next Task

**Next Task: `P0.0 + P0.1 — Working-Tree Recoverable Snapshot & Coherent .NET 10 LTS Build/Test Baseline`**
1. Create a full recoverable backup/snapshot of the entire current working tree (including all 36 modified tracked files and all untracked backend/database/frontend/docs files) outside the git history before making any edits.
2. Consolidate `CampusSync.Web.csproj` and `CampusSync.Tests.csproj` to single `<TargetFramework>net10.0</TargetFramework>` with coherent `10.0.x` EF Core / Identity / `Mvc.Testing` packages, harden `TestConfiguration.cs` allowlist validation for `CampusSyncTestDB`, and run the first verified `dotnet build` + `dotnet test` baseline against `CampusSyncTestDB` (recording exact pass/fail results before starting `P0.2` security fixes).
