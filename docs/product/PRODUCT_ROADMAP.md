# Campus Sync — Product Experience Direction & Prioritized Roadmap

**Document Type:** Product Strategy, UX Direction & Engineering Roadmap  
**Baseline Stack:** ASP.NET Core 10 LTS · EF Core 10 · Microsoft SQL Server · Vanilla HTML/CSS/JavaScript  
**Baseline Verification:** `233/233` automated tests PASS (`CampusSyncTestDB`), `35/35` Playwright viewport checks PASS (`1440`–`360px`).

---

## 1. Current Product Maturity & Verified Gaps

While all 15 proposal business rules (`BR-01`–`BR-15`) pass automated testing in a local environment, source-level inspection identifies several concrete operational and UX gaps that distinguish a **local demo candidate** from a **departmental pilot**:

1. **Missing Password Change / Reset Flow:** `AccountController.cs` provides `LoginApi`, `LogoutApi`, `CsrfToken`, and `CurrentUser`, but no authenticated password-change endpoint or forgot/admin-reset workflow.
2. **Missing Bulk User / Enrollment Onboarding:** `AdminController.cs` supports single-user creation (`Admin/Api/Users/Create`) only; onboarding a 60–120 student cohort requires validated CSV import.
3. **No Holiday / Exam-Week Calendar Exceptions:** `CampusCalendarService.cs` models a fixed weekly `TeachingDays` set (Sunday–Thursday default) with no blackout/holiday dates.
4. **Inconsistent File Allowlist on Course Resources:** `ResourceService.cs` restricts course resource uploads to `.pdf`, `.pptx`, `.zip`, whereas `AssignmentSubmissionService.cs` supports 12 document/source-code formats up to 15 MB.
5. **No Malware/AV Scanning on Uploads:** Both `ResourceService` and `AssignmentSubmissionService` validate extension, size, MIME, and signature/OpenXML structure outside `wwwroot`, but lack AV scanning.
6. **App-Level vs DB-Level Audit Immutability:** `AuditService.cs` prevents purging logs `< 365` days and exposes no edit/delete endpoints, but SQL Server `AuditLogs` permissions are not yet hardened with `DENY UPDATE, DELETE`.
7. **CSS `:focus-visible` Specificity Bug & Unused Legacy File:** `:where(button, a, input, select, textarea):focus-visible` in `frontend/css/global.css` has zero specificity (reported `outlineWidth: 0px` on `login-submit` during Playwright tabbing); `frontend/js/mock-data.js` (1,349 lines) remains unused in the repo.
8. **No Provisioned Host / Backups / Monitoring:** Hosting, TLS reverse proxy, automated DB + `App_Data/*` backups, and alerting are not yet provisioned.

---

## 2. Product Experience Direction ("Modern SaaS with Thoughtful Personality")

Preserve the existing **vanilla HTML/CSS/JavaScript + modular CSS tokens** (`frontend/css/variables.css`, `global.css`, `layout.css`, `components.css`, `docs/UI_DESIGN_SYSTEM.md`) — no React/Tailwind migration needed.

| UX Dimension | Direction & Practical Improvements |
|---|---|
| **Navigation & IA** | Keep role-isolated shells (`admin/`, `teacher/`, `student/`, `cr/`), with clear active-state pills, consistent "Back to overview" breadcrumbs, and a fast Student <-> CR context switch. |
| **Visual Identity, Type & Color** | Crisp light academic slate foundation (`#f7f9fc` / `#0f172a` ink) paired with PSTU CSE cobalt-blue (`#1d4ed8`) primary accents, warm amber for approaching 9:00 PM deadlines, and `tabular-nums` on every timetable/countdown. |
| **Role-Specific Dashboards** | **Teacher:** Lead with "Tomorrow's Confirmation Countdown" + 1-click Confirm/Decline + "Released Slots Available Now". **Student:** Lead with "Today's Next Class + Room" and "Due Soon Assignments". **CR:** Lead with represented section status + quick notice composer. **Admin:** Active semester banner + conflict/audit summary. |
| **Academic Timetable** | Desktop weekly grid with distinct visual badges for `Confirmed`, `Released`, and `Makeup Reserved`; `< 768px` mobile switches cleanly to a day-grouped agenda list (zero clipped columns). |
| **Notification Center** | Clean chronological inbox with Asia/Dhaka relative+exact timestamps, direct `TargetUrl` deep-links, unread pill with `aria-live="polite"`, and honest Retry banner on network failure. |
| **Empty, Loading & Error States** | Replace generic spinners with structured skeleton rows; give every empty state a domain-helpful next step (e.g., *"No released slots yet — check back after 9:00 PM BST"*). |
| **Purposeful Micro-Interactions** | Subtle 150ms button press/badge transitions honoring `prefers-reduced-motion: reduce`; toast confirmation receipts with server timestamps on submit/confirm/reserve. |
| **Accessibility** | Fix `:where(...):focus-visible` specificity so keyboard focus rings are unmistakably visible on every button/link; complete manual screen-reader + physical mobile touch verification. |

