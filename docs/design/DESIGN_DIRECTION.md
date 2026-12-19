# Campus Sync — Design Direction & Design System Blueprint

**Institution:** Patuakhali Science and Technology University (PSTU) — Faculty of Computer Science and Engineering  
**Aesthetic:** Quiet Academic Precision — flat solid surfaces, high typographic craft, crisp 1px rules, and zero decorative template clutter.

---

## 1. Design Philosophy

Campus Sync is a **daily operational scheduling instrument**, not a marketing showcase or an analytics toy. Teachers use it before 9:00 PM to confirm classes and grab released rooms; students check it between lectures for rooms and deadlines; administrators use it to keep 127+ weekly routine blocks conflict-free.

Every pixel must earn its place through:
- **Clarity at a glance** — schedule state, room, time, and next action read in under 2 seconds.
- **Architectural restraint** — flat solid paper/white surfaces separated by `1px` borders, never blurry overlays or floating card stacks.
- **Role authenticity** — each role sees what matters *first* (Teacher: countdown & unconfirmed classes; Student: next class & deadlines; Admin: structured master tables; CR: section scope & notices).

---

## 2. Explicit Anti-Patterns (Strictly Forbidden)

1. Gradient backgrounds, gradient text, gradient buttons, or gradient skeleton shimmers.
2. Glassmorphism or `backdrop-filter: blur(...)` anywhere (including topbars and modal backdrops).
3. Neon glows or heavy drop shadows.
4. Generic rows of 4 identical rounded KPI cards stamped on every page.
5. **Coloured vertical bars on the left edge** of cards, headings, table rows, toasts, or nav items.
6. Excessive `9999px` pill-shaped containers (reserve pills only for compact status counters if needed; use `4px`–`6px` radius for labels/badges).
7. Sparkles (`✦`), emoji icons (`🔔`), or mixed Unicode symbols (`◼ ◇ ⌁ ◉`).
8. Hover bounces (`translateY(-3px)`), icon rotations, or tilted preview cards (`rotate(1deg)`).
9. Oversized empty hero sections or `70px` display headings.
10. Arbitrary decorative colours or cobalt-blue monotony (`#1d4ed8`).

---

## 3. Colour System (Solid Colours Only)

Moving away from generic cool-slate + cobalt blue, Campus Sync adopts a **warm architectural paper** neutral base anchored by **Deep Academic Forest** (evoking classic university engineering journals and calm authority) with **Slate Teal** as the restrained secondary accent.

| Token | Hex | Role & Rationale | Contrast on Surface |
|---|---|---|---|
| `--cs-canvas` | `#F7F6F2` | Warm paper application background (reduces glare during evening 9 PM reviews) | — |
| `--cs-surface` | `#FFFFFF` | Primary working surface (tables, timetable cells, forms, dialogs) | — |
| `--cs-surface-subtle` | `#EFEDE7` | Recessed headers, table column headers, inactive wells | — |
| `--cs-surface-strong` | `#E5E2D9` | Active/pressed neutral fill, keyboard shortcut chips | — |
| `--cs-ink` | `#14191F` | Primary headings, body copy, timetable course codes | `17.5:1` on `#FFFFFF` |
| `--cs-ink-secondary` | `#3F4852` | Supporting text, table data cells, secondary nav items | `9.2:1` on `#FFFFFF` |
| `--cs-ink-muted` | `#5C6570` | Timestamps, metadata, placeholders | `5.8:1` on `#FFFFFF` |
| `--cs-border` | `#D7D3C8` | Primary `1px` structural hairline | — |
| `--cs-border-subtle` | `#E8E5DC` | Internal row dividers & grid lines | — |
| `--cs-brand` | `#1E4D3B` | **Deep Academic Forest** — primary buttons, active nav, key links | `9.6:1` with `#FFFFFF` text |
| `--cs-brand-hover` | `#163A2C` | Hover/active state for primary actions | `12.6:1` with `#FFFFFF` text |
| `--cs-brand-soft` | `#E6EFEA` | Active rail fill, selected timetable slot background | `8.4:1` with `#1E4D3B` text |
| `--cs-secondary` | `#2B5B6C` | **Slate Teal** — focus rings, informational highlights, secondary actions | `7.1:1` on `#FFFFFF` |
| `--cs-secondary-soft` | `#E7F0F3` | `AutoReleased` / `Available` / `Info` solid tint | `6.1:1` with `#2B5B6C` text |
| `--cs-success` | `#1D6443` | `Confirmed`, `Submitted`, `Graded` | `7.2:1` on `#E6F3EC` |
| `--cs-success-soft` | `#E6F3EC` | Solid success tint | — |
| `--cs-warning` | `#8A530D` | `Pending Confirmation`, `Due Soon`, `Extension Active` | `6.1:1` on `#FBF1DE` |
| `--cs-warning-soft` | `#FBF1DE` | Solid warning tint | — |
| `--cs-danger` | `#9E2F3B` | `Declined`, `Cancelled`, `Overdue`, destructive actions | `6.6:1` on `#FAEAEF` |
| `--cs-danger-soft` | `#FAEAEF` | Solid danger tint | — |

