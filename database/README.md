# Campus Sync — Database Architecture & SQL Server Design
**Phase 2A: Relational Data Model for the Dynamic Academic Scheduling Platform**  
**Department of Computer Science and Engineering, Patuakhali Science and Technology University (PSTU)**

---

## 1. Database Purpose & Overview
Campus Sync provides dynamic, real-time academic scheduling, routine coordination, and course workspaces for faculty and students of the CSE Department at PSTU. The database is architected to eliminate scheduling conflicts, automate the daily schedule confirmation workflow (with a mandatory 9:00 PM cutoff), manage first-come, first-served (FCFS) slot reservations for make-up/tutorial sessions, and provide audit logging compliant with institutional retention requirements.

- **Database Name**: `CampusSyncDB`
- **Target Engine**: Microsoft SQL Server 2019 / 2022 / 2025
- **Collation**: `Latin1_General_100_CI_AS_SC_UTF8`
- **Isolation Configuration**: `READ_COMMITTED_SNAPSHOT ON` & `ALLOW_SNAPSHOT_ISOLATION ON`
- **Target Application Stack (Phase 3)**: ASP.NET Core (.NET 8) MVC, Entity Framework Core, ASP.NET Core Identity.

---

## 2. Table Catalog (21 Normalized Entities in 3NF)

| Table Name | Responsibility | Primary Key | Key Foreign Keys & Relationships |
| :--- | :--- | :--- | :--- |
| **`Users`** | Authentication credentials & profile core (future ASP.NET Identity) | `UserId` (INT ID) | Email (UK) |
| **`Departments`** | Academic department organizational unit (CSE) | `DepartmentId` (INT ID) | `HeadOfDepartmentUserId` -> `Users` |
| **`Semesters`** | Academic terms & batch sessions (Level 2, Semester II) | `SemesterId` (INT ID) | `(Batch, SemesterNumber, AcademicYear)` (UK) |
| **`Sections`** | Cohort subdivisions (Section A, Section B) | `SectionId` (INT ID) | `DepartmentId`, `SemesterId`, `ClassRepresentativeUserId` -> `Users` |
| **`Teachers`** | Faculty-specific attributes, office rooms, designations | `TeacherId` (INT ID) | `UserId` (1:1), `DepartmentId` |
| **`Students`** | Student-specific attributes, roll numbers, session | `StudentId` (INT ID) | `UserId` (1:1), `DepartmentId`, `SemesterId`, `SectionId` |
| **`Rooms`** | Classrooms, computing labs, auditoriums, capacity | `RoomId` (INT ID) | `RoomNumber` (UK) |
| **`Courses`** | University course catalog (theory vs sessional, credits) | `CourseId` (INT ID) | `CourseCode` (UK), `DepartmentId` |
| **`CourseOfferings`** | Semester/Section course deliveries & assigned faculty | `OfferingId` (INT ID) | `CourseId`, `SemesterId`, `SectionId`, `PrimaryTeacherId` |
| **`CourseEnrollments`** | Student course registrations | `EnrollmentId` (INT ID) | `StudentId`, `OfferingId` |
| **`TimeSlots`** | Canonical PSTU timetable periods (Periods 1 to 7) | `SlotNumber` (TINYINT) | Start/End time range constraint |
| **`ClassSchedules`** | Weekly recurring master routine schedule | `ScheduleId` (INT ID) | `SlotNumber`, `OfferingId`, `RoomId`, `TeacherId` |
| **`ClassConfirmations`** | Daily schedule confirmation status (Pending, Confirmed, Declined, AutoReleased) | `ConfirmationId` (INT ID) | `ScheduleId`, `TeacherId` |
| **`SlotReservations`** | FCFS reservations of declined or released slots | `ReservationId` (INT ID) | `OriginalScheduleId`, `SlotNumber`, `RoomId`, `ReservingTeacherId`, `TargetOfferingId` |
| **`CourseResources`** | Uploaded course materials, lecture notes, syllabus | `ResourceId` (INT ID) | `OfferingId`, `UploadedByUserId` -> `Users` |
| **`Notices`** | Announcements scoped by University, Department, or Section | `NoticeId` (INT ID) | `DepartmentId`, `SemesterId`, `SectionId`, `AuthorUserId` |
| **`Assignments`** | Course tasks, deadlines, and maximum marks | `AssignmentId` (INT ID) | `OfferingId`, `TeacherId` |
| **`AssignmentExtensions`** | Approved individual deadline exemptions (medical/excused) | `ExtensionId` (INT ID) | `AssignmentId`, `StudentId`, `GrantedByTeacherId` |
| **`AssignmentSubmissions`**| Submitted student work, timestamps, late flags, grading | `SubmissionId` (INT ID) | `AssignmentId`, `StudentId`, `ExtensionId` |
| **`Notifications`** | Role-specific event alerts (unread/read state) | `NotificationId` (BIGINT ID) | `UserId` -> `Users` |
| **`AuditLogs`** | Immutable institutional audit trail for 1-year retention | `AuditLogId` (BIGINT ID) | `ActorUserId` -> `Users` |

