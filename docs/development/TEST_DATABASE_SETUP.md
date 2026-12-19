# Test Database Architecture & Isolation Guide
**Campus Sync — Patuakhali Science and Technology University (PSTU)**  
**Faculty of Computer Science and Engineering**  
**Document Revision:** 1.0 (October 2026)  

---

## 1. Development Database Purpose (`CampusSyncDB`)
`CampusSyncDB` is the primary development and staging database for the Campus Sync platform.
- **Authoritative Baseline:** Holds the verified academic baseline for Patuakhali Science and Technology University (Faculty of CSE).
- **Physical Resources:** 5 official classrooms (`301`, `302`, `303`, `501`, `Virtual Classroom`), 5 official CSE laboratories (`CIT Lab`, `ACL Lab`, `Mobile Lab`, `Networking Lab`, `DLD Lab`), 2 shared resources (`PME Lab`, `Library 1st Floor`), and 1 allocation group (`CR-303/501`).
- **Academic Population:** 26 official CSE faculty members, 5 external instructors, and the active 62-student 4th-semester cohort (Rolls `2302002`–`2302076`).
- **Timetable:** Exactly 127 verified baseline class schedule blocks across 5 semesters (1st, 2nd, 4th, 6th, and 7th).
- **Usage:** Strictly reserved for interactive developer testing, frontend demonstration, and user workflow validation. It must **never** be polluted by automated tests.

---

## 2. Test Database Purpose (`CampusSyncTestDB`)
`CampusSyncTestDB` is the dedicated, isolated database for automated unit and integration tests (`CampusSync.Tests`).
- **Structural Equivalence:** Possesses the exact same schema, tables, constraints, indexes, views, and identity tables as `CampusSyncDB`.
- **Isolation Guarantee:** All automated test suites (such as `AcademicManagementTests`, `AdminApiIntegrationTests`, `CourseWorkspaceTests`, `SchedulingAndReservationTests`) create, mutate, and delete entities exclusively inside `CampusSyncTestDB`.
- **Zero Pollution:** The development database remains 100% clean and pristine during and after automated test runs.

---

## 3. Connection-String Configuration

### Configuration Files
- **Development AppSettings:** `backend/CampusSync.Web/appsettings.json`
  ```json
  "ConnectionStrings": {
    "CampusSyncConnection": "Server=localhost;Database=CampusSyncDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;",
    "TestDatabase": "Server=localhost;Database=CampusSyncTestDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
  }
  ```
- **Test AppSettings:** `backend/CampusSync.Tests/appsettings.Test.json`
  ```json
  {
    "ConnectionStrings": {
      "TestDatabase": "Server=localhost;Database=CampusSyncTestDB;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;"
    }
  }
  ```

### Fail-Fast Guard (`TestConfiguration.cs`)
The test suite enforces a strict fail-fast policy via `TestConfiguration.GetTestConnectionString()`:
1. It searches exclusively for `ConnectionStrings:TestDatabase` (or `ConnectionStrings__TestDatabase` environment variable).
2. If `TestDatabase` is missing, it **fails fast** with an `InvalidOperationException` rather than silently falling back to `CampusSyncConnection` or `DefaultConnection`.
3. If `TestDatabase` mistakenly points to `CampusSyncDB`, it **fails fast** and halts test execution immediately to prevent data pollution.

---

## 4. How to Create or Update the Test Database

The test database can be created or updated at any time using the unified initialization script:
```powershell
sqlcmd -S localhost -E -C -i database\CREATE_TEST_DATABASE.sql
```

This automated script:
1. Terminates existing connections to `CampusSyncTestDB` and recreates the database cleanly on `master`.
2. Applies UTF-8 collation and enables Snapshot Isolation (`ALLOW_SNAPSHOT_ISOLATION ON`, `READ_COMMITTED_SNAPSHOT ON`).
3. Executes table definitions, ASP.NET Core Identity schemas, check constraints, foreign keys, and indexes.
4. Creates all core business views (`vw_AvailableReleasedSlots`, `vw_TeacherTomorrowSchedule`, `vw_StudentTimetable`, `vw_AdminDashboardKPIs`).
5. Seeds the clean PSTU CSE baseline dataset.

---

## 5. How to Run Integration Tests

Run the complete test suite (140 tests) targeting the isolated test database:
```powershell
dotnet test backend/CampusSync.Tests/CampusSync.Tests.csproj -f net10.0
```

To run a specific test category:
```powershell
dotnet test backend/CampusSync.Tests/CampusSync.Tests.csproj -f net10.0 --filter "FullyQualifiedName~AdminApiIntegrationTests"
```

All test fixtures use `CampusSyncTestWebApplicationFactory`, which overrides `DbContextOptions` and redirects all HTTP and in-memory DbContext operations to `CampusSyncTestDB`.

---

## 6. How to Verify Tests Are Not Touching `CampusSyncDB`

You can verify that `CampusSyncDB` was not touched during a test run by recording entity counts before and after:
```powershell
# Before test run
sqlcmd -S localhost -E -C -d CampusSyncDB -Q "SELECT 'Dev_Teachers' AS Entity, COUNT(*) AS Count FROM Teachers UNION ALL SELECT 'Dev_Courses', COUNT(*) FROM Courses;"

# Run test suite
dotnet test backend/CampusSync.Tests/CampusSync.Tests.csproj -f net10.0

# After test run
sqlcmd -S localhost -E -C -d CampusSyncDB -Q "SELECT 'Dev_Teachers' AS Entity, COUNT(*) AS Count FROM Teachers UNION ALL SELECT 'Dev_Courses', COUNT(*) FROM Courses;"
```
- **Expected Result:** Counts in `CampusSyncDB` are identical (Teachers: 31, Courses: 47, Students: 62, Rooms: 13, Schedules: 127).
- Any runtime test entities (e.g. `Prof. Test Teacher`, test courses) exist **strictly** inside `CampusSyncTestDB`.

---

## 7. Reset and Reseed Procedure

If `CampusSyncTestDB` needs to be reset after extensive destructive testing:
```powershell
sqlcmd -S localhost -E -C -i database\CREATE_TEST_DATABASE.sql
```

If `CampusSyncDB` (Development database) needs a clean reseed:
```powershell
sqlcmd -S localhost -E -C -d CampusSyncDB -i database\06_seed_data.sql
```

Both operations are 100% idempotent.

---

## 8. Security Note About Credentials
- Connection strings for local development and test execution utilize Windows Integrated Authentication (`Trusted_Connection=True`) and `TrustServerCertificate=True`.
- No plaintext database passwords or sensitive credentials are committed to version control.
- In production or CI/CD pipelines, connection strings should be supplied via environment variables (`ConnectionStrings__CampusSyncConnection` and `ConnectionStrings__TestDatabase`) or secret managers.
