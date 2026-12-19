# Campus Sync — Pilot Requirements & Product Definition

**Document Type:** Product Discovery & Pilot Readiness Specification  
**Target Institution:** CSE Department, Patuakhali Science and Technology University (PSTU)  
**Baseline Stack:** ASP.NET Core 10 LTS · EF Core 10 · Microsoft SQL Server · Vanilla HTML/CSS/JavaScript  
**Current Verification Baseline:** `233/233` automated tests PASS (`CampusSyncTestDB`), `35/35` Playwright viewport checks PASS (`1440x900` to `360x800`), zero NuGet advisories.  
**Governance Status:** No faculty sponsor or departmental administrator is currently engaged; institutional policies marked *Requires Stakeholder Validation* remain unapproved defaults.

---

## 1. Product Vision & Definition

### 1.1 Product Vision
Build a dependable, calm, and transparent academic coordination platform for the PSTU CSE Department where daily class schedules, room availability, course materials, deadlines, and section notices stay synchronized from a single authoritative database—eliminating missed classes, room double-bookings, and fragmented messaging-group announcements.

### 1.2 Core Problem Being Solved
University departments frequently run on static semester PDFs paired with ad-hoc WhatsApp/Messenger groups:
- When an instructor cannot take a next-day class, students learn late and the empty classroom sits unused while another instructor looks for a makeup/extra-class slot.
- CRs and teachers broadcast notices across informal chats where enrollment boundaries, official timestamps, and audit history are lost.
- Course materials and assignment submissions scatter across drives and emails without consistent deadline/extension enforcement.

### 1.3 Primary Users & Personas
| Persona | Role(s) in System | Primary Goal | Key Constraint |
|---|---|---|---|
| **Department Administrator** | `Administrator` | Maintain master academic data (semesters, courses, sections, rooms, offerings, enrollments, accounts) and inspect audit logs | Only role allowed to mutate official master records (`BR-07`) and activate semesters (`BR-14`) |
| **Faculty Member (Teacher)** | `Teacher` | Confirm/decline next-day classes before 9:00 PM BST, reserve released rooms, manage assigned course workspaces, grade work, grant extensions | Scoped strictly to assigned `CourseOfferings` and active teaching days |
| **Student** | `Student` | Check accurate daily timetable, download course materials, submit assignments before deadline, read relevant notices/notifications | Strictly isolated to enrolled `CourseOfferings` / `Section` (`BR-09`) |
| **Class Representative (CR)** | `Student` + `ClassRepresentative` | Publish verified section-level notices and view represented-section schedule while retaining student capabilities | Server-derived `SectionId` only (`BR-08`); no Teacher/Admin privileges |
| **System Administrator / Operator** | Host & SQL Server Operator | Provision ASP.NET Core host, SQL Server, TLS, backups, storage, and monitoring | Out-of-band infrastructure role (not an in-app persona) |

### 1.4 Product Differentiation & Value Proposition
Unlike a static university timetable portal or generic notice board, Campus Sync connects **dated class confirmation**, **automatic cutoff release**, **atomic FCFS room reservation**, and **enrollment-scoped course delivery** into one closed loop:
- **Closed-loop room utilization:** A declined or unconfirmed class before 9:00 PM `Asia/Dhaka` automatically frees that specific dated room/time slot without corrupting the master weekly routine.
- **Database-enforced fairness & conflict safety:** Simultaneous makeup-class bookings are serialized by SQL Server constraints/transactions (`BR-04`), preventing teacher and room double-bookings (`BR-05`, `BR-06`).
- **Enrollment-isolated coordination:** Every notice, resource, assignment, discussion, and notification is filtered server-side by actual enrollment/assignment (`BR-08`, `BR-09`, `BR-10`).

### 1.5 Core User Journeys
1. **Dynamic Confirmation -> Release -> Reservation:** Teacher views next teaching-day classes -> confirms or declines before 21:00 `Asia/Dhaka` -> `ScheduleCutoffBackgroundService` auto-releases remaining pending slots at/after 21:00 -> another eligible Teacher discovers available released slots and reserves one atomically -> enrolled Students receive targeted notifications -> `AuditLogs` records each transition.
2. **Academic Setup & Timetable:** Admin activates a semester (`BR-14`), configures courses, sections, rooms, offerings, enrollments, and weekly `ClassSchedules` without room/teacher overlaps.
3. **Course Workspace & Assessment:** Teacher uploads course resources (`.pdf`, `.pptx`, `.zip`), posts notices/discussions, creates assignments -> Student downloads resources and submits `multipart/form-data` coursework (up to 15 MB) before deadline or within an authorized extension (`BR-11`) -> Teacher grades and provides feedback.
4. **CR Section Communication:** CR publishes a section notice (`BR-08`); server derives `SectionId` from the CR's persisted profile and notifies only that section's students.

