# Campus Sync — Staged Redesign Implementation Plan

**Branch:** `feature/campus-sync-redesign`  
**Architecture Constraint:** Preserve vanilla HTML5, CSS3, ES2022 JavaScript, ASP.NET Core 10 LTS, EF Core 10, SQL Server, CSRF headers (`X-CSRF-TOKEN`), all existing `data-testid` locators, and the **239/239** automated test baseline. Zero framework migrations.

---

## Implementation Stages Overview

| Stage | Focus | Complexity | Dependencies |
|---|---|---|---|
| **1** | Shared Design Tokens & Self-Hosted Typography | Low | None |
| **2** | Shared Application Shell & Persistent Left Rail Navigation | Medium | Stage 1 |
| **3** | Common Reusable UI Components (No Anti-Patterns) | Medium | Stage 1–2 |
| **4** | Teacher Workspace & Weekly/Agenda Timetable | High | Stage 1–3 |
| **5** | Student Workspace & Deadlines-First Overview | Medium | Stage 1–4 (reuses Timetable) |
| **6** | Administrator Workspace & Dense CRUD Tables | Medium | Stage 1–3 |
| **7** | Class Representative (CR) Workspace | Low | Stage 1–5 (reuses Timetable) |
| **8** | Public Landing (`index.html`) & Login (`login.html`) | Low | Stage 1, 3 |
| **9** | Responsive (5-Viewport), Accessibility & Full Regression Pass | Medium | Stage 1–8 |

---

## Stage-by-Stage Plan

### Stage 1 — Shared Design Tokens & Typography
- **Files:** `frontend/css/variables.css`, `frontend/css/global.css`, `frontend/assets/fonts/` (optional local `.woff2` files for `IBM Plex Sans` & `IBM Plex Mono`).
- **Work:** Replace cool-slate + cobalt tokens with warm paper (`#F7F6F2`) + Deep Academic Forest (`#1E4D3B`) + Slate Teal (`#2B5B6C`) solid tokens; remove `@import` Google Fonts CDN; fix `:focus-visible` specificity bug (remove `:where(...)` wrapper); remove `.page-header h1::before` vertical bar and `.skeleton` gradient shimmer.
- **Acceptance Criteria:** `0` external font requests; visible `2px solid #2B5B6C` focus ring on every interactive control; computed body font matches `IBM Plex Sans` / system fallback.
- **Risk:** Low — pure CSS token update.

### Stage 2 — Shared Application Shell & Navigation
- **Files:** `frontend/css/layout.css`, `frontend/js/dashboard.js`, `frontend/js/admin.js`, shell markup in all 32 authenticated HTML pages.
- **Work:** Remove runtime jsDelivr Bootstrap 5.3.3 and Bootstrap Icons CDN injection from `dashboard.js` and `admin.js`. Replace the crammed horizontal scrolling `.top-nav` pill bar with the persistent `224px` left navigation rail on desktop (`>= 1024px`) and clean flat slide-over drawer on mobile. Replace emoji bells (`&#128276;`) and Unicode sidebar glyphs with a single inline SVG icon helper.
- **Acceptance Criteria:** Zero runtime CDN requests; zero FOUC from late Bootstrap injection; Admin's 10 links fit comfortably without horizontal scrolling; active state uses flat `--cs-brand-soft` (no left vertical bar).
- **Risk:** Medium — ensure existing JS selectors (`[data-menu-button]`, `[data-notification-count]`, `[data-user-name]`, `[data-user-avatar]`) remain intact.

### Stage 3 — Common Reusable UI Components
- **Files:** `frontend/css/components.css`.
- **Work:** Remove `backdrop-filter: blur(...)` from `.topbar` and `.modern-dialog::backdrop`; remove `.card-header h2::before` (`✦`), `.summary-card:hover` lift/rotate, `.data-table tbody tr:hover` left-edge bar, and `.app-toast` `border-left: 3px`. Introduce `4px`-radius semantic status labels pairing colour + icon + text (separating `Auto-Released` into Slate Teal info rather than red danger).
- **Acceptance Criteria:** Flat solid surfaces throughout; crisp `1px` borders; no gradients, blur, sparkles, or left-edge accent strips anywhere in CSS.
- **Risk:** Low — verify modal/popover open/close states and contrast ratios (`>= 4.5:1`).

