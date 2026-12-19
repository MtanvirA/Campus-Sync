# Campus Sync — UI Design System (Quiet Academic Precision)

**Implementation Status:** **Stages 1–4 Implemented** (`frontend/css/{variables,global,layout,components,timetable}.css`, `frontend/js/{dashboard,admin,teacher-workflow}.js`, `frontend/teacher/{dashboard,confirmations,schedule,reservations}.html`, `frontend/assets/fonts/`). Stages 5–8 (Student, Admin, CR, Public/Login refinements) are planned in [REDESIGN_IMPLEMENTATION_PLAN.md](../design/REDESIGN_IMPLEMENTATION_PLAN.md).

---

## 1. Colour System (`frontend/css/variables.css` — Implemented)

Solid colours only — zero gradients, zero glassmorphism, zero cobalt-blue defaults.

- **Neutral Surfaces (Warm Architectural Paper):**
  - `--cs-canvas`: `#F7F6F2` (primary application background)
  - `--cs-surface`: `#FFFFFF` (working surfaces, forms, tables, dialogs)
  - `--cs-surface-subtle`: `#EFEDE7` (recessed headers, inactive wells)
  - `--cs-surface-strong`: `#E5E2D9` (pressed/active neutral fills)
- **Typography & Ink:**
  - `--cs-ink`: `#14191F` (primary text & headings)
  - `--cs-ink-secondary`: `#3F4852` (table cells & supporting copy)
  - `--cs-ink-muted`: `#5C6570` (metadata & timestamps)
  - `--cs-ink-on-brand`: `#FFFFFF`
- **Structural Borders:**
  - `--cs-border`: `#D7D3C8`, `--cs-border-subtle`: `#E8E5DC`, `--cs-border-strong`: `#BCB7A9`
- **Brand & Accent:**
  - `--cs-brand`: `#1E4D3B` (**Deep Academic Forest**, hover `#163A2C`, soft `#E6EFEA`)
  - `--cs-secondary`: `#2B5B6C` (**Slate Teal**, hover `#214856`, soft `#E7F0F3`)
  - `--cs-focus-ring`: `#2B5B6C`
- **Semantic Status Tokens:**
  - Success: `--cs-success: #1D6443` / `--cs-success-soft: #E6F3EC`
  - Warning: `--cs-warning: #8A530D` / `--cs-warning-soft: #FBF1DE`
  - Danger: `--cs-danger: #9E2F3B` / `--cs-danger-soft: #FAEAEF`
  - Info: `--cs-info: #2B5B6C` / `--cs-info-soft: #E7F0F3`
- **7-State Timetable Tokens:** `--cs-slot-{scheduled,pending,confirmed,declined,released,reserved,makeup}-{bg,border,ink}` defined and ready for Stage 4.
- **Legacy Compatibility:** All 33 existing `--color-*`, `--space-*`, `--radius-*`, `--shadow-*`, `--font-*`, `--type-*`, and `--transition-*` custom properties are aliased to `--cs-*` so existing `layout.css` and `components.css` rules continue to render without undefined variables.

---

## 2. Self-Hosted Typography (`frontend/assets/fonts/` — Implemented)

- **Source & Licence:** Official `IBM/plex` GitHub repository — **SIL Open Font License 1.1** (`frontend/assets/fonts/LICENSE.txt`).
- **Fonts Bundled (WOFF2, `font-display: swap`, zero external CDN):**
  - `IBM Plex Sans`: `400`, `500`, `600`, `700`
  - `IBM Plex Mono`: `400`, `500`
- **Fallbacks:** `"IBM Plex Sans", "Segoe UI", -apple-system, BlinkMacSystemFont, sans-serif` and `"IBM Plex Mono", Consolas, ui-monospace, monospace`.
- **Implemented Scale (`frontend/css/global.css`):**
  - Public Display H1: `clamp(1.85rem, 3vw, 2.5rem)` (`line-height: 1.15`)
  - Auth Aside H1: `clamp(1.85rem, 3vw, 2.35rem)`
  - Page H1: `1.5rem` (`24px`), Section H2: `1rem` (`16px`), H3: `0.875rem` (`14px`), Body: `0.875rem` (`14px`)
  - Tabular numerals (`font-variant-numeric: tabular-nums`) on `.data-table`, `.summary-value`, `.preview-stats strong`, `.preview-time`, `.schedule-time`, `.course-code`.

