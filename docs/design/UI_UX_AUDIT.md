# Campus Sync — Comprehensive UI/UX Audit

**Audit Date:** 2026-12-19  
**Branch:** `feature/campus-sync-redesign` (branched cleanly from `main` at `aaa8504`)  
**Scope:** Read-only visual, interaction, responsive, accessibility, and anti-pattern audit of the PSTU CSE Campus Sync frontend (`34` HTML pages across Public, Administrator, Teacher, Student, and CR portals, plus `4` shared CSS files and Razor views).  
**Environment Constraint:** Local demo passwords were not configured in `.NET User Secrets` or `CAMPUSSYNC_DEMO_PASSWORD` during this session. Therefore:
- **Live Browser Verified (5 Viewports, 10 Screenshots):** `frontend/index.html`, `frontend/login.html`, plus unauthenticated redirect verification for `/admin/dashboard.html`, `/teacher/dashboard.html`, `/student/dashboard.html`, and `/cr/dashboard.html`.
- **Statically Audited (Source HTML/CSS/JS):** All 32 authenticated `frontend/` pages, shared CSS (`variables.css`, `global.css`, `layout.css`, `components.css`), `dashboard.js`, `admin.js`, and Razor view layout (`_Layout.cshtml`).

---

## 1. Complete Route & Page Inventory

### 1.1 Public Pages (`2` pages)
| Route | File | Status |
|---|---|---|
| `/index.html` (`/` redirects here) | `frontend/index.html` | Live-verified (5 viewports) |
| `/login.html` | `frontend/login.html` | Live-verified (5 viewports) |

### 1.2 Administrator Portal (`10` pages)
| Route | File | Purpose |
|---|---|---|
| `/admin/dashboard.html` | `frontend/admin/dashboard.html` | Department overview, KPIs, quick operations |
| `/admin/users.html` | `frontend/admin/users.html` | User and role management |
| `/admin/teachers.html` | `frontend/admin/teachers.html` | Faculty records and assignments |
| `/admin/students.html` | `frontend/admin/students.html` | Student cohort and section records |
| `/admin/courses.html` | `frontend/admin/courses.html` | Course catalog and offerings |
| `/admin/rooms.html` | `frontend/admin/rooms.html` | Classrooms and laboratories inventory |
| `/admin/schedules.html` | `frontend/admin/schedules.html` | Master routine scheduling |
| `/admin/reservations.html` | `frontend/admin/reservations.html` | Released-slot reservation audit/oversight |
| `/admin/notices.html` | `frontend/admin/notices.html` | Department-wide notice publication |
| `/admin/audit-log.html` | `frontend/admin/audit-log.html` | Immutable BR-15 audit trail viewer |

### 1.3 Teacher Portal (`9` pages)
| Route | File | Purpose |
|---|---|---|
| `/teacher/dashboard.html` | `frontend/teacher/dashboard.html` | Faculty overview, tomorrow's classes, 9 PM countdown |
| `/teacher/confirmations.html` | `frontend/teacher/confirmations.html` | Daily next-day class confirm/decline workflow (BR-01) |
| `/teacher/reservations.html` | `frontend/teacher/reservations.html` | Released slot discovery & FCFS reservation builder |
| `/teacher/schedule.html` | `frontend/teacher/schedule.html` | Personal weekly timetable |
| `/teacher/courses.html` | `frontend/teacher/courses.html` | Assigned course workspaces & discussions |
| `/teacher/assignments.html` | `frontend/teacher/assignments.html` | Assignment creation, submissions, grading & extensions |
| `/teacher/resources.html` | `frontend/teacher/resources.html` | Course material upload and management |
| `/teacher/notifications.html` | `frontend/teacher/notifications.html` | In-app notification center (30s polling) |
| `/teacher/profile.html` | `frontend/teacher/profile.html` | Faculty profile details |

