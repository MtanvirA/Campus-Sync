# Campus Sync — Backend Business Rules & Concurrency Architecture
**Phase 2B: Specification of Transactional Boundaries and Application Responsibilities**  
**Department of Computer Science and Engineering, Patuakhali Science and Technology University (PSTU)**

---

## 1. Overview
While Microsoft SQL Server enforces referential integrity, domain check constraints, and filtered unique indexes, mission-critical workflows such as the **Dynamic Schedule Confirmation System (9:00 PM cutoff)**, **First-Come, First-Served (FCFS) slot reservations**, and **multi-entity authorization scopes** require deliberate backend transactional coordination.

This document defines the exact database vs. backend architectural boundary for all 12 key system workflows.

---

## 2. Detailed Rule Specifications

### Rule 1: Teacher Schedule Confirmation & 9:00 PM Cutoff
- **Rule Statement (BR-01)**: Instructors must confirm or decline scheduled classes for the following calendar day prior to 9:00 PM (21:00:00 local time).
- **Database Support**:
  - `ClassConfirmations` table with column `Deadline DATETIME2(3)`.
  - `CK_ClassConfirmations_Status` restricts status to `'Pending'`, `'Confirmed'`, `'Declined'`, `'AutoReleased'`.
  - `UQ_ClassConfirmations_Schedule_ClassDate` guarantees a single confirmation per class date.
- **Backend Responsibility**:
  - Upon teacher submission, verify `CurrentDateTime <= Confirmation.Deadline`.
  - Reject confirmation/decline attempts if current time is past 21:00:00.
  - Update `ConfirmationStatus` to `'Confirmed'` or `'Declined'` and record `ConfirmedAt = DateTime.UtcNow`.
  - Publish notification to enrolled students.
- **Transaction Required?**: Yes (`IsolationLevel.ReadCommitted`).
- **Relevant Tables**: `ClassConfirmations`, `ClassSchedules`, `Notifications`, `AuditLogs`.

---

### Rule 2: Automatic Schedule Release Past 9:00 PM
- **Rule Statement (BR-02)**: Unconfirmed classes remaining in `'Pending'` state after 9:00 PM are automatically surrendered and released to the departmental inventory.
- **Database Support**:
  - View `vw_AvailableReleasedSlots` and candidate query in `07_test_queries.sql` identify unconfirmed classes where `CurrentTime > Deadline`.
- **Backend Responsibility**:
  - A scheduled background worker (`IHostedService` or Hangfire recurring job) executes every evening at 21:00 BST.
  - Fetches all pending confirmation records for tomorrow's date.
  - Updates status to `'AutoReleased'` in batch.
  - Emits real-time notifications to affected students and eligible department faculty.
  - Logs `RELEASE_SLOT` audit events.
- **Transaction Required?**: Yes (Batch transaction with `IsolationLevel.ReadCommitted`).
- **Relevant Tables**: `ClassConfirmations`, `ClassSchedules`, `Notifications`, `AuditLogs`.

---

### Rule 3: First-Come, First-Served (FCFS) Slot Reservation
- **Rule Statement (BR-04)**: Released slots are available on a strict first-come, first-served basis. Two instructors cannot simultaneously reserve the same surrendered slot.
- **Database Support**:
  - Filtered unique index `UQ_SlotReservations_Room_Date_Slot_Active` on `(RoomId, ClassDate, SlotNumber)` WHERE `ReservationStatus IN ('Pending', 'Reserved')`.
  - Filtered unique index `UQ_SlotReservations_Teacher_Date_Slot_Active` on `(ReservingTeacherId, ClassDate, SlotNumber)`.
- **Backend Responsibility**:
  - Open an explicit database transaction using `UPDLOCK` row locks to serialize concurrent attempts:
    ```sql
    SELECT ConfirmationId 
    FROM ClassConfirmations WITH (UPDLOCK, ROWLOCK) 
    WHERE ScheduleId = @ScheduleId AND ClassDate = @ClassDate AND ConfirmationStatus IN ('Declined', 'AutoReleased');
    ```
  - Verify that no active reservation exists in `SlotReservations` for that schedule and date.
  - Validate teacher eligibility and lack of overlapping classes.
  - Insert new `SlotReservations` record and commit.
