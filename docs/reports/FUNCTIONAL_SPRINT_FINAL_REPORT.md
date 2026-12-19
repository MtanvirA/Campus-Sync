# Campus Sync — Functional Sprint Final Report & Release Candidate Gate

**Project:** Campus Sync (PSTU CSE Academic Scheduling & Coordination Platform — CIT-222)  
**Target Stack:** ASP.NET Core 10 LTS · EF Core 10 · Microsoft SQL Server · Vanilla HTML/CSS/JavaScript  
**Date:** 2026-12-15  
**Final Verdict:** **DEMONSTRATION-READY WITH LIMITATIONS** *(Verified local full-stack release candidate; not yet deployed to a provisioned production host)*

---

## 1. Executive Summary & Release Verdict

Campus Sync has completed all seven verification, hardening, UI/UX, browser acceptance, and release-gate prompts against an isolated SQL Server test database (`CampusSyncTestDB`) and a clean `.NET 10 LTS` build.

- **Why `DEMONSTRATION-READY WITH LIMITATIONS`:**
  - Every core academic workflow — next-day class confirmation before 9:00 PM `Asia/Dhaka`, idempotent background cutoff release, atomic SQL Server FCFS room reservation, teacher/room conflict detection, four-role server-side authorization (Admin, Teacher, Student, CR), secure multipart assignment submission attachments, in-app notification polling, and audit logging — is implemented, persisted in SQL Server, and passes **233/233** automated integration tests plus **35/35** automated Playwright Chromium (`145.0.7632.6`) viewport checks.
  - It is **not** marked production-deployed because: (1) no cloud/departmental production host or managed SQL Server instance has been selected or provisioned, (2) notifications are in-app polling only (30s visibility-aware, no email/SMS/push), (3) uploaded files have no malware/AV scanner, and (4) human manual visual inspection on physical mobile/desktop devices has not yet been performed.

---

## 2. Summary of All Seven Prompts & Checkpoint Reports

| Prompt | Scope | Key Outcome | Checkpoint Report |
|---|---|---|---|
| **Prompt 1** | Post-Phase-5 Independent Verification Audit | Confirmed `.NET 10` build (`0` warnings/errors), `223/223` baseline tests on `CampusSyncTestDB`; identified multipart upload gap & browser check gap. | Consolidated into this report |
| **Prompt 2** | Secure Assignment Submission File Handling | Added `multipart/form-data` `IFormFile` upload & authorized `Download` endpoint, 15 MB limit, magic-byte/OpenXML validation, storage outside `wwwroot` (`App_Data/Submissions`), orphan/resubmission cleanup; `54/54` targeted tests PASS. | Consolidated into this report |
| **Prompt 3** | In-App Notification Center & Reliability | Added `Asia/Dhaka` timestamps, safe role-scoped `TargetUrl` deep-links, 30s visibility-aware polling with backoff (`30s->60s->120s`), `aria-live="polite"`, honest retry/empty states; `41/41` targeted tests PASS. | Consolidated into this report |
| **Prompt 4** | Academic Operations & Timetable Completion | Enforced active-course & cross-semester section integrity on `CourseOfferings`, soft-drop `Enrollment` (`Status = "Dropped"`), schedule overlap & `DayOfWeek` (`1..7`) / `TimeSlot` validation, and schedule-change notifications; `61/61` targeted tests PASS. | Consolidated into this report |
| **Prompt 5** | Purposeful UI/UX Design System & Role UX | Documented design tokens (`docs/development/UI_DESIGN_SYSTEM.md`), fixed `390px` mobile `.deadline-banner` overflow, tightened `.top-nav`, added `:focus-visible`, `tabular-nums`, `100dvh` dialog clamping, Bootstrap icon bell; `16/16` Playwright captures PASS. | Consolidated into this report |
| **Prompt 6** | Browser E2E & Accessibility Verification | Added stable `data-testid` locators; ran Playwright Chromium `145.0.7632.6` across 5 viewports (`35/35` checks, `0` overflows/errors), 6 role & IDOR journeys, contrast (`16.93:1` body, `17.85:1` button), and `prefers-reduced-motion`. | Consolidated into this report |
| **Prompt 7** | Final Security, Operations & Release Gate | NuGet advisory scan (`0` vulnerable packages), full Release/Debug builds, **233/233** tests PASS, all 14 JS files syntax-checked, live HTTP smoke checks for all 4 roles, docs & final report updated. | `docs/reports/FUNCTIONAL_SPRINT_FINAL_REPORT.md` (this file) |

---

## 3. Final Verification Evidence