---

## 3. Accessibility & Stage 1 Cleanup (Implemented)

- **Keyboard Focus Fixed:** Replaced zero-specificity `:where(...):focus-visible` with explicit selectors rendering `outline: 2px solid var(--cs-focus-ring); outline-offset: 2px;`.
- **Global Anti-Patterns Removed (`global.css`):** Removed Google Fonts `@import`, `.page-header h1::before` vertical left bar, `.hero-preview` `rotate(1deg)` + heavy shadow, and `.skeleton` linear-gradient shimmer (replaced with solid opacity fade obeying `prefers-reduced-motion`).
- **Flat Crisp Radii:** `--cs-radius-sm: 4px`, `--cs-radius-control: 6px`, `--cs-radius-card: 6px`, `--cs-radius-modal: 8px`.

---

## 4. Shared Application Shell & Navigation (Stage 2 — Implemented)

- **Desktop (`>= 1024px`):** Persistent `224px` left navigation rail (`#campus-sidebar`, solid `--cs-surface`, `1px solid --cs-border` right border), `52px` solid topbar offset by `224px`, and main content never covered by the rail.
  - Role-grouped links (`getNavigationGroups` in `frontend/js/dashboard.js`): Admin (4 groups, 10 links), Teacher (3 groups, 9 links), Student (3 groups, 8 links), CR (2 groups, 6 links + persistent `Section-scoped · BR-08` scope indicator).
  - Active item: `--cs-brand-soft` background, `--cs-brand` ink, `font-weight: 600`, `aria-current="page"` (no left-edge vertical bar).
- **Tablet & Mobile (`< 1024px`):** Compact `52px` solid topbar with `[data-menu-button]` (`aria-expanded`, `aria-controls="campus-sidebar"`) opening an off-canvas slide-over drawer (`z-index: 120`) over a solid opaque scrim (`rgba(20, 25, 31, 0.45)`, no blur). Supports close button, scrim click, `Escape`, focus-in/focus-return, `inert` background, and scroll lock (`body.nav-drawer-open`).
- **Zero External CDNs:** Runtime jsDelivr Bootstrap 5.3.3 & Bootstrap Icons 1.11.3 injection removed from `dashboard.js` and `admin.js`; replaced with local 16px inline SVG icons and a minimal `.spinner-border` rule.

---

## 5. Shared UI Components (Stage 3 — Implemented)

- **Buttons (`.button`, `.primary-button`, `.secondary-button`, `.button-danger`):** `36px` min-height, `6px` radius, solid semantic fills, zero shadows, `120ms ease-out` color/border transitions only.
- **Forms (`label`, `input`, `select`, `textarea`, `.stack-form`):** `36px` min-height, crisp `1px solid --cs-border`, `--cs-focus-ring` focus, explicit `:disabled` / `[readonly]` states.
- **Cards & Surfaces (`.summary-card`, `.dashboard-card`):** Flat solid `--cs-surface`, `1px solid --cs-border`, `6px` radius, `box-shadow: none`, zero hover bounce/rotation, zero `✦` sparkles.
- **Tables (`.table-wrap`, `.data-table`):** `--cs-surface-subtle` uppercase headers, `1px` dividers, `--cs-canvas` hover row (no left-edge inset shadow bar), `tabular-nums`, keyboard-focusable `.table-wrap`.
- **Status Labels (`.status-badge`):** Compact `4px`-radius rectangles (no `999px` pills). `.released` and `.available` are styled as Slate Teal **informational** slots (`--cs-info` / `--cs-info-soft`), distinct from `.declined`/`.cancelled`/`.overdue` red danger.
- **Toasts & Banners (`.app-toast`, `.deadline-banner`):** Full `1px` semantic borders (no `border-left: 3px`) with semantic soft surfaces.
- **Dialogs & Popovers (`.modern-dialog`, `.notification-popover`):** Solid opaque backdrop (`rgba(20, 25, 31, 0.45)` — zero blur), `8px` radius, `1px solid --cs-border`.

---

## 6. Academic Timetable & Metric Strip (Stage 4 — Implemented)