### 1.6 Anti-Goals (What Campus Sync Must Deliberately NOT Become)
- **Not an AI chatbot or predictive analytics toy:** No LLM chat widgets, synthetic engagement scores, or decorative charts.
- **Not a social network or real-time group chat:** Course discussions exist strictly for structured academic Q&A (`BR-13`), not messaging feeds, reactions, or social profiles.
- **Not a full university ERP/accounting/exam-controller suite:** Focus on CSE departmental coordination rather than fee billing, admission, or transcript processing.

---

## 2. Current Product State Evaluation (Verified Against Source Code)

| Area | Status | Source-Code Evidence | Remaining Limitations | Demo Ready? | Real Dept Ready? |
|---|---|---|---|---|---|
| **1. Authentication & Onboarding** | **Implemented (Core)** | `AccountController.cs` (`LoginApi`, `LogoutApi`, `CsrfToken`, `CurrentUser`), `Program.cs` (PBKDF2 Identity, lockout 5/15m, `HttpOnly`, `SameSite=Lax`, `Secure=Always` in Prod), `IdentityDataSeeder.cs` (Dev-only opt-in seeding) | **No self-service password change or password-reset flow** in `AccountController.cs`; **no bulk CSV/student import** (`AdminController.cs` only has single `Users/Create`) | Yes | **No** (needs password reset & onboarding ops) |
| **2. Administrator Operations** | **Implemented** | `AdminController.cs`, `AcademicManagementService.cs` (Departments, Semesters, Courses, Sections, Teachers, Students, Rooms, Offerings, Enrollments, CRs; active-semester gating `BR-14`; soft-drop `Enrollment`) | Single-record creation only; no academic-year rollover wizard | Yes | Partial (needs bulk import & policy sign-off) |
| **3. Teacher Workflows** | **Implemented** | `TeacherController.cs`, `frontend/teacher/*.html` (Dashboard, Confirmations, Reservations, Schedule, Courses, Assignments, Resources, Notifications, Profile) | Dependent on admin-assigned offerings; notification polling only | Yes | Yes (with policy sign-off) |
| **4. Student Workflows** | **Implemented** | `StudentController.cs`, `frontend/student/*.html`, `CourseAccessService.cs` (enrollment-scoped timetable, courses, resources, notices, assignments, notifications, profile) | In-app polling notifications only; no email/SMS alerts | Yes | Yes (with policy sign-off) |
| **5. Class Representative Workflows** | **Implemented** | `CRController.cs`, `NoticeService.cs`, `frontend/cr/*.html` (Student + CR dual role; server-derived `SectionId` for `BR-08`) | Cannot manage schedules or act as co-teacher (by design) | Yes | Yes (subject to CR scope approval) |
| **6. Academic Timetable Management** | **Implemented** | `ClassSchedule` entity separate from `ClassConfirmation`, `AdminController.cs` (`DayOfWeek` `1..7`, `TimeSlot`, active-teacher & room/section overlap checks) | No university holiday / exam-week calendar exception table (`CampusCalendarService.cs` uses fixed `TeachingDays` Sunday–Thursday default) | Yes | **Partial** (needs holiday/exam calendar) |
| **7. Dynamic Schedule Confirmation** | **Implemented** | `ScheduleConfirmationService.cs`, `CampusCalendarService.cs` (`TimeProvider`, `Asia/Dhaka` UTC+6, `< 21:00` cutoff boundary) | Fixed 21:00 rule; no emergency post-cutoff admin override UI | Yes | Partial (cutoff time needs validation) |
| **8. Automatic Class Release** | **Implemented** | `ScheduleCutoffBackgroundService.cs`, `ScheduleReleaseService.cs` (startup catch-up + idempotent DB release) | Single-process `BackgroundService` timer; multi-instance coordination relies on DB uniqueness/state guards | Yes | Yes |
| **9. Classroom & Lab Reservations** | **Implemented** | `ReservationController.cs`, `ReservationService.cs`, SQL filtered unique constraints (atomic FCFS, cancellation restores inventory cleanly) | FCFS without optional chair/admin approval workflow | Yes | Partial (FCFS vs approval needs decision) |
| **10. Conflict Detection** | **Implemented** | `ConflictDetectionService.cs` (teacher & room interval overlap checks; allows back-to-back non-overlapping slots) | Assumes `TimeSlot` / interval boundaries are accurate | Yes | Yes |
| **11. Course Workspaces** | **Implemented** | `CourseController.cs`, `CourseWorkspaceService.cs`, `CourseAccessService.cs` | Unified offering-scoped workspace | Yes | Yes |
| **12. Resources & File Management** | **Implemented** | `ResourceController.cs`, `ResourceService.cs` (`App_Data/Resources`, path-traversal confinement, uploader/Admin delete `BR-12`) | `ResourceService.cs` currently restricts uploads to `.pdf`, `.pptx`, `.zip` only (narrower than assignment submissions); **no AV/malware scanner** | Yes | Partial (expand allowlist + AV scan) |
| **13. Notices & Announcements** | **Implemented** | `NoticeController.cs`, `NoticeService.cs` (Admin global/dept, Teacher offering/dept, CR server-derived section) | No scheduled future-publish UI | Yes | Yes |
| **14. Assignments, Submissions & Grading** | **Implemented** | `AssignmentController.cs`, `AssignmentSubmissionController.cs`, `AssignmentSubmissionService.cs` (`multipart/form-data`, 15 MB, magic-byte/OpenXML check, `App_Data/Submissions`, `BR-11` extensions, resubmission clears stale grade) | **No AV/malware scanner** on uploaded files | Yes | Partial (needs AV scan + backup) |
| **15. Notifications** | **Implemented (In-App)** | `NotificationController.cs`, `NotificationService.cs`, `frontend/js/dashboard.js` (user-scoped, Asia/Dhaka format, `TargetUrl`, 30s visibility-aware polling + backoff) | **In-app polling only** (no email, SMS, push, or SignalR); missed class alerts rely on users opening the web app | Yes | Partial (depends on stakeholder channel expectation) |
| **16. Discussion Forums** | **Implemented** | `DiscussionController.cs`, `DiscussionService.cs` (offering-scoped threads/replies, Teacher/Admin moderation) | Basic Q&A threads (by design, no chat/reactions) | Yes | Yes |
| **17. Audit Trails** | **Implemented (App-Level)** | `AuditService.cs` (records actor, action, entity, timestamp, outcome; `PurgeAuditLogsOlderThanOneYearAsync` blocks purge `< 365` days `BR-15`) | **App-level immutability only** (no user edit/delete APIs, but SQL `db_owner`/`sysadmin` is not blocked at DB permission/ledger level) | Yes | Partial (add SQL `DENY UPDATE, DELETE`) |
| **18. Security & Data Isolation** | **Implemented** | Cookie auth, CSRF (`X-CSRF-TOKEN`), `ICourseAccessService` ownership checks, parameterized EF Core, `/health` minimal JSON, `/Home/Status` Admin-only | Relies on correct reverse-proxy `ForwardedHeadersMiddleware` when TLS-terminated externally | Yes | Partial (add security headers & DB hardening) |
| **19. Responsive Design & Accessibility** | **Implemented (Automated)** | `frontend/css/{variables,global,layout,components}.css`, `docs/UI_DESIGN_SYSTEM.md`, Playwright `35/35` viewport checks PASS (`1440`–`360px`), contrast `16.93:1`/`17.85:1`, `reduced-motion` PASS | **Manual human visual review not run**; `:where(...):focus-visible` in `global.css` has `0` specificity (`outlineWidth: 0px` observed on `login-submit`); unused `frontend/js/mock-data.js` still in repo | Yes | Partial (fix focus specificity & human QA) |
| **20. Deployment & Operational Readiness** | **Local Candidate Only** | `.NET 10` Release/Debug builds (`0` warnings), `START.bat` / `start-campus-sync.bat`, `docs/DEPLOYMENT_GUIDE.md` | **No provisioned host or SQL Server**; `.github/workflows/deploy.yml` is static GitHub Pages showcase only; no automated backups or monitoring | Yes (Local) | **No** (needs provisioned infra) |