### 3.1 Build, Dependency & Static Checks
- **Test DB Isolation Verified:** `backend/CampusSync.Tests/appsettings.Test.json` targets `Server=localhost;Database=CampusSyncTestDB;...` exclusively (`TestConfiguration.cs` enforces `InitialCatalog == "CampusSyncTestDB"`).
- **`dotnet restore CampusSync.slnx`** — **PASS**
- **`dotnet build CampusSync.slnx -c Release --no-restore`** — **PASS** (`0 Warning(s), 0 Error(s)`, `10.73 s`)
- **`dotnet build CampusSync.slnx -c Debug --no-restore`** — **PASS** (`0 Warning(s), 0 Error(s)`, `1.89 s`)
- **`dotnet list CampusSync.slnx package --vulnerable --include-transitive`** (against `https://api.nuget.org/v3/index.json`) — **PASS** (`CampusSync.Web` and `CampusSync.Tests`: `0` vulnerable packages reported).
- **Frontend JS Syntax (`node --check` on all 14 files in `frontend/js/`):** — **PASS** (`admin-api.js`, `admin.js`, `api-client.js`, `app.js`, `auth.js`, `config.js`, `cr-api.js`, `dashboard.js`, `mock-data.js`, `navigation.js`, `schedule.js`, `student-api.js`, `teacher-api.js`, `teacher-workflow.js`).
- **Git Hygiene (`git diff --check`):** Reported pre-existing/minor trailing whitespace and LF/CRLF line-ending notices in frontend files; **0 secrets, 0 connection string credentials, and 0 screenshot artifacts** present in the repository.

### 3.2 Full Automated Test Suite (`CampusSyncTestDB`)
- **Command:** `dotnet test CampusSync.slnx -c Release --no-build`
- **Result:** **PASS** — **Failed: `0`, Passed: `233`, Skipped: `0`, Total: `233`, Duration: `28 s`**

### 3.3 Live HTTP Smoke Checks (`http://localhost:5200`, `CampusSyncTestDB`)
- `GET /health` -> `200` (`{"status":"Healthy","database":"Connected",...}`)
- `GET /` -> `302` (`Location: /index.html`), `GET /index.html` -> `200`, `GET /login.html` -> `200`
- `GET /Home/Status` (anonymous) -> `302` (`Location: http://localhost:5200/Account/Login?ReturnUrl=%2FHome%2FStatus`)
- Authenticated Login -> Role Dashboard API -> Logout (`POST /Account/LogoutApi` with `X-CSRF-TOKEN`):
  - **Admin** (`tanvir@admin.pstu.ac.bd`, `/Admin/Api/Dashboard`): `200 / 200 / 200`
  - **Teacher** (`muradul.bashir@pstu.ac.bd`, `/Teacher/DashboardData`): `200 / 200 / 200`
  - **Student** (`2302002@student.pstu.ac.bd`, `/Student/DashboardData`): `200 / 200 / 200`
  - **CR** (`2302014@student.pstu.ac.bd`, `/CR/DashboardData`): `200 / 200 / 200`

### 3.4 Automated Browser & Accessibility Verification (Prompt 6)
- **Playwright `1.58.0` / Chromium `145.0.7632.6`:**
  - **35/35** viewport checks (`1440x900`, `1280x800`, `768x1024`, `390x844`, `360x800` across 7 routes): `0` horizontal overflows, `0` console errors, `0` JS `pageerror`s.
  - **6/6** role & negative/IDOR journeys passed; `prefers-reduced-motion: reduce` verified; contrast `16.93:1` (body) and `17.85:1` (primary button).
  - **Distinction:** Automated headless browser checks passed; **manual human visual inspection** on physical devices has **NOT RUN**.

---

## 4. Proposal & Business Rule Compliance Matrix (`BR-01`–`BR-15`)

