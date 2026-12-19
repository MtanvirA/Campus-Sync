# Campus Sync — Final Project Status & Architecture Dossier

**Milestone:** Full-Stack Restoration, Hardening & Release Candidate Gate  
**System Status:** Demonstration-Ready Local Full-Stack Release Candidate (Production Hosting Not Yet Provisioned)  
**Last Verified:** December 2026  
**Institution:** Patuakhali Science and Technology University (PSTU), Faculty of CSE  

---

## 1. System Architecture Overview

Campus Sync is engineered as a unified ASP.NET Core 10 LTS + Microsoft SQL Server academic scheduling and coordination platform serving a vanilla HTML/CSS/JavaScript frontend from the same origin:
```
+---------------------------------------------------------------------------------+
|                       CAMPUS SYNC CLIENT LAYER (BROWSER)                        |
|   Landing (/) -> /index.html | /login.html | Admin | Teacher | Student | CR     |
|   Semantic HTML5 | Vanilla JS Clients | Modular CSS Tokens | Anti-Forgery Guard |
+---------------------------------------------------------------------------------+
                                      │ HTTP / HTTPS (Same-Origin APIs & Views)
                                      ▼
+---------------------------------------------------------------------------------+
|                    APPLICATION & MIDDLEWARE LAYER (ASP.NET CORE 10 LTS)         |
|   - Routing & Controllers (Admin, Teacher, Student, CR, Account, Home)          |
|   - Identity & Authentication Middleware (HttpOnly Cookie, PBKDF2, Secure Prod) |
|   - Role-Based Authorization Policies (Admin, Teacher, Student, CR)             |
|   - Background Automation (ScheduleCutoffBackgroundService @ 21:00 BST)         |
|   - Domain Services (Reservation, Confirmation, Calendar, Conflict, Audit)      |
+---------------------------------------------------------------------------------+
                                      │ EF Core 10 (10.0.16, Async / Unit of Work)
                                      ▼
+---------------------------------------------------------------------------------+
|                          DATA STORAGE LAYER (SQL SERVER)                        |
|   - Relational Schema (3NF): Users, Teachers, Students, Courses, Schedules      |
|   - Physical Constraints: Filtered Unique Indexes, Foreign Keys, Check Rules    |
|   - Immutable Audit Logging: AuditLogs Table with Actor & Operational Context   |
+---------------------------------------------------------------------------------+
```

---

## 2. Core Modules & Implementation Status

| Module | Status | Technical Implementation Summary |
| :--- | :---: | :--- |
| **Authentication** | VERIFIED | ASP.NET Core Identity with `HttpOnly`, `SameSite=Lax` cookies (`Secure=Always` in Production), PBKDF2 hashing, CSRF protection (`X-CSRF-TOKEN`), `POST`-only `LogoutApi`, and safe opt-in Development-only demo password initialization. |
| **Authorization** | VERIFIED | Server-side role policies across controllers and services. Ownership and enrollment isolation enforced in domain services. `/Home/Status` restricted to `Administrator`; `/health` returns minimal liveness/readiness JSON. |
| **Academic Master Management (BR-07, BR-14)** | VERIFIED | Administrator CRUD for Users, Teachers, Students, Departments, Semesters, Courses, Sections, Rooms, and Master Routines with active-semester gating. |
| **Schedule Confirmation (BR-01, BR-02)** | VERIFIED | Teachers confirm or decline next teaching-day classes before 9:00 PM BST (UTC+6). `ScheduleCutoffBackgroundService` auto-releases overdue pending classes idempotently across restarts. |
| **Room Reservation Engine (BR-03, BR-04)** | VERIFIED | Declined and auto-released slots populate open inventory (excluding actively reserved/inactive slots). FCFS booking enforced atomically in SQL Server. |
| **Conflict Detection (BR-05, BR-06)** | VERIFIED | Server-side teacher and room collision checks scoped to active semesters/offerings, preserving legitimate back-to-back classes. |
| **Course Workspace & Discussions** | VERIFIED | Offering-scoped resources, notices, assignments, and discussion threads with safe relative storage paths (no path traversal) and teacher/admin moderation. |
| **Assignments, Submissions & Grading (BR-11, BR-12)** | VERIFIED | Teachers create assignments, grade submissions, and grant deadline extensions; students submit via `multipart/form-data` (15 MB allowlist + magic-byte/OpenXML validation stored outside `wwwroot` in `App_Data/Submissions`) with late submissions rejected unless a valid extension applies. |
| **Notices & Communication (BR-08)** | VERIFIED | Administrators publish department/global notices; Teachers publish for assigned offerings/departments; CRs publish strictly for their database-derived assigned section. |
| **Event Notifications (BR-10)** | VERIFIED | User-scoped in-app notifications persisted on schedule confirmations, releases, reservations, notices, and assignments with Asia/Dhaka timestamps, deep-links, and 30-second visibility-aware polling (no email/SMS/push). |
| **Audit Trail (BR-15)** | VERIFIED | Critical administrative, scheduling, reservation, and notice mutations write to `AuditLogs` with actor, action, entity, timestamp, and outcome; no user-facing edit/delete endpoints exist (database-admin protection requires SQL Server permissions). |
| **Frontend UI/UX & Same-Origin Launch** | VERIFIED | Vanilla HTML/CSS/JS modular token system refined and verified via live HTTP smoke checks and automated Playwright Chromium (`145.0.7632.6`) E2E + 5-viewport (`1440x900`, `1280x800`, `768x1024`, `390x844`, `360x800`) + accessibility checks (`35/35` viewport checks with `0` overflows/errors). |

