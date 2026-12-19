# Campus Sync — Deployment Guide

This guide documents the **authoritative full-stack deployment model** for Campus Sync: a unified ASP.NET Core 10 LTS host serving both the backend APIs and the static HTML/CSS/JavaScript frontend from the same origin, backed by Microsoft SQL Server.

> **Important — GitHub Pages Is NOT a Full-Stack Host**
> `.github/workflows/deploy.yml` is a manual (`workflow_dispatch`) workflow that publishes only the static `frontend/` directory to GitHub Pages as a **static UI showcase**. GitHub Pages cannot run ASP.NET Core, ASP.NET Core Identity cookie authentication, `ScheduleCutoffBackgroundService`, or Microsoft SQL Server. A real deployment requires an ASP.NET Core host + SQL Server instance.
>
> **Current Provisioning Status**: No production cloud/server host has been selected or provisioned in this repository. This guide provides the deployable build/publish procedure and infrastructure prerequisites required when a hosting target is chosen.

---

## 1. Hosting Prerequisites

- **Runtime / SDK**: .NET 10.0 LTS Runtime (ASP.NET Core Runtime 10.0) on the target host; .NET 10.0 LTS SDK on the build machine (`.NET 8` reached end of support in November 2026).
- **Database**: Microsoft SQL Server 2019/2022, SQL Server Express, or Azure SQL Database.
- **Operating System**: Windows Server (IIS / Kestrel) or Linux (Ubuntu 22.04 LTS+ / Debian 12+ behind Nginx or Caddy).
- **Reverse Proxy & TLS**: Same-origin HTTPS termination (Nginx, Caddy, IIS, or managed load balancer) forwarding to Kestrel. Same-origin hosting is strongly preferred so `CampusSync.Auth` (`HttpOnly`, `SameSite=Lax`, `Secure=Always` in Production) and `X-CSRF-TOKEN` antiforgery cookies work without cross-origin credential complexity.
- **Persistent Disk Storage**: Writable, backed-up local volume (or mounted network storage) outside `wwwroot` for uploaded course resources (`App_Data/Resources`) and assignment attachments (`App_Data/Submissions`).

---

## 2. Database Provisioning & Safe Initialization Order

Execute the canonical numbered SQL Server scripts in `database/` in the exact order below. Note that `10_identity_tables.sql` **must** run before `06_seed_data.sql`. Do **not** run legacy `database/schema.sql` or `database/seed.sql`.

```bash
sqlcmd -S <sql-host> -U <admin-user> -P <admin-password> -C -i database/01_create_database.sql
sqlcmd -S <sql-host> -U <admin-user> -P <admin-password> -C -i database/02_create_tables.sql
sqlcmd -S <sql-host> -U <admin-user> -P <admin-password> -C -i database/10_identity_tables.sql
sqlcmd -S <sql-host> -U <admin-user> -P <admin-password> -C -i database/03_create_constraints.sql
sqlcmd -S <sql-host> -U <admin-user> -P <admin-password> -C -i database/04_create_indexes.sql
sqlcmd -S <sql-host> -U <admin-user> -P <admin-password> -C -i database/05_create_views.sql
sqlcmd -S <sql-host> -U <admin-user> -P <admin-password> -C -i database/06_seed_data.sql
```

### Safe Initialization vs. Destructive Reset
- **Safe Initialization**: The numbered scripts (`01` through `06` plus `10_identity_tables.sql`) are non-destructive and never drop an existing database. Startup `IdentityDataSeeder` ensures canonical Identity roles (`Administrator`, `Teacher`, `Student`, `ClassRepresentative`) and metadata normalization only; it never overwrites valid user passwords and disables demo seeding in Production.
- **Destructive Reset (`database/RESET_DATABASE.sql`)**: **NEVER** run `RESET_DATABASE.sql` automatically, in CI/CD, or against any production or staging database. It is strictly a manual local-development tool.

---

## 3. Environment Variables & Production Secrets

Never commit SQL Server credentials, demo passwords, signing keys, or `.NET User Secrets` to Git. Supply production settings through the hosting environment or a secrets manager (e.g., Azure Key Vault, AWS Secrets Manager, systemd environment file with `0600` permissions):

| Variable | Required | Description |
| :--- | :---: | :--- |
| `ASPNETCORE_ENVIRONMENT` | Yes | Set to `Production` (enforces `Secure=Always` cookies, HSTS, disables dev CORS and demo seeding). |
| `ConnectionStrings__CampusSyncConnection` | Yes | SQL Server connection string with `Encrypt=True;TrustServerCertificate=False;` (for valid TLS certs) and least-privilege DB user. |
| `CampusSync__TimeZone` | Recommended | `Asia/Dhaka` (Bangladesh Standard Time, UTC+6) for 9:00 PM schedule confirmation cutoff. |
| `ASPNETCORE_URLS` | Optional | Local bind URL behind reverse proxy, e.g. `http://127.0.0.1:5000`. |