---

## 3. Prioritized Roadmap (5 Tracks)

### Track 1 — Required Corrections to Existing Implementation
| Task | Priority | Reason | Expected Outcome & Measurable Criterion | Dependencies | Complexity | Autonomy |
|---|---|---|---|---|---|---|
| **Fix `:focus-visible` button outline specificity** | **P0** | Playwright found `outlineWidth: 0px` on `login-submit` due to `:where(...)` `0` specificity in `global.css` | All interactive buttons/links show `>= 2px` visible focus outline under keyboard Tab in Playwright check | None | Small | Independent |
| **Add self-service password change & Admin reset** | **P0** | Real users cannot change initial passwords or recover forgotten accounts | Authenticated `ChangePassword` + Admin-triggered one-time reset tested via integration & E2E tests | DEC-05 (policy) | Medium | Independent (core) / Stakeholder (policy) |
| **Retire unused `frontend/js/mock-data.js`** | **P1** | 1,349-line unreferenced legacy file creates maintenance confusion | Confirm zero HTML references (`Select-String`), remove file, and verify all 14 remaining JS files + 233 tests pass | None | Small | Independent |
| **Align `ResourceService` & `AssignmentSubmission` allowlists** | **P1** | Teachers cannot upload `.docx`/`.xlsx`/`.txt` in course resources | Configurable allowlist in `appsettings.json` matching approved academic formats with signature validation | DEC-08 | Small | Independent (code) / Stakeholder (formats) |

### Track 2 — Product Experience & Usability Improvements
| Task | Priority | Reason | Expected Outcome & Measurable Criterion | Dependencies | Complexity | Autonomy |
|---|---|---|---|---|---|---|
| **Manual physical-device visual & screen-reader QA** | **P0** | Automated Playwright passed (`35/35`), but human eye & touch QA not yet run | Signed QA checklist across Android/iOS mobile (`360px`–`430px`) and desktop Chrome/Edge with zero clipping | Hosted staging or LAN demo | Small | Independent |
| **Bulk CSV user & enrollment import (Admin)** | **P0** | Single-user UI does not scale to 60–120 students per batch | Validated CSV upload preview + idempotent upsert for Students/Enrollments with row-level error report | DEC-05, DEC-06 | Medium | Independent (tool) / Stakeholder (CSV format) |
| **Action-first dashboard cards & toast receipts** | **P1** | Makes 9:00 PM confirmation & submission receipts immediately obvious | Teacher countdown & Student due-soon cards above the fold; dismissible ARIA status toasts on actions | None | Medium | Independent |
| **Mobile agenda view polish for timetables** | **P1** | Improves scannability of multi-slot days on `360px`–`390px` screens | Day-grouped collapsible cards on `< 768px` with `0` horizontal overflow | None | Small | Independent |

### Track 3 — Operational Infrastructure
| Task | Priority | Reason | Expected Outcome & Measurable Criterion | Dependencies | Complexity | Autonomy |
|---|---|---|---|---|---|---|
| **Provision ASP.NET Core 10 + SQL Server staging/pilot host** | **P0** | No live server/DB exists yet; GitHub Pages is static-only | HTTPS URL with `ForwardedHeadersMiddleware`, persisted `DataProtection-Keys`, and `/health` returning `200` | Hosting selection | Large | Requires Infra/Admin |
| **Automated SQL Server & `App_Data/*` backup/restore** | **P0** | Protects schedules, grades, and uploaded files from data loss | Daily automated DB + `App_Data/{Resources,Submissions}` backup job + documented successful restore test | Provisioned host | Medium | Independent once hosted |
| **SQL Server `AuditLogs` `DENY UPDATE, DELETE`** | **P0** | Upgrades `AuditLogs` from app-level to DB-login-enforced immutability | Application DB user receives SQL permission error on `UPDATE`/`DELETE` `AuditLogs` | SQL Server setup | Small | Independent once hosted |
| **Malware/AV scanning integration on uploads** | **P0** | Protects teachers/students downloading uploaded files | ClamAV/Defender scan step runs before persisting uploads; EICAR test file rejected | Provisioned host | Medium | Independent |
| **Structured logging & `/health` uptime alerts** | **P1** | Detects `ScheduleCutoffBackgroundService` or DB outages early | Centralized log sink + alert rule when `/health` fails or cutoff job logs error | Provisioned host | Small | Independent |