| Rule / Feature | Status | Verification Evidence |
|---|---|---|
| **BR-01** Next-day class confirmation before 9:00 PM BST | **IMPLEMENTED** | `ScheduleConfirmationService` + `TimeProvider` + `Asia/Dhaka` (UTC+6); `SchedulingAndReservationTests` + Teacher UI. |
| **BR-02** Automatic release at 9:00 PM cutoff & catch-up | **IMPLEMENTED** | `ScheduleCutoffBackgroundService` + `ScheduleReleaseService` (idempotent across restarts). |
| **BR-03** Released-slot inventory from declined/auto-released slots | **IMPLEMENTED** | `ReservationService.GetAvailableSlotsAsync` excludes confirmed/already reserved/inactive slots. |
| **BR-04** Atomic FCFS room reservation | **IMPLEMENTED** | SQL Server transaction + filtered unique index / conflict handling; concurrency tests PASS. |
| **BR-05** Teacher schedule/reservation overlap prevention | **IMPLEMENTED** | `ConflictDetectionService` blocks overlapping classes/reservations, allows back-to-back. |
| **BR-06** Room/lab overlap & availability checks | **IMPLEMENTED** | `ConflictDetectionService` + `AdminController` schedule overlap checks. |
| **BR-07** Administrator-only master data management | **IMPLEMENTED** | `[Authorize(Policy = "RequireAdministrator")]` + service guards; `AdminApiIntegrationTests` PASS. |
| **BR-08** CR section-scoped notice publication | **IMPLEMENTED** | Server-derived `SectionId` from DB profile; `#cr-notice-form` has no section selector; IDOR tests PASS. |
| **BR-09** Student enrollment isolation | **IMPLEMENTED** | `ICourseAccessService` filters schedules, courses, notices, resources, assignments, discussions, submissions. |
| **BR-10** Event-driven notifications to affected users | **IMPLEMENTED** | User-scoped `Notifications` persisted in SQL Server with 30s polling (`NotificationExperienceTests` PASS). |
| **BR-11** Assignment deadline & authorized extension enforcement | **IMPLEMENTED** | `AssignmentSubmissionService` rejects late submissions unless valid teacher/admin extension exists. |
| **BR-12** Resource & submission ownership enforcement | **IMPLEMENTED** | Only uploader/Admin may delete/replace resources; only owner/assigned Teacher/Admin may download submissions. |
| **BR-13** Course discussion forum & moderation | **IMPLEMENTED** | Offering-scoped threads/replies + Teacher/Admin moderation (`CourseDiscussionTests` PASS). |
| **BR-14** Active-semester gating for scheduling | **IMPLEMENTED** | Enforced in `AcademicManagementService` and `AdminController` (`AdminApiIntegrationTests` PASS). |
| **BR-15** Audit trail & >= 1-year retention | **IMPLEMENTED** | `AuditService` logs critical mutations; no user edit/delete endpoints; retention guard >= 365 days. |

---

## 5. Security & Data Integrity Review

| Area | Assessment | Severity / Status |
|---|---|---|
| **Authentication & Cookies** | ASP.NET Core Identity (PBKDF2, lockout 5/15m, `HttpOnly`, `SameSite=Lax`, `SecurePolicy.Always` in Production), `POST` logout, `[ValidateAntiForgeryToken]` with `X-CSRF-TOKEN`. | **Low / Verified** |
| **Authorization & IDOR** | Server-side `[Authorize]` policies + `ICourseAccessService` / `ICurrentUserService` DB-derived ownership across courses, submissions, downloads, notifications, CR notices, and admin APIs. | **Low / Verified** |
| **Upload / Download Security** | Multipart `IFormFile` stored outside `wwwroot` (`App_Data/Submissions`, `App_Data/Resources`) with server-generated GUID filenames, 15 MB cap, extension + MIME + magic-byte/OpenXML validation, and authorized download endpoints. | **Low / Verified** (No AV scanner — see §6) |
| **SQLi, Over-Posting & Errors** | Parameterized EF Core queries, explicit DTO/ViewModel binding, concurrency exception handling (`409` conflict), `UseExceptionHandler` in non-Development, `/health` minimal JSON, `/Home/Status` Admin-only. | **Low / Verified** |
| **Secrets & Demo Seeding** | Zero secrets or passwords in tracked files/batch scripts; `IdentityDataSeeder` strictly disables demo seeding & placeholder resets in `Production`. | **Low / Verified** |
| **Audit Immutability (Honest Scope)** | Application exposes **no** update/delete endpoints for `AuditLogs` and enforces >= 365-day retention in code. However, this is **app-level** immutability — SQL Server `db_owner`/`sysadmin` roles can still modify rows unless restricted at the DB permission/ledger level. | **Informational / Documented** |

---

## 6. Remaining Limitations

1. **No Provisioned Production Host:** `.github/workflows/deploy.yml` publishes static `frontend/` to GitHub Pages only (cannot run ASP.NET Core or SQL Server). No live cloud/campus server is provisioned.
2. **In-App Notifications Only:** Delivery is periodic 30s visibility-aware polling (`NotificationController`); email, SMS, Web Push, and SignalR are not implemented.
3. **No Malware / Antivirus Scanner:** Uploaded course resources and assignment attachments are validated by extension, size, and file signature/OpenXML structure, not scanned by an AV engine.
4. **Manual Human Visual Inspection Not Run:** Automated Playwright checks passed (`35/35`), but physical-device visual QA has not been performed.
5. **Minor CSS Focus Specificity:** `:where(button, a, input, select, textarea):focus-visible` in `frontend/css/global.css` has zero specificity and reported `outlineWidth: 0px` on `[data-testid="login-submit"]` during automated tab probing.

