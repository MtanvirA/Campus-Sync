# Campus Sync — Documentation Index

This directory contains the organized technical, product, operational, and verification documentation for **Campus Sync** (Patuakhali Science and Technology University — Faculty of Computer Science and Engineering).

---

## 📁 Directory Structure

### 1. Product & Governance (`product/`)
- [PILOT_REQUIREMENTS.md](product/PILOT_REQUIREMENTS.md) — Pilot readiness specification, scope boundaries, and requirements.
- [STAKEHOLDER_DECISIONS.md](product/STAKEHOLDER_DECISIONS.md) — Stakeholder analysis and institutional policy/governance decisions.
- [PRODUCT_ROADMAP.md](product/PRODUCT_ROADMAP.md) — Product experience direction and prioritized engineering roadmap.
- [FINAL_FEATURE_SET.md](product/FINAL_FEATURE_SET.md) — Frozen feature set across Administrator, Teacher, Student, and CR roles.
- [KNOWN_LIMITATIONS.md](product/KNOWN_LIMITATIONS.md) — Documented known limitations and future enhancements.

### 2. Architecture & Domain Rules (`architecture/`)
- [ARCHITECTURE.md](architecture/ARCHITECTURE.md) — Backend ASP.NET Core 10 LTS + EF Core 10 layered architecture.
- [AUTHORIZATION_MATRIX.md](architecture/AUTHORIZATION_MATRIX.md) — Role-based and relationship-based authorization matrix.
- [BUSINESS_RULE_TRACEABILITY.md](architecture/BUSINESS_RULE_TRACEABILITY.md) — Traceability mapping for Business Rules `BR-01` through `BR-15`.
- [DATABASE.md](architecture/DATABASE.md) — SQL Server 3NF schema, constraints, indexes, and integrity specifications.
- [REPORTING_CALCULATIONS.md](architecture/REPORTING_CALCULATIONS.md) — Formal formulas and data sources for reporting metrics.

### 3. Development & Setup (`development/`)
- [CONFIGURATION.md](development/CONFIGURATION.md) — Application configuration parameters for development and production.
- [DEMO_ACCOUNTS.md](development/DEMO_ACCOUNTS.md) — Local development demo account emails and safe User Secrets initialization.
- [DEMO_SCENARIOS.md](development/DEMO_SCENARIOS.md) — End-to-end demonstration walkthrough scenarios.
- [TEST_DATABASE_SETUP.md](development/TEST_DATABASE_SETUP.md) — Isolated `CampusSyncTestDB` setup and fail-fast guardrails.
- [UI_DESIGN_SYSTEM.md](development/UI_DESIGN_SYSTEM.md) — Modular CSS design tokens, typography, contrast, and responsive rules.
- [GITHUB_GUIDE.md](development/GITHUB_GUIDE.md) — Git and GitHub workflow standards.
- [PSTU_CSE_DEMO_DATA.md](development/PSTU_CSE_DEMO_DATA.md) — PSTU CSE academic identity and seed dataset reference.
- [PSTU_CSE_RESOURCES.md](development/PSTU_CSE_RESOURCES.md) — PSTU CSE classrooms and laboratory facilities reference.
- [PSTU_CSE_ROUTINE_IMPORT.md](development/PSTU_CSE_ROUTINE_IMPORT.md) — PSTU CSE baseline routine import documentation.

### 4. Operations (`operations/`)
- [DEPLOYMENT_GUIDE.md](operations/DEPLOYMENT_GUIDE.md) — Authoritative same-origin ASP.NET Core + SQL Server deployment guide.

### 5. Verification & Status Reports (`reports/`)
- [FINAL_PROJECT_STATUS.md](reports/FINAL_PROJECT_STATUS.md) — Overall project status, architecture dossier, and release readiness.
- [FUNCTIONAL_SPRINT_FINAL_REPORT.md](reports/FUNCTIONAL_SPRINT_FINAL_REPORT.md) — Consolidated functional sprint report and verification evidence.
- [REPOSITORY_CLEANUP_REPORT.md](REPOSITORY_CLEANUP_REPORT.md) — Repository cleanup, reorganization, size analysis, and GitHub synchronization report.

### 6. Product Design & UI/UX (`design/`)
- [UI_UX_AUDIT.md](design/UI_UX_AUDIT.md) — Complete 34-page route inventory, live 5-viewport audit, and anti-pattern findings.
- [DESIGN_DIRECTION.md](design/DESIGN_DIRECTION.md) — Approved visual direction, warm-paper + Deep Academic Forest palette, typography, and 7-state timetable system.
- [REDESIGN_IMPLEMENTATION_PLAN.md](design/REDESIGN_IMPLEMENTATION_PLAN.md) — 9-stage redesign implementation roadmap preserving vanilla HTML/CSS/JS and 239/239 tests.

### 7. Archive (`archive/`)
- [RESTORATION_AUDIT.md](archive/RESTORATION_AUDIT.md) — Historical forensic restoration audit.
- [VIVA_DEMO_FLOW.md](archive/VIVA_DEMO_FLOW.md) — Academic viva demonstration script.
- [VIVA_DEMO_RUNBOOK.md](archive/VIVA_DEMO_RUNBOOK.md) — Academic viva runbook and defense guide.
- [VIVA_TECHNICAL_POINTS.md](archive/VIVA_TECHNICAL_POINTS.md) — Architectural and technical defense talking points.