---

## 3. Phased Pilot Strategy (No Assumed Institutional Authority)

| Phase | Scope & Participating Roles | Data Requirements | Prerequisites | Key Risks | Success & Exit Criteria |
|---|---|---|---|---|---|
| **Phase A: Controlled Demonstration** *(Current Stage)* | Developer-operated local demo across all 4 roles (`Admin`, `Teacher`, `Student`, `CR`) | **100% synthetic/demo data** in `CampusSyncDB` / `CampusSyncTestDB` (zero real student/faculty PII) | `.NET 10`, local SQL Server, Dev-only demo password initialized | Mistaking local demo for production readiness | All 6 core journeys demonstrated cleanly; `233/233` tests pass |
| **Phase B: Internal Evaluation (Invited Testers)** | Developer + small group of invited CSE peers/testers using **consented test accounts** | Isolated evaluation DB with **explicitly consented synthetic/pseudonymous profiles** only (never import real registrar rosters) | Hosted staging URL over HTTPS, password change/reset flow, DB backups, `:focus-visible` fix | Testers expect email alerts or real departmental data | `>= 90%` task completion in usability walkthrough; zero P0 bugs or data leaks |
| **Phase C: Limited Departmental Pilot** *(Requires Formal Approval)* | **1–2 active CSE courses/sections** + volunteering faculty + section CR + Admin | Official course/section roster **only after written Head/Admin authorization**; privacy & retention notice | Written faculty/admin approval, provisioned server + SQL Server, `AuditLogs` DB `DENY`, AV scanning, holiday calendar, automated daily backups | Missed class notice if users don't check web app; unannounced holiday/exam conflicts | 4 weeks of reliable operation with zero double-bookings, zero unauthorized access incidents, and positive faculty feedback |
| **Phase D: Wider Departmental Adoption** | All active PSTU CSE semesters, courses, labs, and cohorts | Full departmental enrollment lifecycle (bulk CSV/registrar sync + offboarding) | Phase C sign-off, designated departmental system operator, SLA/backup runbook, optional SMTP/email notifications | Operational load of user onboarding & password support | Formal departmental handover and documented operational ownership |