---

## 3. Core Relational Models

### 3.1 Scheduling Model
- **Recurring Master Routine (`ClassSchedules`)**: Represents the baseline departmental timetable. Links a specific `DayOfWeek` (1=Sun to 7=Sat) and `SlotNumber` (Periods 1–7) to a `CourseOffering`, physical `Room`, and primary `Teacher`.
- **Physical Collision Prevention**:
  - `UQ_ClassSchedules_Day_Slot_Room`: Enforces that a physical room cannot be allocated to two classes simultaneously in the routine.
  - `UQ_ClassSchedules_Day_Slot_Teacher`: Enforces that an instructor cannot be scheduled in two locations simultaneously in the routine.

### 3.2 Dynamic Schedule Confirmation Model (BR-01, BR-02)
- Routine schedules represent the master plan, but daily execution requires instructor availability verification.
- For each daily class occurrence, a `ClassConfirmations` row tracks:
  - `ClassDate`: Date of class execution.
  - `ConfirmationStatus`: Controlled by check constraint: `'Pending'`, `'Confirmed'`, `'Declined'`, `'AutoReleased'`.
  - `Deadline`: System timestamp strictly calculated as 9:00 PM (21:00:00) on the preceding calendar evening.
  - `ConfirmedAt`: Actual timestamp of teacher action.
- Unique constraint `UQ_ClassConfirmations_Schedule_ClassDate` guarantees that exactly one lifecycle record exists per class per calendar date.

### 3.3 Released Slots & FCFS Reservation Model (BR-03, BR-04)
- **No Redundant Physical Inventory**: The system avoids a separate, error-prone `ReleasedSlots` table that could drift from confirmation status.
- **Dynamic Derivation (`vw_AvailableReleasedSlots`)**: A slot is available if:
  1. `ClassConfirmations.ConfirmationStatus IN ('Declined', 'AutoReleased')`, AND
  2. No active record in `SlotReservations` (`ReservationStatus IN ('Pending', 'Reserved')`) currently occupies that `(OriginalScheduleId, ClassDate)`.
- **First-Come, First-Served Execution (`SlotReservations`)**:
  - When an eligible teacher reserves an available slot, a record is inserted into `SlotReservations`.
  - **Database Level Filtered Unique Constraint**:
    ```sql
    CREATE UNIQUE NONCLUSTERED INDEX UQ_SlotReservations_Room_Date_Slot_Active
    ON SlotReservations (RoomId, ClassDate, SlotNumber)
    WHERE ReservationStatus IN ('Pending', 'Reserved');
    ```
    This completely blocks double-booking of any physical room on any date and time, even under extreme concurrency.
  - **Instructor Conflict Filtered Unique Constraint**:
    ```sql
    CREATE UNIQUE NONCLUSTERED INDEX UQ_SlotReservations_Teacher_Date_Slot_Active
    ON SlotReservations (ReservingTeacherId, ClassDate, SlotNumber)
    WHERE ReservationStatus IN ('Pending', 'Reserved');
    ```
    Guarantees that a teacher cannot hold multiple active reservations during the same period.

