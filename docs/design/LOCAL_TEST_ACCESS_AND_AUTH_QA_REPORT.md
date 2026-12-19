# Campus Sync — Local Test Accounts & Authenticated Browser QA Report

**Branch:** `feature/campus-sync-redesign` (uncommitted Stage 1–5 work preserved; no Stage 6 UI changes made)
**Date:** 2026-12-19

---

## 1. Confirmed Local Database Isolation

- **Target server:** `localhost`
- **Target database:** `CampusSyncDB`
- **Configuration source:** `backend/CampusSync.Web/appsettings.Development.json` (`CampusSyncConnection`, Windows Integrated Auth; no credentials printed or stored in this report).
- **Guard verified before provisioning:** Temporary provisioning utility parsed the effective connection string with `SqlConnectionStringBuilder` and aborted unless `DataSource` was local (`localhost`, `(local)`, `.`, or `127.0.0.1`) and `InitialCatalog` was exactly `CampusSyncDB`.
- **Confirmation:** No production database was accessed or modified.

---

## 2. Existing Authentication & Demo-Seeding Mechanism

- Inspected [IdentityDataSeeder.cs](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/backend/CampusSync.Web/Data/IdentityDataSeeder.cs), [appsettings.json](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/backend/CampusSync.Web/appsettings.json), and [appsettings.Development.json](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/backend/CampusSync.Web/appsettings.Development.json).
- Canonical Identity roles: `Administrator`, `Teacher`, `Student`, `ClassRepresentative`.
- `SeedDemoAccounts` and `ResetPlaceholderDemoPasswords` default to `false` and are strictly guarded to `Development` only.
- Existing `DemoAccounts` in `IdentityDataSeeder.cs` (`tanvir@admin.pstu.ac.bd`, `muradul.bashir@pstu.ac.bd`, `2302002@student.pstu.ac.bd`, `2302014@student.pstu.ac.bd`) already had non-placeholder PBKDF2 hashes in local `CampusSyncDB`, and neither `CampusSync:DemoPassword` nor `CAMPUSSYNC_DEMO_PASSWORD` was configured.
- All existing seeded accounts were left completely untouched.

---

## 3. Dedicated Synthetic Test Identities Provisioned

Provisioned idempotently via ASP.NET Core Identity `UserManager<ApplicationUser>` / `RoleManager<ApplicationRole>` using a temporary local utility (deleted immediately after running):

| Role(s) | Email | UserId | Full Name | Synthetic Academic Association |
| --- | --- | --- | --- | --- |
| `Administrator` | `qa.admin@local.campussync.test` | `95` | `QA Administrator` | Local management access |
| `Teacher` | `qa.teacher@local.campussync.test` | `96` | `QA Teacher` | `TeacherId=32`, `OfferingId=58` (`CCE-221`, `Section QA`), 2 verified schedules (Sun P6 & Mon P7, Room 302) |
| `Student` | `qa.student@local.campussync.test` | `97` | `QA Student` | `StudentId=63`, `StudentIdNumber=QA-2302901`, `Section A` (`SectionId=1`), 10 active enrollments |
| `ClassRepresentative`, `Student` | `qa.cr@local.campussync.test` | `98` | `QA Class Representative` | `StudentId=64`, `StudentIdNumber=QA-2302902`, dedicated `Section QA` (`SectionId=7`, `ClassRepresentativeUserId=98`), enrolled in `OfferingId=58` |

---

## 4. Password Storage & Security Boundaries

- **Four separate, cryptographically random 24-character passwords** were generated via `System.Security.Cryptography.RandomNumberGenerator` and stored exclusively outside the repository in local `.NET User Secrets` (`UserSecretsId = campussync-web-identity-secrets`):
  - `CampusSync:LocalQa:AdminPassword`
  - `CampusSync:LocalQa:TeacherPassword`
  - `CampusSync:LocalQa:StudentPassword`
  - `CampusSync:LocalQa:CrPassword`
- **Zero credentials, password hashes, session cookies, tokens, or connection-string secrets** were written to source files, tracked `.env` files, Markdown reports, Playwright scripts, screenshots, terminal output, or chat.
- Authentication, authorization, and role checks were never weakened or bypassed.