Example (Linux shell / systemd `EnvironmentFile`):
```bash
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__CampusSyncConnection="Server=tcp:your-sql-host,1433;Initial Catalog=CampusSyncDB;User ID=campussync_app;Password=<secret>;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
CampusSync__TimeZone=Asia/Dhaka
```

---

## 4. Building a Deployable Package

Publish the unified ASP.NET Core application (the project file automatically bundles `frontend/` into `./publish/frontend/` during `dotnet publish`):

```bash
dotnet restore CampusSync.slnx
dotnet publish backend/CampusSync.Web/CampusSync.Web.csproj -c Release --no-restore -o ./publish
```

The `./publish` directory contains:
- `CampusSync.Web.dll` and runtime dependencies
- `frontend/` (landing page `/index.html`, `/login.html`, and all role dashboards, served from the same origin by `Program.cs`)
- `wwwroot/` static web assets

---

## 5. Running Behind a Same-Origin Reverse Proxy

### Self-Hosted Kestrel
```bash
cd ./publish
ASPNETCORE_ENVIRONMENT=Production dotnet CampusSync.Web.dll --urls "http://127.0.0.1:5000"
```

### Linux `systemd` Service (`/etc/systemd/system/campussync.service`)
```ini
[Unit]
Description=Campus Sync Academic Coordination Platform
After=network.target

[Service]
WorkingDirectory=/var/www/campussync
ExecStart=/usr/bin/dotnet /var/www/campussync/CampusSync.Web.dll --urls http://127.0.0.1:5000
Restart=always
RestartSec=10
KillSignal=SIGINT
SyslogIdentifier=campussync
User=www-data
EnvironmentFile=/etc/campussync/campussync.env
Environment=DOTNET_PRINT_TELEMETRY_MESSAGE=false

[Install]
WantedBy=multi-user.target
```

### Reverse Proxy (Nginx / Caddy / IIS)
- Terminate HTTPS (TLS 1.2+) at the reverse proxy and forward `Host`, `X-Forwarded-For`, and `X-Forwarded-Proto` to `http://127.0.0.1:5000`.
- If running behind a reverse proxy terminating TLS, ensure ASP.NET Core `ForwardedHeadersMiddleware` is configured for your proxy's known IP/network before enabling strict HTTPS redirection.
- Monitor `/health` for liveness/readiness (`200 OK` returns minimal `{ "status": "Healthy", "database": "Connected", "timestamp": "..." }`; `503 Service Unavailable` when SQL Server is unreachable; no user counts or exception text exposed).
- `/Home/Status` requires an authenticated `Administrator` session.

---

## 6. Production Account Provisioning

- Demo account creation (`CampusSync:SeedDemoAccounts`) and placeholder password resets (`CampusSync:ResetPlaceholderDemoPasswords`) are **disabled by default** and **strictly prohibited** when `ASPNETCORE_ENVIRONMENT=Production`.
- Do not leave `PrototypeHash*` placeholder accounts active in Production. Provision real Administrator, Teacher, Student, and CR accounts through an authenticated Administrator workflow or an out-of-band password reset process.
- For local `Development` evaluation only, see [docs/DEMO_ACCOUNTS.md](DEMO_ACCOUNTS.md).

---

## 7. Persistence, Backups, and Logging

- **SQL Server Backups**: Schedule automated daily full backups and transaction log backups of `CampusSyncDB`. Test restores regularly to a separate non-production instance.
- **File Storage Backups**: Back up `App_Data/Resources/` (course resources) and `App_Data/Submissions/` (assignment attachments) alongside database backups so database file metadata stays consistent with disk files.
- **Data Protection Keys**: Persist ASP.NET Core Data Protection keys (`C:\Users\...\AppData\Local\ASP.NET\DataProtection-Keys` on Windows, or a mounted key ring / SQL / Key Vault store on Linux/containers) so authentication cookies and antiforgery tokens survive restarts.
- **Logging**: Configure structured log collection (systemd `journald`, Windows Event Log, or centralized log sink). Never log plaintext passwords, connection strings, or session cookies.

---

## 8. Production Security Checklist

- [x] `ASPNETCORE_ENVIRONMENT=Production` sets `CampusSync.Auth` and antiforgery cookies to `HttpOnly`, `SameSite=Lax`, `Secure=Always`.
- [x] `FrontendDevCors` is enabled **only** in `Development`.
- [x] CSRF token validation (`X-CSRF-TOKEN`) enforced on mutating endpoints; `LogoutApi` restricted to `POST`.
- [x] `/health` exposes minimal liveness/readiness JSON only; `/Home/Status` restricted to `Administrator`.
- [x] Demo seeding and placeholder password reset disabled in `Production`; no hardcoded credentials in views or scripts.
- [ ] Infrastructure still required before production go-live: select & provision target host + SQL Server instance, configure TLS certificates and reverse proxy (`ForwardedHeadersMiddleware`), configure off-host DB/file backups, and optionally integrate malware scanning for uploaded files.
