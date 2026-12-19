# Campus Sync — UI Design System

This document defines the restrained, academic design system for **Campus Sync** (PSTU CSE). It preserves the existing vanilla HTML/CSS/JavaScript architecture and modular stylesheets (`variables.css`, `global.css`, `layout.css`, `components.css`) with zero external UI frameworks.

---

## 1. Color Tokens (`frontend/css/variables.css`)
- **Neutral Foundation:**
  - `--color-background`: `#f5f7fb` (calm cool-slate canvas)
  - `--color-surface`: `#ffffff` (elevated cards, tables, modals)
  - `--color-bg-secondary`: `#f1f5f9` (subtle headers and inset wells)
  - `--color-border`: `#e1e7ef`, `--color-border-light`: `#edf2f7`
- **Typography & Ink:**
  - `--color-text`: `#0f172a` (primary headings & body)
  - `--color-text-secondary`: `#475569` (supporting descriptions & table cells)
  - `--color-text-muted`: `#64748b` (metadata & timestamps)
- **Primary & Academic Accents:**
  - `--color-primary`: `#0f172a` (authoritative ink for primary actions & active navigation)
  - `--color-accent`: `#1d4ed8` (restrained academic blue for links and focus indicators)
  - `--color-focus`: `rgba(29, 78, 216, 0.35)`
- **Semantic Status (Never Color-Only — Always Paired with Text Labels):**
  - Success (`Confirmed`, `Submitted`, `Graded`): `--color-success: #2d8a61` on `--color-success-soft: #e8f5ee`
  - Warning (`Pending`, `Due soon`, `Extension Active`): `--color-warning: #a46b18` on `--color-warning-soft: #fff4dd`
  - Danger (`Declined`, `Overdue`, `Closed`): `--color-danger: #b34b58` on `--color-danger-soft: #fcebed`
  - Info (`AutoReleased`, `Available`): `--color-info: #39779a` on `--color-info-soft: #e8f3f8`

---

## 2. Typography & Spacing Scale
- **Fonts:** `IBM Plex Sans` (`--font-body`, `--font-brand`) with system sans-serif fallback; `IBM Plex Mono` (`--font-mono`) for code/identifiers; `font-variant-numeric: tabular-nums` for timetable times and KPI counters.
- **Type Scale:** `--type-xs` (`0.75rem`) through `--type-xl` (`1.953rem`).
- **Spacing Scale:** `--space-1` (`4px`) to `--space-8` (`32px`) for consistent card padding, form gaps, and section rhythm.
- **Radii & Elevation:** `--radius-sm` (`4px`), `--radius-control` (`7px`), `--radius-card` (`10px`), `--radius-modal` (`12px`), `--radius-pill` (`9999px`) with subtle neutral shadows (`--shadow-sm`, `--shadow-card`, `--shadow-modal`).

---

## 3. Responsive Breakpoints & Interaction Rules
- **Breakpoints:**
  - Mobile: `<= 600px` (tested at `390×844`) — stacked page headers, wrapped deadline banners, controlled horizontal `.table-wrap` scroll, compact topbar with horizontal pill-nav scroll.
  - Tablet: `<= 900px` — 2-column summary grids, single-column dashboard grids.
  - Desktop: `>= 1200px` (tested at `1440×900`) — multi-column summary/dashboard grids, sticky table action columns.
- **Accessibility & Motion:**
  - Visible `:focus-visible` outlines (`2px solid var(--color-accent)`), keyboard-focusable `.table-wrap` (`tabindex="0"`), `<dialog>` clamped to `calc(100vw - 24px)` and `calc(100dvh - 32px)`.
  - `@media (prefers-reduced-motion: reduce)` disables non-essential transitions and animations.