### 1.4 Student Portal (`8` pages)
| Route | File | Purpose |
|---|---|---|
| `/student/dashboard.html` | `frontend/student/dashboard.html` | Student overview & immediate academic summary |
| `/student/timetable.html` | `frontend/student/timetable.html` | Enrolled section timetable with live confirmations |
| `/student/courses.html` | `frontend/student/courses.html` | Enrolled courses & discussions |
| `/student/assignments.html` | `frontend/student/assignments.html` | Deadlines, multipart submissions & receipts |
| `/student/resources.html` | `frontend/student/resources.html` | Downloadable course materials |
| `/student/notices.html` | `frontend/student/notices.html` | Department & section announcements |
| `/student/notifications.html` | `frontend/student/notifications.html` | In-app notification center |
| `/student/profile.html` | `frontend/student/profile.html` | Student profile details |

### 1.5 Class Representative (CR) Portal (`5` pages)
| Route | File | Purpose |
|---|---|---|
| `/cr/dashboard.html` | `frontend/cr/dashboard.html` | Section coordination overview |
| `/cr/schedule.html` | `frontend/cr/schedule.html` | Represented section timetable |
| `/cr/notices.html` | `frontend/cr/notices.html` | Section-scoped notice publishing & history (BR-08) |
| `/cr/notifications.html` | `frontend/cr/notifications.html` | Section schedule alerts & notifications |
| `/cr/profile.html` | `frontend/cr/profile.html` | CR profile & section details |

### 1.6 Secondary Server-Rendered Views (`backend/CampusSync.Web/Views/`)
MVC Razor views exist for `Account/` (`Login`, `AccessDenied`), `Admin/` (CRUD pages matching API endpoints), `Teacher/`, `Student/`, `CR/`, `Home/`, and `Shared/` (`_Layout.cshtml`, `_AdminNav.cshtml`). These use local `wwwroot/lib/bootstrap` and `wwwroot/lib/jquery`.

---

## 2. Screenshot Inventory & Live Telemetry

Stored externally at: `C:\Users\tanvi\CampusSync_UI_Audit_Screenshots_20261219\`  
Captured with headless Chromium (`chromium-1208`) at `2026-12-19T07:19:56Z`.

| Page | Viewport | Screenshot File | Overflow X | H1 Size | Console/Page Errors | `:focus-visible` (`login-submit`) |
|---|---|---|---|---|---|---|
| `/index.html` | `1440×900` | `public-index_desktop-1440.png` | No | `70.4px` | `0 / 0` | N/A |
| `/index.html` | `1280×800` | `public-index_desktop-1280.png` | No | `64.0px` | `0 / 0` | N/A |
| `/index.html` | `768×1024` | `public-index_tablet-768.png` | No | `44.8px` | `0 / 0` | N/A |
| `/index.html` | `390×844` | `public-index_mobile-390.png` | No | `44.8px` | `0 / 0` | N/A |
| `/index.html` | `360×800` | `public-index_mobile-360.png` | No | `44.8px` | `0 / 0` | N/A |
| `/login.html` | `1440×900` | `public-login_desktop-1440.png` | No | `57.6px` | `0 / 0` | **`0px`** (broken) |
| `/login.html` | `1280×800` | `public-login_desktop-1280.png` | No | `51.2px` | `0 / 0` | `1px` white (weak) |
| `/login.html` | `768×1024` | `public-login_tablet-768.png` | No | `38.4px` | `0 / 0` | **`0px`** (broken) |
| `/login.html` | `390×844` | `public-login_mobile-390.png` | No | `38.4px` | `0 / 0` | **`0px`** (broken) |
| `/login.html` | `360×800` | `public-login_mobile-360.png` | No | `38.4px` | `0 / 0` | **`0px`** (broken) |

**Unauthenticated Redirect Verification:** `/admin/dashboard.html`, `/teacher/dashboard.html`, `/student/dashboard.html`, and `/cr/dashboard.html` all redirected cleanly to `http://localhost:5200/login.html`.

*Honest Verification Note:* Authenticated in-browser screenshots were **not** captured in this session because no local demo password is configured in `dotnet user-secrets` or `CAMPUSSYNC_DEMO_PASSWORD`. Authenticated page findings below are grounded in static source inspection of the HTML, CSS, and JS files.

---

## 3. Current Visual Problems & Anti-Pattern Audit

