# Campus Sync — Development Demo Accounts & Initialization

**Authentication Standard:** ASP.NET Core Identity (PBKDF2 Password Hashing)  
**Session Management:** Secure HttpOnly, SameSite=Lax Cookie  

---

## 1. Authoritative PSTU CSE Demo Accounts (`06_seed_data.sql`)

The authoritative database seed (`database/06_seed_data.sql`) provisions these PSTU CSE accounts with non-loginable `PrototypeHash*` placeholder strings (no plaintext passwords are stored in SQL or tracked files):

| Role | Name | Email / Username | Associated PSTU CSE Record | Identity Roles |
| :--- | :--- | :--- | :--- | :--- |
| **Administrator** | Tanvir | `tanvir@admin.pstu.ac.bd` | UserId 1 (CSE Admin) | `Administrator` |
| **Teacher** | Golam Md. Muradul Bashir | `muradul.bashir@pstu.ac.bd` | TeacherId 1 (8 course offerings) | `Teacher` |
| **Student** | SAJIB AHMED | `2302002@student.pstu.ac.bd` | StudentId 1, Section A (10 enrollments) | `Student` |
| **Class Representative** | KAZI TANVIR AHAMED | `2302014@student.pstu.ac.bd` | StudentId 10, Section A CR (`ClassRepresentativeUserId = 37`, 10 enrollments) | `ClassRepresentative`, `Student` |

> [!IMPORTANT]
> **Credentials Are NOT Active on a Fresh SQL Seed:** None of the accounts above can log in immediately after running `06_seed_data.sql`. You must explicitly run the local `Development`-only Identity initialization/reset step below (or provision passwords via an Administrator).

---

## 2. Explicit Development-Only Initialization (ASP.NET Core Identity)

`IdentityDataSeeder` never overwrites existing valid password hashes and is **prohibited in Production** (`ASPNETCORE_ENVIRONMENT=Production`) and disabled by default (`CampusSync:SeedDemoAccounts=false`, `CampusSync:ResetPlaceholderDemoPasswords=false`).

To repair the `PrototypeHash*` placeholders for the four demo accounts in local `Development`:

### Option A: .NET User Secrets (Recommended)
```bash
dotnet user-secrets --project backend/CampusSync.Web/CampusSync.Web.csproj set "CampusSync:DemoPassword" "<YourStrongDevPassword>"
dotnet user-secrets --project backend/CampusSync.Web/CampusSync.Web.csproj set "CampusSync:ResetPlaceholderDemoPasswords" "true"
dotnet run --project backend/CampusSync.Web/CampusSync.Web.csproj --launch-profile http
```

### Option B: Process Environment Variables (PowerShell)
```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:CAMPUSSYNC_DEMO_PASSWORD = "<YourStrongDevPassword>"
$env:CampusSync__ResetPlaceholderDemoPasswords = "true"
dotnet run --project backend/CampusSync.Web/CampusSync.Web.csproj --urls "http://localhost:5200"
```

- **Idempotency & Safety:** Once repaired to a valid PBKDF2 hash, subsequent restarts preserve the stored hash and `SecurityStamp` even if `ResetPlaceholderDemoPasswords` remains `true`. Non-demo user accounts are never touched.
- **Role Consistency:** Class Representatives retain both `ClassRepresentative` and `Student` Identity roles so CR-only and Student-only course workspace routes continue to function seamlessly.

---

## 3. Production Security Policy

- Demo account creation and placeholder password resets are **strictly blocked** when `ASPNETCORE_ENVIRONMENT=Production`.
- Never commit passwords, User Secrets, or `appsettings.Development.json` overrides to source control.