### Stage 4 — Teacher Workspace & Timetable Component
- **Files:** `frontend/teacher/{dashboard,confirmations,reservations,schedule,courses,assignments,resources,notifications,profile}.html`, `frontend/js/teacher-workflow.js`, `frontend/js/schedule.js` (or new `timetable.js`).
- **Work:** Lead `dashboard.html` with the compact **9:00 PM Cutoff Strip** and **Tomorrow's Action List**. Implement the shared **Weekly Timetable Grid (Desktop) / Day-Agenda (Mobile)** with the 7-state visual vocabulary on `schedule.html`. Improve `reservations.html` to clearly surface conflict reasons and available slot cards/rows with one-click reservation preview. Remove hardcoded `"Golam Md. Muradul Bashir"` placeholders.
- **Acceptance Criteria:** Confirm/Decline/Reserve flows work identically against live APIs; zero horizontal overflow on `360px` mobile agenda; all 7 timetable states distinguishable without colour alone.
- **Risk:** High — preserve every `data-testid`, CSRF header, and BR-01–BR-06 workflow contract.

### Stage 5 — Student Workspace
- **Files:** `frontend/student/{dashboard,timetable,courses,assignments,resources,notices,notifications,profile}.html`, `frontend/js/student-api.js`.
- **Work:** Prioritize **Next Class** and **Upcoming Deadlines** on `dashboard.html`; reuse the Stage 4 Timetable component on `timetable.html`; streamline assignment upload/receipt layout (`multipart/form-data`). Remove hardcoded `"SAJIB AHMED"` / `"CSE 10th Batch"` text.
- **Acceptance Criteria:** Live enrollment isolation (BR-09) unchanged; multipart assignment uploads and downloads continue working.
- **Risk:** Medium — preserve file input, validation messages, and `data-testid` hooks.

### Stage 6 — Administrator Workspace
- **Files:** `frontend/admin/{dashboard,users,teachers,students,courses,rooms,schedules,reservations,notices,audit-log}.html`, `frontend/js/admin.js`, `frontend/js/admin-api.js`.
- **Work:** Group the 10 left-rail items (*Academic*, *Operations*, *People*, *System*). Refine dense CRUD tables with flat solid headers, inline search/filter toolbars, and non-blurry `<dialog>` create/edit modals. Improve `audit-log.html` readability using `IBM Plex Mono` timestamps.
- **Acceptance Criteria:** All Admin CRUD operations, master schedule conflict rejection, and audit log filtering work cleanly.
- **Risk:** Medium — high form/modal surface area; verify every dialog opens, submits, validates, and closes cleanly.

### Stage 7 — Class Representative (CR) Workspace
- **Files:** `frontend/cr/{dashboard,schedule,notices,notifications,profile}.html`, `frontend/js/cr-api.js`.
- **Work:** Add clear persistent section scope badge (`BR-08`) in topbar/header; reuse Stage 4 Timetable component on `schedule.html`; refine notice composition and history layout.
- **Acceptance Criteria:** CR remains strictly section-scoped (no section dropdown on `#cr-notice-form`); link to Student workspace remains clear.
- **Risk:** Low.

### Stage 8 — Public Landing (`index.html`) & Login (`login.html`)
- **Files:** `frontend/index.html`, `frontend/login.html`.
- **Work:** Reduce oversized hero/login H1 to `clamp(1.85rem, 3vw, 2.5rem)`; flatten `.hero-preview` (remove `rotate(1deg)` and heavy shadow) and remove hardcoded persona name/date in preview; refine split login panel using Deep Academic Forest `#1E4D3B` left column and flat solid form surface.
- **Acceptance Criteria:** Balanced above-the-fold layout at `1440×900` and `1280×800`; crisp `2px` focus ring on `login-email`, `login-password`, and `login-submit`.
- **Risk:** Low — preserve `data-testid="login-form"`, `login-email`, `login-password`, `login-submit`, and `login-error`.

### Stage 9 — Responsive, Accessibility & Full Regression Verification
- **Work:**
  1. Run `dotnet restore`, `dotnet build` (Release & Debug), and `node --check` on all `frontend/js/*.js`.
  2. Run complete automated suite (`dotnet test CampusSync.slnx -c Release`) against `CampusSyncTestDB` (target: **239/239 PASS**).
  3. Capture Playwright Chromium screenshots across all 5 viewports (`1440×900`, `1280×800`, `768×1024`, `390×844`, `360×800`) for Public + all 4 authenticated roles (with local Development demo password configured).
  4. Audit contrast (`>= 4.5:1`), `:focus-visible`, keyboard tabbing, `prefers-reduced-motion`, and `0` horizontal overflows.
- **Acceptance Criteria:** All 239 automated tests pass, zero console/page errors, zero forbidden anti-patterns remaining in CSS/HTML.