### Track 4 — Stakeholder-Dependent Requirements
| Task | Priority | Reason | Expected Outcome & Measurable Criterion | Dependencies | Complexity | Autonomy |
|---|---|---|---|---|---|---|
| **Academic Holiday & Exam-Week Calendar** | **P0** | Prevents 9:00 PM auto-release firing on holidays/exam weeks | `AcademicHolidays` admin table consulted by `CampusCalendarService`; regression tests pass | DEC-02 | Medium | Requires Stakeholder Input |
| **Same-day emergency post-cutoff override** | **P1** | Handles faculty illness after 9:00 PM BST | Auditable Teacher/Admin emergency cancel action + student notifications | DEC-01 | Medium | Requires Stakeholder Approval |
| **Formal Data Retention & Privacy Notice** | **P1** | Clarifies submission/account retention beyond `BR-15` audit logs | Published retention policy & admin archive command | DEC-09 | Small | Requires Stakeholder Approval |

### Track 5 — Optional Future Enhancements
| Task | Priority | Reason | Expected Outcome & Measurable Criterion | Dependencies | Complexity | Autonomy |
|---|---|---|---|---|---|---|
| **Optional SMTP Email Digest / Urgent Alerts** | **P2** | Fallback for students who miss in-app polling on urgent room changes | Opt-in email dispatch on cancellation/room change when SMTP configured | DEC-07 + SMTP server | Medium | Requires Stakeholder Approval |
| **SignalR Real-Time Notification Push** | **P2** | Instant UI updates without 30s polling | WebSocket hub pushes unread count updates with polling fallback | Provisioned host | Medium | Independent |
| **Read-Only `.ics` Timetable Feed** | **P2** | Lets students/teachers view schedule in Google/Apple Calendar | Tokenized read-only `.ics` endpoint scoped to user's enrolled/assigned classes | None | Small | Independent |

---

## 4. Do Not Rebuild (Verified Working Core)

Do **not** spend sprint capacity rewriting these verified modules:
- **Dynamic Schedule Confirmation & Background Release Engine** (`ScheduleConfirmationService`, `ScheduleReleaseService`, `ScheduleCutoffBackgroundService`, `CampusCalendarService` UTC+6 logic).
- **Atomic FCFS Reservation & Conflict Detection** (`ReservationService`, `ConflictDetectionService`, SQL Server unique constraints).
- **Server-Side Role & Course Access Isolation** (`CourseAccessService`, `CurrentUserService`, `NoticeService` CR section derivation, `AuditService`).
- **Secure Multipart Assignment Submission & Authorized Download** (`AssignmentSubmissionService`, `AssignmentSubmissionController`).
- **In-App Notification Polling Center** (`NotificationService`, `NotificationController`, `dashboard.js` 30s visibility-aware polling).

---

## 5. Pilot-Readiness Milestones

1. **Milestone 1 — Staging & Usability Ready (Phase B Entry):** `:focus-visible` fixed, password change/reset added, `mock-data.js` retired, HTTPS staging host + backups live, physical-device QA passed.
2. **Milestone 2 — Departmental Pilot Gate (Phase C Entry):** Faculty/Admin decisions (`DEC-01`–`DEC-06`) signed off, `AcademicHolidays` implemented, bulk CSV import ready, SQL `AuditLogs` `DENY` applied, AV scan active, written approval obtained.
3. **Milestone 3 — Departmental Handover (Phase D Entry):** 4-week Phase C pilot completed with zero double-bookings, zero unauthorized data exposures, and designated departmental operator trained.
