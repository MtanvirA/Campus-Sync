# Campus Sync — Backend Architecture Documentation

## 1. Overview
Campus Sync is an enterprise-grade academic management and dynamic class coordination system built with:
- **Runtime:** .NET 10.0 LTS *(modernized from the CIT-222 proposal's .NET 8 target after .NET 8 reached end of support in November 2026, preserving the ASP.NET Core MVC + EF Core + SQL Server architecture)*
- **Framework:** ASP.NET Core MVC with Web API endpoints
- **ORM:** Entity Framework Core 10.0 (10.0.16)
- **Database:** Microsoft SQL Server
- **Security:** ASP.NET Core Identity with Cookie Authentication & Role-Based Authorization

## 2. Core Architectural Layers
- **Presentation & Web Controllers:** `backend/CampusSync.Web/Controllers/`
  - Strict authorization attributes (`[Authorize(Roles = "...")]`)
  - Server-side IDOR defense resolving actor identities directly from `User.Claims`
  - Standard JSON response envelopes for API consumers
- **Service & Business Logic Layer:** `backend/CampusSync.Web/Services/`
  - Dedicated business services for Scheduling, Confirmations, Automatic Release, Conflict Detection, Reservations, Course Workspaces, Resources, Notices, Assignments, Notifications, Audit Logging, Dashboards, and Reports.
- **Data Access & Persistence:** `backend/CampusSync.Web/Data/`
  - `CampusSyncDbContext` with fluent API schema mappings, foreign key delete rules, unique filtered indexes, and concurrency execution strategies.
- **Entities & Data Models:** `backend/CampusSync.Web/Models/Entities/`
  - Fully normalized relational schema covering all academic, scheduling, workspace, and audit entities.