### 3.4 Notification & Audit Trail Models (BR-10, BR-15)
- **`Notifications`**: Role-targeted notification records referencing the originating entity (`RelatedEntityType`, `RelatedEntityId`). Index `IX_Notifications_User_Read_Date` provides sub-millisecond retrieval for navbar badges.
- **`AuditLogs`**: Captures structured security and operational records: actor identity, role, exact timestamp, category (`Schedule`, `Reservation`, `Notice`, `Assignment`), action code, and comprehensive JSON/text details. Satisfies BR-15 requirements for 1+ academic year data retention.

---

## 4. Business Rules: Database vs. Backend Transactions

| Business Rule | Rule Description | Enforced By Database (SQL) | Enforced By Backend Transactions |
| :--- | :--- | :---: | :---: |
| **BR-01** | Confirmation/Decline before 9:00 PM cutoff | `CK_ClassConfirmations_Status`, `Deadline` column | Background cutoff job at 21:00 UTC/BST |
| **BR-02** | Unconfirmed classes become AutoReleased at 9:00 PM | Handled by scheduled SQL query / background worker | Worker updates status to `'AutoReleased'` |
| **BR-03** | Released slots visible to eligible teachers | `vw_AvailableReleasedSlots` view | View query with teacher eligibility filtering |
| **BR-04** | FCFS reservation without double-booking | `UQ_SlotReservations_Room_Date_Slot_Active` | `SERIALIZABLE` or `UPDLOCK` reservation transaction |
| **BR-05** | Teacher cannot reserve slot overlapping routine class | `UQ_SlotReservations_Teacher_Date_Slot_Active` | Pre-insert cross-check against `ClassSchedules` |
| **BR-06** | Room cannot be double-booked | `UQ_ClassSchedules_Day_Slot_Room` + `UQ_SlotReservations...` | Atomically validated in reservation transaction |
| **BR-07** | Admin-only creation/modification of academic records | Foreign keys & active status constraints | Role-based authorization (`[Authorize(Roles = "Admin")]`) |
| **BR-08** | Class Representative can post notices only to own section | `CK_Notices_AuthorRole`, `SectionId` FK | Validation that `AuthorUserId == Section.ClassRepUserId` |
| **BR-09** | Students access only enrolled course data | `CourseEnrollments` unique constraint & FKs | Scoped queries filtering on `ce.StudentId = @CurrentStudentId` |
| **BR-10** | Schedule actions generate notifications | Notification schema and indexes | Post-commit event publisher / domain event handlers |
| **BR-11** | Late submissions require approved extension | `UQ_AssignmentExtensions_Assignment_Student` | Verification that `SubmittedAt <= ExtendedDeadline` |
| **BR-12** | Only author/Admin can delete course resources | Table references `UploadedByUserId` | Authorization check before issuing SQL DELETE |
| **BR-13** | Authentication required before role actions | Password hash storage, `IsActive` flag | ASP.NET Core Identity authentication middleware |
| **BR-14** | Semester must be active before scheduling | `IsActive` flag on `Semesters` and `CourseOfferings` | Service layer semester status validation |
| **BR-15** | Audit log retained for at least 1 academic year | `AuditLogs` table with `ON DELETE SET NULL` on actor | Retention policy / scheduled partition cleanup |

### 4.1 Backend Concurrency & Transaction Strategy (Phase 3 Blueprint)
To guarantee 100% strict FCFS semantics under concurrent reservation requests without race conditions, the backend service will execute:

```csharp
// Phase 3 Architecture Pattern: Explicit Transaction with UPDLOCK
using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

// 1. Lock the candidate released confirmation record
var confirmation = await _dbContext.ClassConfirmations
    .FromSqlInterpolated($"SELECT * FROM ClassConfirmations WITH (UPDLOCK, ROWLOCK) WHERE ConfirmationId = {confirmationId} AND ConfirmationStatus IN ('Declined', 'AutoReleased')")
    .SingleOrDefaultAsync();

if (confirmation == null)
    throw new InvalidOperationException("Slot is no longer available.");

// 2. Verify no active reservation exists
var exists = await _dbContext.SlotReservations
    .AnyAsync(r => r.OriginalScheduleId == confirmation.ScheduleId 
                && r.ClassDate == confirmation.ClassDate 
                && (r.ReservationStatus == "Pending" || r.ReservationStatus == "Reserved"));

if (exists)
    throw new InvalidOperationException("Slot was already reserved by another instructor.");

// 3. Check reserving teacher's routine schedule conflict
// 4. Insert into SlotReservations & commit
```

---

## 5. Entity Framework Core Mapping Plan (Phase 3 Integration)

The schema is built to cleanly scaffold into EF Core 8:

1. **Identity Alignment**:
   - `Users` directly maps to `IdentityUser<int>` (Primary Key: `int UserId`, Username/Email: `Email`).
2. **Entity Names & Conventions**:
   - PascalCase tables and singular entity models (`Course`, `Section`, `ClassSchedule`, etc.).
   - Standard navigation properties: `CourseOffering.Enrollments`, `ClassSchedule.Confirmations`, etc.
3. **Optimistic Concurrency**:
   - For `SlotReservations` and `ClassConfirmations`, EF Core will map `rowversion` / `xmin` if needed, complementing our SQL-level filtered unique constraints.
4. **Delete Behaviors**:
   - Destructive cascades are isolated strictly to dependent children (e.g., deleting a student cascades to their enrollments). Deleting a user does *not* erase history: `AuditLogs.ActorUserId` is preserved via `ON DELETE SET NULL`.

---

## 6. Execution & Setup Instructions

### 6.1 Prerequisites
- Microsoft SQL Server 2019+ or Azure SQL Database (Local instance: `.`, `localhost`, or `(local)`).
- SQL Server Command Line Utility (`sqlcmd`).

### 6.2 Step-by-Step Script Execution Order
Execute the SQL scripts in numerical sequence from the repository root for a clean, non-destructive initial setup:

```bash
# 1. Create database CampusSyncDB with snapshot isolation (Non-destructive: safely skips if DB already exists)
sqlcmd -S . -E -C -i "database/01_create_database.sql"

# 2. Create normalized 3NF tables
sqlcmd -S . -E -C -i "database/02_create_tables.sql"

# 3. Integrate ASP.NET Core Identity tables and columns
sqlcmd -S . -E -C -i "database/10_identity_tables.sql"

# 4. Create foreign keys, unique keys, and check constraints
sqlcmd -S . -E -C -i "database/03_create_constraints.sql"

# 5. Create performance indexes and filtered conflict unique indexes
sqlcmd -S . -E -C -i "database/04_create_indexes.sql"

# 6. Create core business views (Available slots, Timetables, KPIs)
sqlcmd -S . -E -C -i "database/05_create_views.sql"

# 7. Seed authoritative baseline dataset (PSTU CSE Department)
# NOTE: 06_seed_data.sql is strictly non-destructive. It verifies the database is in an empty-seed state
# before inserting data. If the database already contains records, seeding safely aborts with an error
# without deleting or modifying any existing data.
# IMPORTANT: 10_identity_tables.sql MUST run before 06_seed_data.sql because 06_seed_data.sql inserts
# Identity columns (UserName, NormalizedUserName, NormalizedEmail) and seeds non-loginable PrototypeHash*
# placeholders (never plaintext passwords). For local Development login, initialize demo passwords via
# ASP.NET Core Identity as documented in docs/development/DEMO_ACCOUNTS.md.
sqlcmd -S . -E -C -i "database/06_seed_data.sql"

# 8. Optional read-only validation & integrity diagnostics
sqlcmd -S . -E -C -i "database/09_integrity_checks.sql"
sqlcmd -S . -E -C -i "database/10_pstu_cse_validation.sql"
sqlcmd -S . -E -C -i "database/11_occupancy_and_conflict_audit.sql"
```