---

## 4. Typography System (Zero External CDN)

**Decision:** Keep **IBM Plex Sans** (UI/prose) and **IBM Plex Mono** (course codes, time slots, IDs, audit timestamps), because they are crisp, engineering-oriented, and deliberately distinct from Inter/Roboto/Poppins/DM Sans/Geist/Montserrat.
- **Self-Hosted Requirement:** Remove `@import url("https://fonts.googleapis.com/...")` from `global.css`. Bundle only the required `woff2` weights (`400`, `500`, `600`, `700` for Sans; `400`, `500` for Mono) locally under `frontend/assets/fonts/` (or fall back cleanly to `"Segoe UI", system-ui, sans-serif` / `Consolas, ui-monospace, monospace` until vendored).

| Role | Family | Size | Weight | Line Height | Tracking | Notes |
|---|---|---|---|---|---|---|
| Public Display H1 | IBM Plex Sans | `clamp(1.85rem, 3vw, 2.5rem)` | `700` | `1.15` | `-0.025em` | Replaces oversized `70.4px` hero |
| Page Title H1 | IBM Plex Sans | `1.5rem` (`24px`) | `600` | `1.25` | `-0.02em` | No left vertical bar |
| Section Heading H2 | IBM Plex Sans | `1rem` (`16px`) | `600` | `1.35` | `-0.01em` | No `✦` sparkle prefix |
| Subsection / Card H3 | IBM Plex Sans | `0.875rem` (`14px`) | `600` | `1.4` | `0` | — |
| Body Copy | IBM Plex Sans | `0.875rem` (`14px`) | `400` | `1.5` | `0` | Primary prose & forms |
| Labels & Nav Items | IBM Plex Sans | `0.8125rem` (`13px`) | `500` | `1.35` | `0` | Clean scannability |
| Table Headers | IBM Plex Sans | `0.6875rem` (`11px`) | `600` | `1.2` | `0.06em` | Uppercase, `--cs-ink-muted` |
| Table & Metric Data | IBM Plex Sans / Mono | `0.8125rem` (`13px`) | `400`/`500` | `1.4` | `0` | Always `tabular-nums` |
| Timetable Time / Code | IBM Plex Mono | `0.75rem` (`12px`) | `500` | `1.25` | `0` | `CSE-221`, `09:00–09:40` |

---

## 5. Navigation & Application Shell

- **Desktop (`>= 1024px`):** Restore a persistent **224px left navigation rail** on solid `--cs-surface` with a single `1px solid --cs-border` right divider (no dark heavy sidebar, no horizontal scrolling top pill bar).
  - Active item uses solid `--cs-brand-soft` background + `--cs-brand` text & icon + `font-weight: 600` (**no left-edge vertical bar**).
  - Top bar (`56px`, solid `--cs-surface`, `1px` bottom border, **no blur**) holds only: page breadcrumb/context, role scope indicator (e.g., `Sem 4 · Sec A`), notification bell, and profile menu.
- **Mobile (`< 1024px`):** Single compact `52px` topbar with menu toggle opening a flat slide-over navigation drawer (`background: --cs-surface`, solid opaque dark scrim `rgba(20, 25, 31, 0.45)`, **no blur**).

---

## 6. Component Principles

- **Containers:** Do not wrap every element in a card. Use open canvas layout separated by `1px` horizontal hairlines for page sections; reserve bordered `6px`-radius flat white surfaces for distinct operational panels (timetable, forms, dense tables).
- **Buttons:** `6px` radius, `36px` standard height (`40px` touch targets on mobile), solid `--cs-brand` primary, bordered `--cs-surface` secondary, solid `--cs-danger` destructive. Zero shadows, zero gradients.
- **Status Labels:** `4px` radius compact rectangle (not `9999px` pill), always combining **solid soft background + text label + small inline SVG icon**.
- **Tables:** Solid `--cs-surface-subtle` header row, `1px` bottom dividers, hover row shifts to `--cs-canvas` (no left-edge inset shadow bar), right-aligned `tabular-nums` numbers, clean action buttons without sticky drop shadows.
- **Toasts:** Flat `6px`-radius `--cs-surface` with `1px solid --cs-border` and a semantic icon + bold prefix (no `border-left: 3px`).
- **Dialogs:** Native `<dialog>` with solid opaque backdrop (`rgba(20, 25, 31, 0.45)`, no blur), crisp `8px` radius, `1px` border.
- **Empty & Loading States:** Plain inline SVG icon + concise message + primary action. Loading uses solid `--cs-surface-subtle` blocks with gentle opacity fade (`1 -> 0.55 -> 1`), **zero linear-gradient shimmers**.