---

## 4. Prioritized Functional, Non-Functional & Operational Requirements

### P0 — Essential Before Real Departmental Pilot (Phase C)
1. **Provisioned Full-Stack Hosting & TLS:** Dedicated ASP.NET Core 10 host + SQL Server + HTTPS reverse proxy (`ForwardedHeadersMiddleware`) + persisted `DataProtection-Keys`.
2. **Account Lifecycle Completeness:** Self-service authenticated password change, admin-assisted or token-based password reset, and bulk user/enrollment CSV onboarding.
3. **Holiday & Exam-Week Calendar Exceptions:** Configurable non-teaching dates/holidays in `CampusCalendarService` so cutoff/release never fires on university holidays or exam weeks.
4. **Automated Database & File Backup/Restore:** Daily full + log SQL Server backups paired with synchronized backups of `App_Data/Resources` and `App_Data/Submissions`, verified by restore drills.
5. **Database-Level Audit Protection:** SQL Server permissions (`DENY UPDATE, DELETE` on `AuditLogs` for the application DB login).
6. **File Malware Scanning & Unified Resource Allowlist:** Antivirus/malware scan hook for uploaded attachments and stakeholder-approved resource types.
7. **Keyboard Focus & Manual Device QA:** Fix `:where(...):focus-visible` zero-specificity issue in `frontend/css/global.css` and complete human visual/usability testing on real phones/laptops.

### P1 — Important for Reliable Departmental Operation
1. **Structured Error Monitoring & Health Alerting:** Centralized logs (Serilog/OpenTelemetry/OS event sink) + uptime alerting on `/health` and `ScheduleCutoffBackgroundService` failures.
2. **Email / Digest Notification Option (If Required by Faculty):** Optional SMTP notification fallback for critical class cancellations/room changes if in-app polling is deemed insufficient.
3. **Emergency Schedule Override Workflow:** Auditable Admin/Teacher post-cutoff cancellation or room-reassignment flow for same-day emergencies.
4. **Data Retention & Privacy Policy:** Written retention schedule for submissions, notices, and deactivated student accounts.
5. **Remove Unused Legacy Artifacts:** Cleanly retire/remove unused `frontend/js/mock-data.js` (1,349 lines) once verified unreferenced.

### P2 — Future Improvements
1. **SignalR / Web Push Real-Time Updates:** Live UI badge updates without 30s polling delay.
2. **ICS Calendar Export:** Read-only `.ics` feed for personal calendars.
3. **Multi-Department / Faculty Expansion:** Tenant/department scoping beyond initial CSE deployment if adopted university-wide.

---

## 5. Pilot Acceptance Criteria (Phase C Entry Gate)

- **Functional:** All P0 engineering and stakeholder-approved policy defaults implemented and passing automated integration + Playwright E2E tests (`0` failures).
- **Security:** Validated authorization/IDOR isolation, HTTPS-only cookies in Production, DB-level `DENY UPDATE, DELETE` on `AuditLogs`, AV scan active on uploads, zero secrets in repo/logs.
- **Operational:** Documented backup/restore drill passed within RTO/RPO targets; named departmental system operator assigned; written faculty/admin pilot approval recorded.
