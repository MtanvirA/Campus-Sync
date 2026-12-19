# Campus Sync — Configuration Guide

This document describes the application configuration parameters for both development and production environments.

---

## 1. Backend Configuration (`appsettings.json`)

The ASP.NET Core application settings are defined in `backend/CampusSync.Web/appsettings.json`.

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "CampusSyncConnection": "Server=localhost;Database=CampusSyncDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
  },
  "CampusSync": {
    "TimeZone": "Bangladesh Standard Time"
  }
}
```

### Key Configuration Keys:
- **`ConnectionStrings:CampusSyncConnection`**:
  Standard ADO.NET connection string targeting Microsoft SQL Server (LocalDB, Express, or SQL Server 2019/2022).
- **`CampusSync:TimeZone`**:
  Specifies the official campus timezone for PSTU (default: `"Bangladesh Standard Time"` / `"Asia/Dhaka"`). All 9:00 PM cutoff deadlines and academic days evaluate against this timezone.
- **`Logging:LogLevel`**:
  Configures Microsoft.Extensions.Logging filters. In production, SQL command logging should be set to `"Warning"`.

---

## 2. Authentication & Identity Cookie Settings

Identity is configured directly in `Program.cs` with the following parameters:

| Setting | Default Value | Purpose |
| :--- | :--- | :--- |
| **`Cookie.Name`** | `"CampusSync.Auth"` | Authentication ticket cookie name |
| **`Cookie.HttpOnly`** | `true` | Prevents client-side scripts from reading the auth ticket |
| **`Cookie.SameSite`** | `SameSiteMode.Lax` | Protects against CSRF while permitting cross-site top-level navigation |
| **`ExpireTimeSpan`** | `8 Hours` | Sliding session lifetime |
| **`Password.RequiredLength`** | `8` | Enforces strong university security policy |
| **`Password.RequireNonAlphanumeric`** | `true` | Requires special symbol |
| **`Lockout.MaxFailedAccessAttempts`** | `5` | Locks account after 5 failed attempts |
| **`Lockout.DefaultLockoutTimeSpan`** | `15 Minutes` | Lockout duration |

---

## 3. Frontend Configuration (`frontend/js/config.js`)

The frontend configuration automatically resolves the API target:

```javascript
window.CampusSyncConfig = {
  API_BASE_URL: "", // Relative URL when served by ASP.NET Core static files
  COOKIE_NAME: "CampusSync.Auth",
  CSRF_HEADER: "X-CSRF-TOKEN",
  ROLES: {
    ADMIN: "Administrator",
    TEACHER: "Teacher",
    STUDENT: "Student",
    CR: "ClassRepresentative"
  },
  DASHBOARD_ROUTES: {
    Administrator: "admin/dashboard.html",
    Teacher: "teacher/dashboard.html",
    Student: "student/dashboard.html",
    ClassRepresentative: "cr/dashboard.html"
  }
};
```

### Origin Resolution:
- When hosted directly by ASP.NET Core on ports 5000/5001, `API_BASE_URL` is empty string `""` (same origin).
- When launched via a local dev server (e.g. VS Code Live Server on port 5500), `API_BASE_URL` automatically defaults to `http://localhost:5000` with credentialed CORS enabled.