---

## 7. Timetable Design Direction

The timetable is the centerpiece of Campus Sync—not a generic HTML table of rows inside cards.

- **Desktop Weekly Grid (`>= 1024px`):**
  - Columns = 5 teaching days (`Sun`–`Thu`); rows = 7 official time periods (`09:00`–`14:20`+ in `IBM Plex Mono` `tabular-nums`).
  - Cells are tight architectural grid blocks separated by `1px solid --cs-border-subtle` (not oversized floating rounded cards).
  - Each block displays strictly 3 lines: (1) `Course Code` + compact status icon, (2) `Course Title` (truncated cleanly), (3) `Room · Teacher Initials`. Clicking/pressing opens a detail popover/drawer with full metadata and role-authorized actions.
- **Mobile Day-Agenda (`< 1024px`):**
  - Compact 5-day segmented selector (`Sun | Mon | Tue | Wed | Thu`) with vertical chronological slot rows (`Time` left column in Mono, `Class & Status` right column). Zero horizontal table scrolling needed on `360px` phones.
- **7-State Accessible Visual Vocabulary (Colour + Icon + Label):**

| State | Surface | Border | Text/Icon | Icon | Meaning |
|---|---|---|---|---|---|
| **Scheduled** | `#FFFFFF` | `1px solid #D7D3C8` | `#3F4852` | Calendar dot | Regular routine class, awaiting window |
| **Pending Confirmation** | `#FBF1DE` | `1px solid #D8BA80` | `#8A530D` | Clock | Needs teacher action before 9:00 PM |
| **Confirmed** | `#E6F3EC` | `1px solid #9EC9B3` | `#1D6443` | Check | Teacher confirmed; class will proceed |
| **Declined** | `#FAEAEF` | `1px solid #DFB0B6` | `#9E2F3B` | X-circle | Teacher declined this occurrence |
| **Auto-Released** | `#E7F0F3` | `1px dashed #8BB0BD` | `#2B5B6C` | Unlock/Arrow-out | Unconfirmed at 9 PM cutoff; open slot |
| **Reserved** | `#E6EFEA` | `1px solid #8DB0A0` | `#1E4D3B` | Bookmark | Claimed via FCFS reservation |
| **Makeup Class** | `#EFECE4` | `1px solid #B6AF9D` | `#14191F` | Plus-square | Extra/makeup session booked in released slot |

---

## 8. Role-Specific UX Direction

- **Teacher:** Replace the 4-card header row with a single compact **9:00 PM Cutoff Strip** + **Tomorrow's Action List** (Confirm / Decline buttons side-by-side with clear consequence copy). Redesign `reservations.html` into a **Slot List + Instant Conflict Check Drawer** instead of 5 cramped dropdowns.
- **Student:** Top of `dashboard.html` prioritizes a **Next Class** panel (course, room, teacher, confirmation state) paired with **Upcoming Deadlines** (next 7 days, submission status). Zero vanity KPI boxes.
- **Administrator:** Lean into the persistent left rail (`10` items grouped into *Academic*, *Operations*, *People*, *System*). Keep dense `tabular-nums` CRUD tables with integrated inline search/filter bar above the table and clean slide-over create/edit dialogs.
- **Class Representative (CR):** Display a persistent subtle scope indicator (`Section A · BR-08 Scope`) in the topbar/header so CR notice permissions remain unmistakably distinct from Admin/Teacher actions.

---

## 9. Iconography & Motion

- **Iconography:** Use **one** consistent `16px`/`18px` stroke-based inline SVG icon set (e.g., locally bundled Lucide or Bootstrap Icons SVG subset). Remove all CDN icon stylesheets, emoji (`&#128276;`), and Unicode glyphs (`✦`, `◼`, `⌁`).
- **Motion:** Transitions limited to `120ms–160ms` `ease-out` on colour, border, and drawer opacity/position only. Zero bouncing, rotating, or parallax effects. Respect `@media (prefers-reduced-motion: reduce)`.
