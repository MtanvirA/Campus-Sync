# Campus Sync

### Academic Scheduling & Coordination Platform
**Patuakhali Science and Technology University (PSTU) — Faculty of Computer Science and Engineering**

Campus Sync is a full-stack academic scheduling and coordination platform designed for university departments. It brings together **Administrators**, **Teachers**, **Students**, and **Class Representatives (CRs)** into a single authoritative system for master timetables, next-day class confirmations, released-slot inventories, first-come-first-served (FCFS) room reservations, course workspaces, assignments, notices, and notifications.

---

## 1. Main Features

- **Dynamic Schedule Confirmation (BR-01, BR-02):** Teachers confirm or decline next teaching-day classes before the daily 9:00 PM (`Asia/Dhaka`) cutoff; unconfirmed classes are automatically released by `ScheduleCutoffBackgroundService`.
- **Released Slot Inventory & FCFS Room Reservation (BR-03–BR-06):** Declined and auto-released slots enter an open inventory for atomic SQL Server FCFS reservation with server-side teacher and room conflict detection.
- **Role-Based Academic Operations (BR-07–BR-09, BR-14):** Admin master management (semesters, courses, sections, rooms, routines), teacher course workspaces, student enrollment isolation, and section-scoped CR notices.
- **Assignments, Submissions & Discussions (BR-11–BR-13):** Multipart file uploads (`App_Data/Submissions`) with extension, 15 MB size, and magic-byte validation, deadline/extension enforcement, grading, and offering-scoped discussion forums.
- **Event Notifications & Audit Trail (BR-10, BR-15):** User-scoped in-app notifications with 30-second visibility-aware polling and immutable `AuditLogs` records for critical mutations.

---

## 2. User Roles

| Role | Key Capabilities |
| :--- | :--- |
| **Administrator** | Manage academic master data (departments, semesters, courses, sections, rooms/labs, schedules), faculty/student directory, reservations, department notices, and audit logs. |
| **Teacher** | Confirm or decline upcoming classes before 9:00 PM, reserve released slots for extra/makeup classes, upload course resources, create assignments, grade submissions, and grant extensions. |
| **Student** | View personalized section timetables with live confirmation/cancellation badges, access enrolled course resources and discussions, submit assignments, and receive notifications. |
| **Class Representative (CR)** | View section timetables, coordinate class updates, publish section-scoped announcements (BR-08), and manage profile details. |

---

## 3. Technology Stack

- **Backend Runtime:** .NET 10.0 LTS / ASP.NET Core MVC & Web API (`net10.0`)
- **Data Access & ORM:** Entity Framework Core 10 (`10.0.16`) with Microsoft SQL Server
- **Security & Identity:** ASP.NET Core Identity (PBKDF2), `HttpOnly` cookie sessions, CSRF protection (`X-CSRF-TOKEN`)
- **Frontend Architecture:** Semantic HTML5, Vanilla JavaScript (ES2022), Modular CSS Design System (`frontend/`), plus Bootstrap/jQuery assets in `backend/CampusSync.Web/wwwroot/lib/` for Razor views
- **Background Automation:** `ScheduleCutoffBackgroundService` (`IHostedService`)

---

## 4. Architecture Overview

Campus Sync runs as a **same-origin ASP.NET Core 10 LTS + Microsoft SQL Server** application that serves both the REST/MVC endpoints and the static `frontend/` pages from `http://localhost:5200`:

1. **Client Layer (`frontend/` & Razor Views):** Role-specific dashboards (`admin/`, `teacher/`, `student/`, `cr/`), shared API clients (`frontend/js/`), and modular CSS tokens (`frontend/css/`).
2. **Application & Middleware Layer (`backend/CampusSync.Web/`):** Controllers, Identity authentication, role authorization policies, domain services (confirmation, reservation, conflict detection, workspace, notifications, audit), and background cutoff service.
3. **Data Layer (`database/` & SQL Server):** 3NF relational schema with filtered unique indexes, foreign keys, check constraints, views, and `CampusSyncDB` / `CampusSyncTestDB` separation.

---

## 5. Repository Structure

```text
Campus_Sync/
├── backend/
│   ├── CampusSync.Web/          # ASP.NET Core 10 Web API, MVC, Identity & Services
│   │   └── App_Data/            # Runtime user uploads (Resources/, Submissions/; gitignored)
│   └── CampusSync.Tests/        # xUnit integration & business-rule test suite
├── frontend/
│   ├── admin/                   # Administrator portal pages
│   ├── teacher/                 # Teacher portal pages
│   ├── student/                 # Student portal pages
│   ├── cr/                      # Class Representative portal pages
│   ├── css/                     # Modular CSS design system
│   └── js/                      # Vanilla JS API clients and page controllers
├── database/                    # Canonical numbered SQL scripts (01–12) & DB docs
├── docs/                        # Organized documentation (see docs/README.md)
├── .github/workflows/           # Static GitHub Pages showcase workflow (manual)
├── CampusSync.slnx              # .NET 10 solution file
├── START.bat                    # One-click Windows launcher
└── README.md
```

---

## 6. Prerequisites