| # | Severity | Pattern / Bug | Exact Location | Why It Conflicts With Our Design Direction |
|---|---|---|---|---|
| 1 | **Critical** | **External runtime CDN injection (FOUC + offline failure)** | `frontend/css/global.css:1` (Google Fonts), `frontend/js/dashboard.js:137,144` (jsDelivr Bootstrap 5.3.3 + Icons), `frontend/js/admin.js:1586` (jsDelivr Bootstrap Icons) | Violates self-hosted font/asset rule; causes late Bootstrap CSS cascade clashes and flashes of unstyled layout. |
| 2 | **Critical** | **Zero-specificity `:focus-visible` outline bug** | `frontend/css/global.css:23` (`:where(...):focus-visible`), confirmed live as `outlineWidth: 0px` on `login-submit` | Keyboard users cannot see focus rings on primary buttons across desktop, tablet, and mobile. |
| 3 | **High** | **Decorative coloured left-edge vertical bars** | `global.css:29-30` (`.page-header h1::before`), `components.css:37` (`.data-table tbody tr:hover` `inset 3px 0 0`), `components.css:63-64` (`.app-toast` `border-left: 3px solid`) | Explicitly forbidden pattern; creates visual noise instead of typographic/surface hierarchy. |
| 4 | **High** | **Glassmorphism / blur & translucent chrome** | `layout.css:4` (`.topbar` `backdrop-filter: blur(12px)`), `layout.css:9` (`.top-nav .sidebar-link:hover` `blur(12px)`), `components.css:90` (`.modern-dialog::backdrop` `blur(4px)`) | Explicitly forbidden; adds rendering overhead and generic template feel. |
| 5 | **High** | **Arbitrary AI-template sparkle & bounce animations** | `components.css:25-26` (`.card-header h2::before` `content: "✦"` rotating `12deg` on hover), `components.css:11,17` (`.summary-card:hover` `translateY(-3px)`, icon `rotate(-4deg) scale(1.05)`), `global.css:52` (`.hero-preview` `rotate(1deg)`) | Distracts from dense academic scheduling tasks; reads as generic AI-generated template chrome. |
| 6 | **High** | **Emoji & mismatched Unicode icons** | All role HTML pages: bell uses `&#128276;` (🔔), sidebar links mix `◼ ✓ ◇ ≡ ▦ ! □ ⌁ ◉ ○ ↗`, `.summary-icon` uses `✦` | Inconsistent cross-OS rendering and unprofessional visual language. |
| 7 | **Medium** | **Linear gradient skeleton shimmer** | `global.css:34` (`.skeleton` `linear-gradient(90deg, ...)`) | Violates flat solid-surface direction; use subtle solid opacity pulse instead. |
| 8 | **Medium** | **Oversized hero & login headings** | `global.css:44` (`70.4px` at `1440px`), `global.css:91` (`57.6px` at `1440px`) | Wastes above-the-fold space and feels disproportionate to a utility scheduling platform. |
| 9 | **Medium** | **Generic card-row monotony & excessive pills** | `.summary-grid` of 4 identical cards on nearly every portal page; `.status-badge` & `.badge` & `.notification-count` all use `border-radius: 999px` | Reduces information density and creates repetitive AI-dashboard silhouettes. |
| 10 | **Medium** | **Semantic status colour mismatch** | `components.css:43` groups `.released` with `.danger`/`.declined`/`.cancelled`/`.overdue` (red) | A **released** slot is an *open opportunity* for makeup classes, not an error/failure state. |
| 11 | **Medium** | **Generic cobalt accent & mismatched blues** | `variables.css:22` (`#1d4ed8`), `components.css:8` (`#c4d9f4`), `global.css:86` (`#17263b`) | Monotonous default blue palette lacking distinct PSTU academic identity. |
| 12 | **Medium** | **Hardcoded static persona data before JS hydration** | `index.html:28-29` (`Prof. Muradul Bashir`, `30 September 2026`), `teacher/dashboard.html:25,53`, `student/timetable.html:25,55` (`SAJIB AHMED`, `CSE 10th Batch`) | Shows wrong user name/date briefly on load before API hydration completes. |
| 13 | **Medium** | **Dead/hidden desktop sidebar + crammed horizontal nav** | `layout.css:6,22` (`.sidebar { display: none; }` on desktop; JS moves links into horizontal scrolling `.top-nav`) | Admin has 10 links crammed into a single scrolling pill bar at the top, hurting discoverability. |