- **Compact Metric Strip (`.cs-metric-strip`):** Single flat 4-column surface with `1px` internal dividers and `tabular-nums` (replaces repetitive 4-card KPI rows; stacks to 2×2 at `<= 768px` and 1 column at `<= 420px`).
- **7-State Timetable Vocabulary (`frontend/css/timetable.css`):** Solid surface tint + `1px` border (`1px dashed` for `Auto-Released`) + inline `12px` SVG icon + text label: `Scheduled`, `Pending`, `Confirmed`, `Declined`, `Auto-Released`, `Reserved`, `Makeup Class`.
- **Responsive Transformation:** Desktop (`>= 1024px`) renders the 5-day × period Weekly Grid (with `Table list` toggle); Tablet/Mobile (`< 1024px`) transforms into a `Sun`–`Thu` Day-Agenda list with zero horizontal overflow.

---

## 7. Remaining Stages

## Stage 5: Student Workspace (`frontend/css/student.css`)

- **Stylesheet:** `frontend/css/student.css` (reuses Stage 1–4 `--cs-*` tokens and `timetable.css`; zero gradients, blur, left-edge bars, or emojis).
- **Dashboard hierarchy:** `.cs-next-class-panel` (priority focal card with mono course code, time, room, teacher, status badge, and empty state), `.cs-metric-strip`, and `.cs-student-two-col` (Today's classes + Upcoming assignments + Recent notices).
- **Responsive table override:** `.cs-today-table` disables `.data-table`'s `min-width: 640px`, sticky last column (`border-inline-start: 0`), and `content-visibility: auto` on `tbody tr`, stacking rows cleanly below `640px`.
- **Shared flat list & feedback primitives:** `.cs-notice-item`, `.cs-resource-item`, `.cs-notif-item` (`.cs-notif-item--unread`), `.cs-discussion-reply`, `.cs-inline-alert--*`, `.cs-readonly-input`, `.cs-student-dialog`, `.cs-makeup-item`, and `.cs-cr-link-banner`.
## Stage 6: Administrator Workspace (`frontend/css/admin.css`)

- **Stylesheet:** `frontend/css/admin.css` (reuses Stage 1–5 `--cs-*` tokens and `timetable.css`; zero gradients, blur, left-edge bars, or emojis).
- **Dashboard hierarchy:** `Asia/Dhaka`-aware greeting (`Intl.DateTimeFormat`), compact `.cs-metric-strip` preserving `#kpi-*` IDs, conditional `.cs-admin-ops-strip`, `.cs-admin-two-col`, `.cs-admin-today-table` (mobile-safe stacked rows), and inline SVG icons in Recent Audit Activity.
- **Management views:** Standardized `.cs-admin-toolbar` / `.cs-admin-search`, semantic `.cs-role-chip--*` audit badges, `.cs-admin-alert--danger` modal error banners, and dynamic count subtitles/badges (`data-admin-users-subtitle`, `data-admin-count-badge`).
## Stage 7: Class Representative Workspace (`frontend/css/cr.css`)

- **Stylesheet:** `frontend/css/cr.css` (reuses Stage 1–6 `--cs-*` tokens and `timetable.css`; zero gradients, blur, left-edge bars, or emojis).
- **Section scope & date labeling:** Persistent `.cs-cr-scope-bar` displaying server-assigned section and linking to Student workspace; `Asia/Dhaka` today vs upcoming teaching-day labels in `cr/dashboard.html`.
- **Responsive & feedback patterns:** `.cs-cr-two-col`, `.cs-cr-schedule-table` (mobile-safe stacked rows overriding `content-visibility: auto`), `.cs-cr-notice-item`, `.cs-cr-notif-item--unread`, `.cs-cr-alert--*`, and `.cs-cr-readonly`.
## Stage 8: Public Landing Page & Login (`frontend/css/public.css`)

- **Stylesheet:** `frontend/css/public.css` (reuses Stage 1–7 `--cs-*` tokens and `timetable.css`; zero gradients, blur, left-edge bars, emojis, or external CDNs).
- **Landing page (`index.html`):** Sticky header, asymmetric hero with synthetic **Illustrative preview** using `--cs-slot-*` states, `2×2` bordered capabilities grid, `01`–`04` workflow steps, 4-role breakdown, and neutral footer.
- **Login (`login.html`):** Split desktop layout collapsing to compact mobile top bar, accessible `#pw-visibility-toggle` (`.cs-pw-wrap`, `aria-pressed`), and neutral `.cs-auth-note`. Preserves all `data-testid`s, CSRF handling, and `/Account/LoginApi`.
