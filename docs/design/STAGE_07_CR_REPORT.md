# Campus Sync Redesign — Stage 7: Class Representative Workspace Report

**Branch:** `feature/campus-sync-redesign` (uncommitted; Stage 1–6 work and local QA report preserved)
**Design Direction:** Quiet Academic Precision (solid surfaces, `1px` borders, self-hosted IBM Plex Sans & IBM Plex Mono, zero gradients, zero backdrop blur, zero colored left-edge accent strips, zero emojis or Unicode decorative icons)

---

## 1. CR Page & Workflow Inventory

| Area | Page | Existing Data Source(s) | Existing Actions |
| --- | --- | --- | --- |
| Dashboard | `frontend/cr/dashboard.html` | `/CR/DashboardData` | View assigned section scope, upcoming/today's classes, recent notices, navigate to schedule/notices/Student workspace |
| Class notices | `frontend/cr/notices.html` | `/CR/ProfileData`, `/CR/SectionNotices`, `/Notice/Create`, `/Notice/Deactivate` | Publish section-scoped notice (`BR-08`), view published notices, deactivate own notices |
| Class schedule | `frontend/cr/schedule.html` | `/CR/SectionSchedule` | Filter represented section schedule by weekday (`Sun`–`Thu`) |
| Notifications | `frontend/cr/notifications.html` | `/CR/ProfileData`, `/Notification/List`, `/Notification/MarkAsRead`, `/Notification/MarkAllAsRead` | View section alerts, mark single/all as read, open `targetUrl` |
| Profile | `frontend/cr/profile.html` | `/CR/ProfileData`, `/CR/UpdateProfile` | View read-only represented section/record, update phone number |

---

## 2. Existing CR Permissions & Section Scope

- Primary role: `ClassRepresentative`; secondary baseline role: `Student` (verified via `/Account/CurrentUser`).
- Section scope is derived strictly server-side from `Sections.ClassRepresentativeUserId`.
- Notice creation is locked to `audienceScope: "Section"`; the CR has no Administrator or Teacher privileges.

---

## 3. Files Created & Modified

### Created
- [cr.css](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/frontend/css/cr.css) — focused Stage 7 stylesheet reusing Stage 1–6 `--cs-*` tokens and `timetable.css` (`.cs-metric-strip`).

### Modified
- [dashboard.html](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/frontend/cr/dashboard.html)
- [notices.html](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/frontend/cr/notices.html)
- [schedule.html](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/frontend/cr/schedule.html)
- [notifications.html](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/frontend/cr/notifications.html)
- [profile.html](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/frontend/cr/profile.html)
- [UI_DESIGN_SYSTEM.md](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/docs/development/UI_DESIGN_SYSTEM.md)

---

## 4. Key Improvements

- **Persistent Section-Scope Bar (`.cs-cr-scope-bar`):** Clearly displays the authenticated CR's assigned section and batch (hydrated live from `/CR/DashboardData`, zero hardcoded `QA` or `Section A`), with a restrained link to `../student/dashboard.html` preserving Student access.
- **Corrected Today's / Upcoming Classes Logic (`Asia/Dhaka`):**
  - Replaced the bug where Saturday displayed Sunday's `CCE-221` class as `"Today's classes"`.
  - When `todaySchedule` is empty and `nextTeachingDaySchedule` has entries, computes the next teaching day (`Sun`–`Thu`) in `Asia/Dhaka` and labels Metric 1 **`"Upcoming classes"`** (`Next teaching day: Sunday`), card heading **`"Upcoming classes · Section QA"`**, and subtitle **`"Next teaching day (Sunday, Dec 20, 2026) · No classes today (Saturday, Dec 19, 2026)"`**.
- **Dashboard & Coordination Pages:**
  - Replaced 4 `.summary-card` tiles and Unicode icons (`≡`, `!`, `↗`, `◉`, `✓`, `✕`, `◷`, `◇`, `📢`) with a compact `.cs-metric-strip` and crisp 16px inline SVG icons.
  - Replaced static `<header>`/`<aside>` boilerplate on `dashboard.html` and `notices.html` with `<main class="page-shell">` (Stage 2 `dashboard.js` injects the persistent sidebar/topbar).
  - Removed forbidden `border-left: 3px` on unread notifications (replaced with `.cs-cr-notif-item--unread`), hardcoded hex inline styles, and inline `opacity:0.6; text-decoration:line-through;`.
  - Styled `AutoReleased`/`Released` as informational Slate Teal (`status-badge info`).
  - Added `.cs-cr-schedule-table` overriding `.data-table`'s `min-width: 640px`, sticky last column (`border-inline-start: 0`), and `content-visibility: auto` on `tbody tr` for clean stacked mobile rows below `640px`.
  - Preserved all `data-testid` attributes (`cr-notice-form`, `cr-notice-title`, `cr-notice-body`, `cr-notice-submit`, `cr-notices-list`).