---

## 4. Role-Specific Findings

- **Administrator (`10` pages):** Complex CRUD workflows (users, teachers, students, courses, rooms, schedules, reservations, notices, audit logs) suffer most from the hidden desktop sidebar and horizontal scrolling top-nav bar. Tables rely on `min-width: 640px` horizontal scrolling with sticky right-side shadow columns (`components.css:34`).
- **Teacher (`9` pages):** The core 9:00 PM confirmation workflow (`confirmations.html`) and FCFS reservation builder (`reservations.html`) are buried beneath 4 uniform summary cards and repetitive banners. `reservations.html` uses a 5-column horizontal select row (`components.css:84`) that feels cramped below `1100px`.
- **Student (`8` pages):** `dashboard.html` and `timetable.html` lead with 4 generic KPI boxes instead of surfacing **Next Class**, **Room/Teacher**, and **Upcoming Deadlines** immediately. `timetable.html` lacks a clear visual distinction between regular confirmed classes, released slots, and makeup reservations.
- **Class Representative (`5` pages):** Cleanly scoped to `schedule.html`, `notices.html`, and `notifications.html` with a link to `../student/dashboard.html`, but visually indistinguishable in shell/chrome from the Student and Teacher views—CR section scope (BR-08) deserves a clear, persistent scope indicator rather than buried helper text.

---

## 5. Interaction, Responsive & Accessibility Findings

- **Interaction:** Confirmation/decline consequences are explained in banner text rather than concise inline state previews. Loading states use `.skeleton` gradients or plain `"Loading..."` strings. Hover effects lift cards (`translateY(-3px)`) and rotate icons, which adds unnecessary jitter.
- **Responsive:** Public pages showed `0` horizontal overflow across all 5 viewports (`1440` through `360px`). In authenticated pages, `layout.css:60-65` forces `.top-nav` onto a second wrapped scrolling row below `700px`, consuming vertical viewport height on mobile (`360×800`).
- **Accessibility:**
  - `:focus-visible` outline width measured `0px` on `login-submit` at `1440`, `768`, `390`, and `360px`.
  - Status badges rely on soft pastel backgrounds with small `10px` text (`components.css:40`), below ideal readability for timetable scanning.
  - Several HTML sidebar icons use raw Unicode symbols without `aria-hidden="true"`.

---

## 6. Prioritized Recommendations

1. **P0 — Self-Host Fonts & Icons, Remove Runtime Bootstrap CDN Injection:** Bundle `IBM Plex Sans` + `IBM Plex Mono` locally (or rely on clean local stack until `.woff2` files are vendored) and remove runtime jsDelivr Bootstrap/Icons injection from `dashboard.js` and `admin.js`.
2. **P0 — Fix `:focus-visible` Specificity & Remove Forbidden Visual Chrome:** Give `:focus-visible` higher specificity than component styles; eliminate all `backdrop-filter`, left-edge vertical bars, `✦` sparkles, hover rotations/bounces, and linear-gradient skeletons.
3. **P1 — Restore Persistent Desktop Sidebar Navigation:** Move Admin (10 links), Teacher (9), Student (8), and CR (5) out of the scrolling top pill bar into a clean, flat left navigation rail on desktop (`>= 1024px`) with a single slide-over drawer on mobile.
4. **P1 — Redesign Timetable Experience & 7-State Vocabulary:** Implement a dense, scannable weekly timetable grid on desktop that transforms into a day-agenda list on mobile, separating `Released` (open/neutral-info) from `Declined/Cancelled` (danger).
5. **P2 — Remove Hardcoded Persona Text & Tighten Typographic Scale:** Replace hardcoded names/dates with neutral placeholders until hydrated; cap public hero H1 around `2.25rem–2.75rem`.