---

## 7. Required Manual Setup, Prerequisites & Operations

- **Prerequisites:** `.NET 10.0 LTS SDK/Runtime`, `Microsoft SQL Server 2019/2022/Express`, writable `App_Data/Resources` and `App_Data/Submissions` directories outside `wwwroot`.
- **Database Setup Order (Non-Destructive):** `01_create_database.sql` -> `02_create_tables.sql` -> `10_identity_tables.sql` -> `03_create_constraints.sql` -> `04_create_indexes.sql` -> `05_create_views.sql` -> `06_seed_data.sql` -> `11_occupancy_and_conflict_audit.sql` -> `12_course_discussions.sql`. Never run `RESET_DATABASE.sql` automatically.
- **Production Configuration Keys (Placeholders Only — Set via Environment / Secret Manager):**
  - `ASPNETCORE_ENVIRONMENT=Production`
  - `ConnectionStrings__CampusSyncConnection=<SQL_SERVER_CONNECTION_STRING>`
  - `CampusSync__SubmissionUploads__StoragePath=<PERSISTENT_PATH_OUTSIDE_WWWROOT>`
  - Persist ASP.NET Core Data Protection keys (`DataProtection-Keys`) and configure `ForwardedHeadersMiddleware` when behind IIS/Nginx/Caddy TLS termination.
- **Backup & Recovery:** Daily full + transaction-log SQL Server backups of `CampusSyncDB` paired with synchronized backups of `App_Data/Resources/` and `App_Data/Submissions/`.

---

## 8. Changed Files & Database Scripts Introduced

- **Backend (`backend/`):** `CampusSync.Web` (`Program.cs`, `appsettings.json`, `Controllers/*`, `Data/*`, `Models/*`, `Services/*`, `ViewModels/*`, `Views/*`), `CampusSync.Tests` (`appsettings.Test.json`, `TestConfiguration.cs`, 12 test suites totaling 233 tests), `CampusSync.slnx`.
- **Frontend (`frontend/`):** `index.html`, `login.html`, `css/{variables,global,layout,components}.css`, `js/{config,api-client,auth,app,dashboard,admin-api,teacher-api,student-api,cr-api,schedule,teacher-workflow,mock-data}.js`, and role pages under `admin/`, `teacher/`, `student/`, `cr/`.
- **Database (`database/`):** Numbered canonical scripts `01`–`12`, `CREATE_TEST_DATABASE.sql`, `RESET_DATABASE.sql` (manual-only), legacy `schema.sql`/`seed.sql` marked obsolete.
- **Docs & Launch (`docs/`, root):** `README.md`, `START.bat`, `start-campus-sync.bat`, `docs/FINAL_PROJECT_STATUS.md`, `docs/DEPLOYMENT_GUIDE.md`, `docs/UI_DESIGN_SYSTEM.md`, `docs/sprint-checkpoints/01`–`06`, and `docs/FUNCTIONAL_SPRINT_FINAL_REPORT.md`.

---

## 9. Recommended Next Steps

- **Must-Fix Before Department Demo:**
  1. Ensure `ASPNETCORE_ENVIRONMENT=Development` with `CampusSync:SeedDemoAccounts=true` and `CampusSync:DemoPassword` set via User Secrets or env var (never in Git) when demonstrating locally, or run `start-campus-sync.bat`.
  2. Optionally raise `button:focus-visible` specificity in `frontend/css/global.css` for crisp keyboard focus outlines across all browsers.
- **Must-Fix Before Production Go-Live:**
  1. Provision target ASP.NET Core 10 host + SQL Server instance with TLS, `ForwardedHeadersMiddleware`, and persistent Data Protection key storage.
  2. Restrict SQL Server `AuditLogs` permissions (`DENY UPDATE, DELETE` for the app DB login) for database-enforced immutability.
  3. Configure automated off-host DB + `App_Data/{Resources,Submissions}` backups and optionally integrate AV/malware scanning for uploads.
  4. Complete manual human visual sign-off on target desktop/mobile devices.
- **Optional Future Enhancements:**
  - Add email/SMTP or Web Push / SignalR notification channels if real-time off-page delivery is desired.