- **Transaction Required?**: Yes (`IsolationLevel.ReadCommitted` with explicit `UPDLOCK` row locks).
- **Relevant Tables**: `ClassConfirmations`, `SlotReservations`, `ClassSchedules`, `Notifications`, `AuditLogs`.

---

### Rule 4: Teacher Schedule Conflict Detection
- **Rule Statement (BR-05)**: An instructor cannot reserve a released slot that overlaps with their existing master routine class or an existing active reservation.
- **Database Support**:
  - `UQ_ClassSchedules_Day_Slot_Teacher` prevents routine collisions.
  - `UQ_SlotReservations_Teacher_Date_Slot_Active` prevents duplicate reservation collisions.
  - Covering index `IX_ClassSchedules_Teacher_Day_Slot`.
- **Backend Responsibility**:
  - Pre-reservation validation query checks:
    1. Does teacher have a routine class on `(DayOfWeek, SlotNumber)`?
    2. Does teacher hold an active reservation on `(ClassDate, SlotNumber)`?
  - Overlap condition: `(RequestedStart < ExistingEnd) AND (RequestedEnd > ExistingStart)`.
  - Rejects reservation with clear conflict details (course and room).
- **Transaction Required?**: Evaluated within the reservation transaction.
- **Relevant Tables**: `ClassSchedules`, `SlotReservations`.

---

### Rule 5: Room Double-Booking Validation
- **Rule Statement (BR-06)**: A classroom or laboratory cannot be double-booked for the same date and time.
- **Database Support**:
  - `UQ_ClassSchedules_Day_Slot_Room` in master routine.
  - Filtered unique index `UQ_SlotReservations_Room_Date_Slot_Active` on `SlotReservations`.
  - Covering index `IX_ClassSchedules_Room_Day_Slot`.
- **Backend Responsibility**:
  - Validates that the requested room is not occupied by another active course session or maintenance hold.
  - Database unique index serves as the hard atomic backstop against concurrency race conditions.
- **Transaction Required?**: Evaluated within the reservation transaction.
- **Relevant Tables**: `Rooms`, `ClassSchedules`, `SlotReservations`.

---

### Rule 6: Active Semester Scheduling Context
- **Rule Statement (BR-14)**: Courses and schedules can only be activated under an active academic semester.
- **Database Support**:
  - `Semesters.IsActive` column with `CK_Semesters_Dates`.
  - Foreign key linkage from `CourseOfferings` and `Sections` to `Semesters`.
- **Backend Responsibility**:
  - Before creating new `CourseOffering` or publishing a `ClassSchedule`, verify that `Semester.IsActive == true`.
  - When archiving a semester (`IsActive = 0`), prevent modifications to past routine records.
- **Transaction Required?**: No (Standard transactional write for offering creation).
- **Relevant Tables**: `Semesters`, `CourseOfferings`, `ClassSchedules`.

---

### Rule 7: Class Representative Notice Scope Authorization
- **Rule Statement (BR-08)**: A Class Representative (CR) may publish notices strictly for their own represented section.
- **Database Support**:
  - `Sections.ClassRepresentativeUserId` foreign key links CR user to section.
  - `Notices.AuthorRole` CHECK constraint restricts authoring to `'admin'`, `'teacher'`, `'cr'`.
  - `Notices.SectionId` foreign key.
- **Backend Responsibility**:
  - If current user has role `'cr'`, verify that `Sections.ClassRepresentativeUserId == CurrentUserId`.
  - Enforce `Notice.AudienceScope = 'Section'` and `Notice.SectionId = UserRepresentedSectionId`.
  - Reject requests targeting other sections or departmental broadcast without admin privileges.
- **Transaction Required?**: No.
- **Relevant Tables**: `Sections`, `Notices`, `Users`.

---

### Rule 8: Student Enrollment Data Isolation
- **Rule Statement (BR-09)**: Students can access only schedules, notices, course resources, and assignments for courses in which they are actively enrolled.
- **Database Support**:
  - `CourseEnrollments` table with unique constraint `UQ_CourseEnrollments_Student_Offering`.
  - Foreign keys linking assignments, resources, and schedules to `CourseOfferings`.