---

## 5. Actual Authenticated Browser Login Results

- **Real Cookie Login (`POST /Account/Login` via `/login.html`, zero mocked routes):**
  - `Student` (`qa.student@local.campussync.test`): **PASS** → redirected to `/student/dashboard.html`, `/Account/CurrentUser` verified `Student`.
  - `Teacher` (`qa.teacher@local.campussync.test`): **PASS** → redirected to `/teacher/dashboard.html`, `/Account/CurrentUser` verified `Teacher`.
  - `Administrator` (`qa.admin@local.campussync.test`): **PASS** → redirected to `/admin/dashboard.html`, `/Account/CurrentUser` verified `Administrator`.
  - `ClassRepresentative` (`qa.cr@local.campussync.test`): **PASS** → redirected to `/cr/dashboard.html`, `/Account/CurrentUser` verified `Student` + `ClassRepresentative`.
- **Unauthenticated Redirect Protection (verified in both Antigravity's built-in browser and Playwright):**
  - `/student/dashboard.html` → `/login.html` (**PASS**)
  - `/teacher/dashboard.html` → `/login.html` (**PASS**)
  - `/admin/dashboard.html` → `/login.html` (**PASS**)
  - `/cr/dashboard.html` → `/login.html` (**PASS**)
  - Note: Credentials were never passed to the built-in browser subagent prompt so they remain excluded from subagent logs; full authenticated cookie logins ran locally against `http://localhost:5200` via Playwright reading `.NET User Secrets` strictly in memory.

---

## 6. Pages Inspected Per Role (32/32 Pages)

All 32 pages returned cleanly without redirects, overflow (`scrollWidth <= innerWidth`), console errors, or failed requests at `1440×900` (and representative pages at `390×844`):

- **Student (8 desktop + 3 mobile):** `dashboard.html`, `timetable.html`, `assignments.html`, `courses.html`, `notices.html`, `notifications.html`, `resources.html`, `profile.html`
- **Teacher (9 desktop + 3 mobile):** `dashboard.html`, `confirmations.html`, `schedule.html`, `reservations.html`, `courses.html`, `assignments.html`, `resources.html`, `notifications.html`, `profile.html`
- **Administrator (10 desktop + 2 mobile):** `dashboard.html`, `users.html`, `teachers.html`, `students.html`, `courses.html`, `rooms.html`, `schedules.html`, `reservations.html`, `notices.html`, `audit-log.html`
- **Class Representative (5 desktop + 3 mobile):** `dashboard.html`, `notices.html`, `schedule.html`, `notifications.html`, `profile.html`

---

## 7. Data-Hydration Results

- **Student:** Hydrated real `QA Student` identity, `2023-2024 Batch · Section A`, `10` enrolled courses, next upcoming class (`CCE-221 Digital Logic Design`, `09:00 - 09:40`, `CSE-FBA Building - PME Lab`), and `2` real notices (`Welcome to Level-2, Semester-II`, `Section A Academic Coordination Notice`).
- **Teacher:** Hydrated real `QA Teacher` identity, live Asia/Dhaka 9:00 PM confirmation cutoff banner for Sunday `2026-12-20`, and `1` tomorrow class (`CCE-221 · Section QA`, `14:15:00 - 14:55:00`, `Academic Building 302`).
- **Administrator:** Hydrated real `QA Administrator` identity, `98` total users (`32` faculty, `64` students), `47` active courses across `7` sections, live audit activity stream.
- **Class Representative:** Hydrated real `QA Class Representative` identity, `CR · Section QA` scope pill, `Section QA live schedule` (`CCE-221`, `QA Teacher`, `302 (Academic Building)`), and section-scoped `/CR/DashboardData` verified as `{ sectionId: 7, sectionName: "QA" }`.

---

## 8. Authorization-Boundary Results

All **8/8** cross-role checks were **BLOCKED**:

| Role | Target | Type | Result |
| --- | --- | --- | --- |
| `Student` | `/admin/dashboard.html` | UI | Redirected to `/student/dashboard.html` (**Blocked**) |
| `Student` | `/teacher/dashboard.html` | UI | Redirected to `/student/dashboard.html` (**Blocked**) |
| `Student` | `/Admin/DashboardData` | API | Blocked (manual redirect / unauthorized, status `0` opaque redirect) |
| `Teacher` | `/admin/dashboard.html` | UI | Redirected to `/teacher/dashboard.html` (**Blocked**) |
| `Teacher` | `/Admin/DashboardData` | API | Blocked (manual redirect / unauthorized, status `0` opaque redirect) |
| `ClassRepresentative` | `/admin/dashboard.html` | UI | Redirected to `/cr/dashboard.html` (**Blocked**) |
| `ClassRepresentative` | `/teacher/dashboard.html` | UI | Redirected to `/cr/dashboard.html` (**Blocked**) |
| `ClassRepresentative` | `/Admin/DashboardData` | API | Blocked (manual redirect / unauthorized, status `0` opaque redirect) |

---

## 9. Console Errors, Failed Requests & UX Findings for Stages 6–7

- **Console errors across all 4 authenticated sessions (32 pages):** `0`
- **Failed network requests (`status >= 400`) across all 4 authenticated sessions:** `0`
- **External CDN requests (verified in built-in browser):** `0`
- **UX Observations for upcoming stages:**
  1. **Stage 6 (Admin):** `admin/dashboard.html` still uses 4 repetitive `.summary-card` tiles with Unicode symbols (`○`, `▦`, `◷`, `◇`) and renders `"Good morning, QA"` in the afternoon (`Asia/Dhaka`).
  2. **Stage 7 (CR):** `cr/dashboard.html` still uses 4 repetitive `.summary-card` tiles with Unicode symbols (`≡`, `!`, `↗`, `◉`) and labels the card `"Today's classes"` / `"Saturday, Dec 19, 2026"` while displaying Sunday's `CCE-221` session.
  3. **Teacher polish (minor):** `teacher/dashboard.html` formats tomorrow's time with seconds (`14:15:00 - 14:55:00`) instead of `HH:mm`.

---

## 10. Screenshots Location

Genuine post-login desktop (`1440×900`) and mobile (`390×844`) screenshots (no credentials captured):
`C:\Users\tanvi\CampusSync_AuthQA_Screenshots_20261219\`

---

## 11. Known Limitations

- The QA accounts are retained locally in `CampusSyncDB` and are **not** seeded automatically into other environments or production.
- Destructive write workflows (creating/deleting records, submitting assignments, posting notices) were intentionally skipped to keep `CampusSyncDB` clean.
- No password reset or account deletion was performed during QA; see Section 12 below.

---

## 12. Rotating Passwords & Removing Local Test Accounts

### Rotate a QA password
```powershell
dotnet user-secrets set "CampusSync:LocalQa:StudentPassword" "<NEW_STRONG_PASSWORD>" --project backend/CampusSync.Web/CampusSync.Web.csproj
```
Then reset the matching user's Identity password hash using `UserManager<ApplicationUser>.GeneratePasswordResetTokenAsync` + `ResetPasswordAsync` (or re-run a local provisioner referencing the updated secret).

### Remove the four synthetic QA accounts & `Section QA` later
1. Remove the 4 User Secret keys:
   ```powershell
   foreach ($k in 'AdminPassword','TeacherPassword','StudentPassword','CrPassword') {
     dotnet user-secrets remove "CampusSync:LocalQa:$k" --project backend/CampusSync.Web/CampusSync.Web.csproj
   }
   ```
2. On local `CampusSyncDB` only, delete dependent synthetic rows in order (`ClassSchedules` where `Notes = 'Local QA synthetic schedule'`, `CourseEnrollments` for `StudentId` of `QA-2302901`/`QA-2302902`, `CourseOfferings` for `SectionName = 'QA'`, `Students` with `StudentIdNumber LIKE 'QA-%'`, `Teachers` with `LecturerInitials = 'QAT'`, `Sections` where `SectionName = 'QA'`, and `Users` where `Email LIKE 'qa.%@local.campussync.test'`).