---

## 5. Verification Results

### A. Static Audits & .NET Build
- `node --check` on all `13` files in `frontend/js/`: **PASS** (`0` failures).
- CSS custom property audit across `variables.css`, `global.css`, `layout.css`, `components.css`, `timetable.css`, `student.css`, `admin.css`, and `cr.css`: **PASS** (`138` defined, `84` used, `0` undefined).
- Forbidden pattern scan on `cr.css` and all 5 `frontend/cr/*.html` files: **PASS** (`0` gradient/blur/border-left/emoji/Unicode/CDN/hardcoded-section hits; sole `"Section A"` substring match is `"Section Activity & Schedule Alerts"` in `notifications.html`).
- `dotnet build CampusSync.slnx -c Release`: **PASS** (`0` warnings, `0` errors).

### B. Real Authenticated Browser Verification (Zero Mocked Routes)
Real cookie login (`POST /Account/Login` via `/login.html`) with `qa.cr@local.campussync.test` (password loaded strictly in memory from `.NET User Secrets`):
- **Date & label verification:** Confirmed **`"Upcoming classes"`**, **`"Next teaching day: Sunday"`**, **`"Upcoming classes · Section QA"`**, and **`"Next teaching day (Sunday, Dec 20, 2026) · No classes today (Saturday, Dec 19, 2026)"`**.
- **Desktop sweep (5/5 CR pages at `1440×900`):** `0` overflow failures, `0` console errors, `0` failed requests (`>= 400`), `0` external CDN requests.
- **Six-viewport sweep (`dashboard.html`, `notices.html` across `1440×900`, `1280×800`, `1024×768`, `768×1024`, `390×844`, `360×800` + remaining 3 pages at `390×844`):** `15` checks, `0` overflow failures.
- **Safe read-only interaction:** `#cr-day-filter` on `schedule.html` verified (`Sunday` shows `CCE-221`, `Wednesday` filters it out).
- **Student capability preservation:** Verified navigating to `/student/dashboard.html` succeeded for the dual-role CR account (`studentAccessOk: true`).

### C. Section-Scope Isolation & Cross-Role Authorization Checks
- `/CR/DashboardData`: returned strictly `sectionId: 7`, `sectionName: "QA"`.
- Tampered `/CR/SectionSchedule?sectionId=1` & `/CR/SectionNotices?sectionId=1`: **0** Section A records leaked (`tamperedScheduleCount: 0`, `tamperedNoticesTitles: []`).
- Cross-role boundaries (**4/4 BLOCKED**):
  - `/admin/dashboard.html` → redirected to `/cr/dashboard.html`
  - `/teacher/dashboard.html` → redirected to `/cr/dashboard.html`
  - `/Admin/DashboardData` → blocked (status `0` opaque redirect)
  - `/Teacher/DashboardData` → blocked (status `0` opaque redirect)

### D. Screenshots Location
Genuine post-login screenshots (zero credentials): `C:\Users\tanvi\CampusSync_Stage7_Screenshots_20261219\` (`cr_dashboard_1440x900.png`, `cr_dashboard_390x844.png`, `cr_notices_1440x900.png`, `cr_schedule_1440x900.png`).

---

## 6. Known Limitations & Safety Confirmation

- **Minor backend observation (not modified):** `/CR/SectionSchedule` formats afternoon periods using 12-hour `hh:mm` (`02:15 - 02:55`, `03:00 - 03:40`) instead of 24-hour `HH:mm`. Left unchanged per Stage 7 scope boundaries.
- **Unverified write flows:** Notice publication/deactivation and profile phone update were not submitted against `CampusSyncDB` to preserve clean QA state.
- **Safety:** Stage 1–6 files and local QA accounts remain intact. No backend C#, database schema/data, API contracts, authorization rules, or non-CR pages were modified. Regenerated `bin/`/`obj/` and temporary script were cleaned up. Nothing was committed or pushed.