> [!WARNING]
> `database/schema.sql` and `database/seed.sql` are **LEGACY / OBSOLETE** 5-table prototype scripts and must **never** be executed against `CampusSyncDB`. Similarly, `07_test_queries.sql` and `08_business_rule_tests.sql` contain legacy prototype queries (`08` also inserts a test reservation); prefer the read-only validation scripts above and the automated `CampusSync.Tests` suite against `CampusSyncTestDB`.

### 6.3 Baseline Seeding Prerequisites and Safety Guarantees
- **Non-Destructive Guarantee**: `06_seed_data.sql` contains **no** `DELETE`, `TRUNCATE`, or `DROP` statements, and performs no `DBCC CHECKIDENT` reseeding.
- **Exhaustive Precondition Guard**: Before modifying any data, `06_seed_data.sql` verifies that all 25 operational, academic, and Identity tables (including `Users`, `CourseOfferings`, `ClassSchedules`, `CourseResources`, `Assignments`, `AssignmentExtensions`, `AssignmentSubmissions`, `CourseDiscussions`, `SlotReservations`, `Notifications`, `AuditLogs`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, and `AspNetRoleClaims`) are completely empty.
- **Fail-Fast Unified Batch Control Flow**: The pre-seed guard and all subsequent inserts are unified into a single atomic execution unit (without intermediate `GO` batch separators) wrapped in `BEGIN TRY ... BEGIN CATCH`. If any occupied table is detected before transaction start, the script raises error 50000 via `THROW`, instantly transferring control to the `CATCH` block and halting execution without opening a transaction or leaving lingering session states (such as `SET NOEXEC`). This guarantees that subsequent inserts never run, whether executed via CLI tools (`sqlcmd` with or without `-b`) or directly in SQL Server Management Studio (SSMS).
- **Atomic Transaction Rollback**: Once the precondition passes, all baseline inserts and Identity role assignments execute within a single transaction configured with `SET XACT_ABORT ON;`. Any runtime error triggers the `CATCH` block, cleanly rolling back the transaction via `IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;` and rethrowing the error, guaranteeing `@@TRANCOUNT = 0` and zero partial seeding.

### 6.4 Incremental Schema Upgrades
For existing installations that already have previous migrations applied, run idempotent incremental migration scripts:

```bash
# Apply CourseDiscussions table, constraints, and covering indexes (idempotent; safe to rerun)
sqlcmd -S . -E -C -i "database/12_course_discussions.sql"
```

### 6.5 Destructive Reset (Development & Staging Only)
To intentionally drop and recreate the development database from scratch, use the dedicated destructive reset script:
```bash
# CAUTION: This will terminate all active connections and permanently drop CampusSyncDB before recreating it
# TARGET: Exclusively 'CampusSyncDB'. Never run against production.
sqlcmd -S . -E -C -i "database/RESET_DATABASE.sql"
```
After executing `RESET_DATABASE.sql`, re-run the canonical sequence in order: `02_create_tables.sql` -> `10_identity_tables.sql` -> `03_create_constraints.sql` -> `04_create_indexes.sql` -> `05_create_views.sql` -> `06_seed_data.sql`, then initialize local Development demo passwords via ASP.NET Core Identity (see `docs/development/DEMO_ACCOUNTS.md`).

