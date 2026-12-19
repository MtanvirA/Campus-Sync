# Campus Sync — Database Architecture & Integrity Specifications

## 1. Database Specifications
- **Engine:** Microsoft SQL Server
- **Catalog:** `CampusSyncDB`
- **Collation:** `SQL_Latin1_General_CP1_CI_AS`

## 2. Relational Schema & Tables
1. **Security & Identity:** `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`
2. **Academic Management:**
   - `Departments`, `Semesters`, `Courses`, `Sections`, `Rooms`, `TimeSlots`
   - `Teachers`, `Students`
   - `CourseOfferings`, `CourseEnrollments`, `TeacherCourseAssignments`
3. **Dynamic Scheduling Engine:**
   - `ClassSchedules`
   - `ClassConfirmations` (UQ on `ScheduleId, ClassDate`)
   - `SlotReservations`
4. **Course Workspace:**
   - `CourseResources`, `Notices`, `Assignments`, `AssignmentSubmissions` (UQ on `AssignmentId, StudentId`), `AssignmentExtensions`
5. **System Services:**
   - `Notifications` (User, Type, IsRead, ReadAt)
   - `AuditLogs` (Actor, Role, Action, Category, Entity, Timestamp, Details)

## 3. Data Integrity & Concurrency Control
- **Concurrency:** Execution strategies with transactions (`BeginTransactionAsync`) wrapped around First-Come, First-Served slot reservations to guarantee zero race condition double-booking.
- **Idempotency:** Unique constraints prevent duplicate submissions, duplicate schedule confirmations, and duplicate auto-release records.
- **Audit Retention (BR-15):** Records are permanently retained for a minimum of 365 days; database purge routines strictly enforce this cutoff.