---

## 3. Verified Build & Automated Test Results

- **Restore & Build (`CampusSync.slnx`)**:
  - `dotnet restore CampusSync.slnx` — **PASS**
  - `dotnet build CampusSync.slnx -c Release --no-restore` — **PASS** (`0 Warning(s), 0 Error(s)`)
  - `dotnet build CampusSync.slnx -c Debug --no-restore` — **PASS** (`0 Warning(s), 0 Error(s)`)
  - `dotnet publish backend/CampusSync.Web/CampusSync.Web.csproj -c Release --no-restore` — **PASS** (bundles `frontend/` into publish output)
- **Full Automated Test Suite (`CampusSyncTestDB` only)**:
  - **Total Tests**: **233**
  - **Passed**: **233** (100%)
  - **Failed**: **0**
  - **Skipped**: **0**
  - **Test Suites Covered**: `IdentitySeedingRegressionTests`, `AuthenticationAndAuthorizationTests`, `SchedulingAndReservationTests`, `TeacherWorkflowIntegrationTests`, `CourseWorkspaceTests`, `CourseDiscussionTests`, `StudentAndCrWorkflowIntegrationTests`, `AdminApiIntegrationTests`, `AcademicManagementTests`, `BackendHardeningAndValidationTests`, `AssignmentSubmissionAttachmentTests`, `NotificationExperienceTests`.
- **Live Local Full-Stack HTTP Smoke Check (`http://localhost:5200`)**:
  - **PASS**: `GET /` (`302` -> `/index.html`, `200`), `GET /index.html` (`200`), `GET /login.html` (`200`), `GET /health` (`200`, minimal JSON), `GET /Home/Status` anonymous (`302` to `/Account/Login`), and authenticated login + dashboard + core API + logout checks for all 4 demo roles (Admin, Teacher, Student, CR).
- **Automated Browser E2E, Responsive & Accessibility Check (Playwright Chromium `145.0.7632.6`)**:
  - **PASS**: `35/35` viewport checks (`1440x900`, `1280x800`, `768x1024`, `390x844`, `360x800`) with `0` horizontal overflows, `0` console errors, `0` JS `pageerror`s, all 6 role & IDOR journeys passing, WCAG AAA text/button contrast, and `prefers-reduced-motion` verified. Manual human visual sign-off on target devices remains recommended before production launch.

---

## 4. Known Boundaries & Remaining Prerequisites Before Production

1. **Hosting Infrastructure Not Provisioned**: No cloud/server host or managed SQL Server instance has been selected or provisioned yet. `.github/workflows/deploy.yml` is a manual static-only GitHub Pages showcase and not a full-stack deployment pipeline (see [DEPLOYMENT_GUIDE.md](../operations/DEPLOYMENT_GUIDE.md)).
2. **Manual Visual Browser Review**: Automated Playwright Chromium checks (`35/35` viewports) passed, but manual human visual sign-off on physical devices and fixing `:where(...):focus-visible` button specificity in `global.css` are recommended before production launch.
3. **File Storage, Malware Scanning & Data Protection**: Course resources (`App_Data/Resources`) and assignment uploads (`App_Data/Submissions`) use local disk storage outside `wwwroot` without an integrated AV/malware scanner; production deployments should mount persistent backed-up storage, consider AV scanning, and persist ASP.NET Core Data Protection keys across restarts.
4. **Reverse Proxy Forwarded Headers**: When deploying behind Nginx, Caddy, or IIS with TLS termination, configure `ForwardedHeadersMiddleware` for the chosen proxy's trusted IP/network.