### 6.6 Automated Test Database Setup
The dedicated test database script is explicitly isolated to `CampusSyncTestDB`:
```bash
# TARGET: Exclusively 'CampusSyncTestDB'. Drops and rebuilds the test database with schema and test baseline.
sqlcmd -S . -E -C -i "database/CREATE_TEST_DATABASE.sql"
```
`CREATE_TEST_DATABASE.sql` is intentionally destructive **only towards `CampusSyncTestDB`**, ensuring automated test isolation without affecting `CampusSyncDB`.

For detailed specifications, see:
- [`TEST_DATABASE_SETUP.md`](../docs/development/TEST_DATABASE_SETUP.md): Dedicated test database architecture, fail-fast configuration, and isolation verification.
- [`EF_CORE_MAPPING_PLAN.md`](./EF_CORE_MAPPING_PLAN.md): Complete C# entity mappings, navigations, enums, and DbContext configuration for .NET 8.
- [`BACKEND_RULES.md`](./BACKEND_RULES.md): Specifications of concurrency locks, isolation levels, background cutoff jobs, and application-level business boundaries.


---

## 7. Verification Test Suite Summary

The verification script `07_test_queries.sql` validates all 17 target business workflows:

1. **Teacher Tomorrow Schedule**: Returns tomorrow's assigned courses, rooms, and 9:00 PM cutoff deadline for Dr. Ayesha Rahman.
2. **Pending Confirmations**: Identifies all classes requiring instructor confirmation before 9:00 PM tonight.
3. **Confirmed Classes**: Lists on-time confirmed routine sessions.
4. **Released Classes**: Displays slots surrendered by instructor decline or 9:00 PM timeout.
5. **Available Released Slots**: Dynamic view output showing slots eligible for FCFS booking.
6. **Teacher Schedule Conflict Query**: Simulates backend routine & reservation conflict detection.
7. **Room Double-Booking Query**: Proves room collision prevention.
8. **Teacher Reservations**: Details active bookings, target courses, and purpose.
9. **Student Timetable**: Scoped weekly schedule for enrolled courses only.
10. **CR Section Notices**: Demonstrates section-level notice publishing by CR.
11. **Student Scoped Notices**: Validates that students see only All, Department, and own-section notices.
12. **Student Assignments & Extensions**: Displays student deadlines and approved medical exemptions.
13. **Assignment Submissions**: Tracks on-time vs late submissions and grades.
14. **Unread Notifications**: Sub-millisecond alert lookup by recipient.
15. **Audit Trail**: Structured historical record retention complying with BR-15.
16. **Admin Dashboard KPIs**: Real-time aggregated statistics.
17. **Auto-Release Candidate Query**: Identifies unconfirmed classes past 9:00 PM cutoff.

---

## 8. Entity Relationship Diagram (ERD)

The complete ER diagram is stored in [`database/erd.mmd`](file:///e:/Projects/System%20Analysis%20and%20Design/Campus_Sync/database/erd.mmd). Below is the high-level architecture overview:

```
[Users] <----+ (1:1) ---- [Teachers] <------+ (Primary) -- [CourseOfferings] <---- [ClassSchedules]
             |                              |                                            |
             + (1:1) ---- [Students] <----+ |                                            | (1:N)
             |                            | |                                            v
             + (1:N) ---- [Departments]   | +------------ [CourseEnrollments]   [ClassConfirmations]
             |                 |          |                       |                      |
             + (CR)  ---- [Sections] <----+                       | (Enrolled)           v (Declined/AutoReleased)
             |                 ^                                  |             [vw_AvailableReleasedSlots]
             |                 |                                  |                      |
             + (Author)-- [Notices]                               v                      v (FCFS Reserve)
             |                                              [Assignments] ------> [SlotReservations]
             + (Recipient) [Notifications]                        |
             |                                                    v
             + (Actor) -- [AuditLogs]                     [Submissions] <-- [Extensions]
```