- [.NET 10.0 LTS SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Microsoft SQL Server 2019/2022, SQL Server Express, or LocalDB
- Node.js (optional, for `node --check` syntax verification)
- `sqlcmd` (for database script execution)

---

## 7. Database Setup Instructions

1. Update `ConnectionStrings:CampusSyncConnection` in `backend/CampusSync.Web/appsettings.json` if not using `Server=localhost;Database=CampusSyncDB;Trusted_Connection=True;...`.
2. Execute the canonical numbered SQL scripts in order (see [database/README.md](database/README.md) for full details):
   - `01_create_database.sql` -> `02_create_tables.sql` -> `10_identity_tables.sql` -> `03_create_constraints.sql` -> `04_create_indexes.sql` -> `05_create_views.sql` -> `06_seed_data.sql`
3. For the isolated automated test database (`CampusSyncTestDB`), run:
   ```powershell
   sqlcmd -S localhost -E -C -i database\CREATE_TEST_DATABASE.sql
   ```

---

## 8. Development Configuration

Canonical SQL seeds insert non-loginable `PrototypeHash*` placeholders with **no plaintext passwords**. Demo password initialization is disabled by default and prohibited in `Production`.

To initialize local `Development` demo passwords via `.NET User Secrets`:

```powershell
dotnet user-secrets --project backend/CampusSync.Web/CampusSync.Web.csproj set "CampusSync:DemoPassword" "<YourStrongDevPassword>"
dotnet user-secrets --project backend/CampusSync.Web/CampusSync.Web.csproj set "CampusSync:ResetPlaceholderDemoPasswords" "true"
```

See [docs/development/DEMO_ACCOUNTS.md](docs/development/DEMO_ACCOUNTS.md) for the list of PSTU CSE demo account emails (Administrator, Teacher, Student, CR).

---

## 9. Launching Campus Sync Locally

### One-Click Launch (Windows)
Double-click **`START.bat`** in the repository root. It verifies the `.NET 10.0` SDK, checks SQL Server availability, starts the server at `http://localhost:5200`, and opens `http://localhost:5200/login.html` in your default browser.

### Command Line Launch
```powershell
dotnet run --project backend/CampusSync.Web/CampusSync.Web.csproj --framework net10.0 --urls "http://localhost:5200"
```

---

## 10. Running Automated Tests

Campus Sync enforces **Test Database Isolation** via `backend/CampusSync.Tests/appsettings.Test.json` and `TestConfiguration.cs`, which fail fast unless `ConnectionStrings:TestDatabase` points to `CampusSyncTestDB` (never `CampusSyncDB`). See [docs/development/TEST_DATABASE_SETUP.md](docs/development/TEST_DATABASE_SETUP.md).

```powershell
dotnet restore CampusSync.slnx
dotnet build CampusSync.slnx -c Release --no-restore
dotnet test CampusSync.slnx -c Release --no-build
```

**Latest Verified Build & Test Results (2026-12-19):**
- `dotnet build CampusSync.slnx -c Release --no-restore` — **PASS** (`0` warnings, `0` errors)
- `dotnet build CampusSync.slnx -c Debug --no-restore` — **PASS** (`0` warnings, `0` errors)
- `node --check` on all 13 `frontend/js/*.js` files — **PASS**
- `dotnet test CampusSync.slnx -c Release --no-build` against `CampusSyncTestDB` — **231/233 passed** (2 pre-existing date/concurrency assertion failures in `SchedulingAndReservationTests` for `2026-12-20`; see [docs/REPOSITORY_CLEANUP_REPORT.md](docs/REPOSITORY_CLEANUP_REPORT.md)).

---

## 11. Documentation Index

Browse the full documentation index at **[docs/README.md](docs/README.md)**:

- **Product & Governance:** [Pilot Requirements](docs/product/PILOT_REQUIREMENTS.md) · [Stakeholder Decisions](docs/product/STAKEHOLDER_DECISIONS.md) · [Product Roadmap](docs/product/PRODUCT_ROADMAP.md) · [Final Feature Set](docs/product/FINAL_FEATURE_SET.md) · [Known Limitations](docs/product/KNOWN_LIMITATIONS.md)
- **Architecture & Rules:** [Backend Architecture](docs/architecture/ARCHITECTURE.md) · [Database Architecture](docs/architecture/DATABASE.md) · [Authorization Matrix](docs/architecture/AUTHORIZATION_MATRIX.md) · [Business Rule Traceability](docs/architecture/BUSINESS_RULE_TRACEABILITY.md)
- **Development & Setup:** [Configuration](docs/development/CONFIGURATION.md) · [Demo Accounts](docs/development/DEMO_ACCOUNTS.md) · [Test Database Setup](docs/development/TEST_DATABASE_SETUP.md) · [UI Design System](docs/development/UI_DESIGN_SYSTEM.md)
- **Operations & Reports:** [Deployment Guide](docs/operations/DEPLOYMENT_GUIDE.md) · [Final Project Status](docs/reports/FINAL_PROJECT_STATUS.md) · [Functional Sprint Final Report](docs/reports/FUNCTIONAL_SPRINT_FINAL_REPORT.md)

---

## 12. Deployment Status & Environments

| Environment | Purpose | Status |
| :--- | :--- | :--- |
| **Local Development / Demo** | Interactive evaluation on `CampusSyncDB` (`http://localhost:5200`) | **Ready** (via `START.bat` or `dotnet run`) |
| **Isolated Automated Test** | xUnit integration suite against `CampusSyncTestDB` | **Configured** (isolated by `TestConfiguration.cs`) |
| **Production** | University/cloud hosting with managed SQL Server & HTTPS | **Not yet provisioned** (see [Deployment Guide](docs/operations/DEPLOYMENT_GUIDE.md)) |

> [!NOTE]
> `.github/workflows/deploy.yml` (manual `workflow_dispatch`) deploys a **static frontend showcase to GitHub Pages only** and cannot run the ASP.NET Core backend, Identity authentication, or SQL Server.