- **Backend Responsibility**:
  - All student queries (e.g., student dashboard, course workspace, timetable) automatically filter by inner-joining `CourseEnrollments` on `CurrentStudentId` and `Status = 'Enrolled'`.
  - Direct URL access to unenrolled course materials returns HTTP 403 Forbidden.
- **Transaction Required?**: No (Query scoping pattern).
- **Relevant Tables**: `CourseEnrollments`, `CourseOfferings`, `CourseResources`, `Assignments`, `ClassSchedules`.

---

### Rule 9: Assignment Deadlines & Extension Enforcement
- **Rule Statement (BR-11)**: Late assignment submissions are rejected or flagged as late unless an approved extension exists for that student.
- **Database Support**:
  - `Assignments.Deadline DATETIME2(3)`.
  - `AssignmentExtensions` table tracking `ExtendedDeadline` and `GrantedByTeacherId`.
  - `UQ_AssignmentSubmissions_Assignment_Student` restricts students to one submission record.
- **Backend Responsibility**:
  - Upon submission upload, check if student has a record in `AssignmentExtensions`.
  - Effective deadline = `Extension?.ExtendedDeadline ?? Assignment.Deadline`.
  - If `CurrentTime <= EffectiveDeadline`, set `IsLate = 0`.
  - If `CurrentTime > EffectiveDeadline`, either reject submission or set `IsLate = 1` based on course configuration.
- **Transaction Required?**: Yes (`IsolationLevel.ReadCommitted`).
- **Relevant Tables**: `Assignments`, `AssignmentExtensions`, `AssignmentSubmissions`.

---

### Rule 10: Course Resource Ownership & Modification
- **Rule Statement (BR-12)**: Only the uploading instructor or an Administrator can modify or delete an uploaded course resource.
- **Database Support**:
  - `CourseResources.UploadedByUserId` foreign key links resource to original uploader.
- **Backend Responsibility**:
  - On delete/replace request:
    - Allow if `CurrentUser.Role == "admin"`.
    - Allow if `CurrentUser.UserId == resource.UploadedByUserId`.
    - Otherwise, reject with HTTP 403 Forbidden.
- **Transaction Required?**: No.
- **Relevant Tables**: `CourseResources`, `Users`.

---

### Rule 11: System-Wide Event Notification Dispatch
- **Rule Statement (BR-10)**: Dynamic schedule confirmation, decline, release, reservation, and academic notices generate structured user notifications.
- **Database Support**:
  - `Notifications` table with index `IX_Notifications_User_Read_Date`.
  - Tracks `RelatedEntityType` and `RelatedEntityId`.
- **Backend Responsibility**:
  - Uses EF Core SaveChanges interceptors or MediatR domain event handlers (e.g., `ScheduleConfirmedEvent`, `SlotReservedEvent`).
  - Resolves target recipient user IDs (e.g., enrolled students of the section, department faculty).
  - Bulk-inserts `Notification` records and triggers SignalR real-time hub broadcasts.
- **Transaction Required?**: Enclosed in originating business transaction or post-commit event queue.
- **Relevant Tables**: `Notifications`, `Users`.

---

### Rule 12: Institutional Audit Log Retention
- **Rule Statement (BR-15)**: Security, scheduling, reservation, and grading actions must be immutably recorded and retained for at least one academic year.
- **Database Support**:
  - `AuditLogs` table with `ON DELETE SET NULL` on `ActorUserId` (preserving history when users are deactivated).
  - Indexes `IX_AuditLogs_Timestamp` and `IX_AuditLogs_Category_Date`.
- **Backend Responsibility**:
  - Structured logging middleware and application service hooks intercept key actions.
  - Inserts audit rows capturing Actor, Role, Category, EntityType, EntityId, Action, and JSON details.
  - Retention policy prohibits automatic deletion of records younger than 365 days.
- **Transaction Required?**: Logged within the ambient business transaction or via asynchronous audit queue.
- **Relevant Tables**: `AuditLogs`.
