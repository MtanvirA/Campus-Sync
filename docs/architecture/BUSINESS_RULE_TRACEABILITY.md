# Campus Sync — Business Rule Traceability Matrix (BR-01 through BR-15)

This document provides exact, verified code mapping for all 15 core business rules defined in the Campus Sync proposal, tracing each from the business requirement down to the service method, controller endpoint, database integrity constraint, and automated tests.

---

### BR-01: Teacher Confirmation Deadline (9:00 PM BST Prior to Class Day)
- **Requirement:** Class schedule confirmation must be submitted by the assigned teacher before 9:00 PM (Bangladesh Standard Time, UTC+6) on the day prior to the scheduled class day.
- **Service Implementation:** `ScheduleConfirmationService.ConfirmClassAsync`, `ScheduleConfirmationService.DeclineClassAsync`, `CampusCalendarService.IsPastConfirmationDeadline`.
- **Controller / Endpoint:** `TeacherController.ConfirmClass`, `TeacherController.DeclineClass` (`POST /Teacher/ConfirmClass`).
- **Database / Schema Enforcements:** `ClassConfirmations.Deadline`, `ClassConfirmations.ConfirmedAt`, `UQ_ClassConfirmations_Schedule_ClassDate`.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_01_Teacher_CanConfirmOwnClass_BeforeDeadline`
  - `SchedulingAndReservationTests.Test_02_Teacher_CannotConfirm_AfterDeadline`
  - `BackendHardeningAndValidationTests.Test_09_ScheduleConfirmation_DeadlineEnforcement`

---

### BR-02: Slot Auto-Release on Confirmation Expiration
- **Requirement:** Unconfirmed scheduled class slots are automatically transitioned to released state after the 9:00 PM confirmation deadline expires.
- **Service Implementation:** `ScheduleReleaseService.ExecuteAutomaticReleaseAsync`, `CampusCalendarService.GetConfirmationDeadline`.
- **Controller / Endpoint:** `AdminController.TriggerAutomaticRelease` (`POST /Admin/TriggerAutomaticRelease`).
- **Database / Schema Enforcements:** `ClassConfirmations.ConfirmationStatus = 'AutoReleased'`.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_03_AutomaticRelease_ReleasesUnconfirmedSlots`
  - `BackendHardeningAndValidationTests.Test_16_Idempotency_RerunningAutoReleaseDoesNotDuplicateRecords`

---

### BR-03: Slot Release upon Teacher Decline
- **Requirement:** If an assigned teacher explicitly declines a scheduled class, the schedule slot is immediately released and made available for reservation.
- **Service Implementation:** `ScheduleConfirmationService.DeclineClassAsync`.
- **Controller / Endpoint:** `TeacherController.DeclineClass` (`POST /Teacher/DeclineClass`).
- **Database / Schema Enforcements:** `ClassConfirmations.ConfirmationStatus = 'Declined'`.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_04_Teacher_DecliningClass_ReleasesSlotImmediately`

---

### BR-04: First-Come, First-Served Reservation of Released Slots
- **Requirement:** Released slots are open to any active teacher for reallocation on a strictly first-come, first-served basis.
- **Service Implementation:** `ReservationService.CreateReservationAsync`, `ReservationService.GetAvailableReleasedSlotsAsync`.
- **Controller / Endpoint:** `TeacherController.ReserveSlot` (`POST /Teacher/ReserveSlot`).
- **Database / Schema Enforcements:** `SlotReservations.ReservationStatus`, transaction lock with execution strategy.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_11_SameReleasedSlot_CannotBeReservedTwice`
  - `SchedulingAndReservationTests.Test_12_FirstComeFirstServed_Concurrency_Works`
  - `BackendHardeningAndValidationTests.Test_14_Concurrency_FirstComeFirstServedSlotReservationRace`

---

### BR-05: Teacher Conflict Prevention
- **Requirement:** A teacher cannot be scheduled or reserved for overlapping time periods across any classrooms or laboratories.
- **Service Implementation:** `ConflictDetectionService.CheckTeacherConflictAsync`.
- **Controller / Endpoint:** Invoked inside `ReservationService.CreateReservationAsync` and `AcademicService.CreateScheduleAsync`.
- **Database / Schema Enforcements:** Filtered unique indexes and interval overlap checks (`StartTime < requestedEnd AND EndTime > requestedStart`).
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_07_TeacherConflict_BlocksOverlappingReservation`
  - `SchedulingAndReservationTests.Test_08_TeacherConflict_BlocksOverlappingRoutineSchedule`

---

### BR-06: Room / Laboratory Double-Booking Prevention
- **Requirement:** A physical classroom or computing laboratory cannot accommodate more than one concurrent class session or reservation.
- **Service Implementation:** `ConflictDetectionService.CheckRoomConflictAsync`.
- **Controller / Endpoint:** Invoked inside `ReservationService.CreateReservationAsync` and `AcademicService.CreateScheduleAsync`.
- **Database / Schema Enforcements:** Room interval overlap checks against verified schedules and approved reservations.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_09_RoomConflict_BlocksOverlappingReservation`
  - `SchedulingAndReservationTests.Test_10_BackToBackClasses_Allowed`
  - `BackendHardeningAndValidationTests.Test_15_Concurrency_RoomDoubleBookingRace`

---

### BR-07: Reserving Teacher Offering Relationship
- **Requirement:** A teacher may only reserve a released slot on behalf of an active course offering assigned to that teacher.
- **Service Implementation:** `ReservationService.CreateReservationAsync` (validating `targetOffering.PrimaryTeacherId == teacher.TeacherId`).
- **Controller / Endpoint:** `TeacherController.ReserveSlot`.
- **Database / Schema Enforcements:** Foreign keys `SlotReservations.TargetOfferingId -> CourseOfferings.OfferingId`.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_06_Teacher_CanReserveReleasedSlot`
  - `SchedulingAndReservationTests.Test_17_InactiveTeacherOrOffering_CannotReserveSlot`

---

### BR-08: Class Representative (CR) Notice Publishing Boundary
- **Requirement:** A Class Representative may publish academic notices exclusively targeted to their own represented section; CRs cannot publish course-wide or department-level announcements.
- **Service Implementation:** `NoticeService.CreateNoticeAsync`.
- **Controller / Endpoint:** `CRController.CreateNotice` (`POST /CR/CreateNotice`).
- **Database / Schema Enforcements:** `Notices.Scope = 'Section'`, `Notices.SectionId = CR.SectionId`.
- **Automated Tests:**
  - `CourseWorkspaceTests.Test_07_CR_CanPublishSectionNotice`
  - `CourseWorkspaceTests.Test_08_CR_CannotPublishCourseWideNotice`
  - `BackendHardeningAndValidationTests.Test_07_CRNoticePublishingBoundary`

---

### BR-09: Course Workspace Enrollment Access Boundary
- **Requirement:** Access to course workspace resources, notices, and assignments is restricted to enrolled students, assigned teachers, and course administrators.
- **Service Implementation:** `CourseAccessService.VerifyAccessAsync`.
- **Controller / Endpoint:** Filter applied in `CourseWorkspaceController`, `ResourceController`, `AssignmentController`.
- **Database / Schema Enforcements:** `CourseEnrollments (StudentId, OfferingId, Status = 'Active')`.
- **Automated Tests:**
  - `CourseWorkspaceTests.Test_01_EnrolledStudent_CanAccessWorkspace`
  - `CourseWorkspaceTests.Test_02_NonEnrolledStudent_ForbiddenFromWorkspace`
  - `BackendHardeningAndValidationTests.Test_06_CourseWorkspaceAccessControl`

---

### BR-10: Automated Notification on Schedule State Transitions
- **Requirement:** Any state mutation affecting scheduled classes (confirmation, cancellation, automatic release, or reservation) must emit automated notifications to enrolled students and relevant faculty.
- **Service Implementation:** `NotificationService.CreateNotificationAsync`, `NotificationService.CreateBulkNotificationsAsync`.
- **Controller / Endpoint:** Triggered in `ScheduleConfirmationService`, `ScheduleReleaseService`, `ReservationService`.
- **Database / Schema Enforcements:** `dbo.Notifications (UserId, Title, Message, Type, IsRead)`.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_13_Notifications_AreCreated_DuringWorkflow`
  - `CourseWorkspaceTests.Test_17_NoticePublication_CreatesNotifications`
  - `BackendHardeningAndValidationTests.Test_10_NotificationWorkflowAndReadStatus`

---

### BR-11: Assignment Submission Deadline Enforcement
- **Requirement:** Assignment submissions are strictly accepted only before the established due date/time unless an authorized extension is recorded.
- **Service Implementation:** `AssignmentSubmissionService.SubmitAssignmentAsync`.
- **Controller / Endpoint:** `StudentController.SubmitAssignment` (`POST /Student/SubmitAssignment`).
- **Database / Schema Enforcements:** `AssignmentSubmissions.SubmittedAt <= Assignments.Deadline`.
- **Automated Tests:**
  - `CourseWorkspaceTests.Test_11_Student_CanSubmitAssignment_BeforeDeadline`
  - `CourseWorkspaceTests.Test_12_Student_CannotSubmitAssignment_AfterDeadline_WithoutExtension`
  - `BackendHardeningAndValidationTests.Test_08_AssignmentSubmission_DeadlineEnforcement`

---

### BR-12: Authorized Assignment Submission Extensions
- **Requirement:** An assigned course teacher or administrator may grant an individualized submission extension to an enrolled student, extending the valid submission window.
- **Service Implementation:** `AssignmentSubmissionService.GrantExtensionAsync`.
- **Controller / Endpoint:** `TeacherController.GrantExtension` (`POST /Teacher/GrantExtension`).
- **Database / Schema Enforcements:** `AssignmentExtensions (AssignmentId, StudentId, ExtendedDeadline, GrantedByUserId)`.
- **Automated Tests:**
  - `CourseWorkspaceTests.Test_13_Teacher_CanGrantExtension`
  - `CourseWorkspaceTests.Test_14_Student_CanSubmitWithActiveExtension`

---

### BR-13: Student Assignment Resubmission Before Deadline
- **Requirement:** A student may resubmit an assignment multiple times prior to the deadline; subsequent submissions update the existing submission record idempotently without creating duplicate rows.
- **Service Implementation:** `AssignmentSubmissionService.SubmitAssignmentAsync`.
- **Controller / Endpoint:** `StudentController.SubmitAssignment`.
- **Database / Schema Enforcements:** `UQ_AssignmentSubmissions_Assignment_Student (AssignmentId, StudentId)`.
- **Automated Tests:**
  - `CourseWorkspaceTests.Test_15_Student_CanResubmitBeforeDeadline`
  - `BackendHardeningAndValidationTests.Test_17_Idempotency_SubmittingAssignmentTwiceUpdatesExistingRecord`

---

### BR-14: Active Semester Boundary Enforcement
- **Requirement:** Academic mutations, class confirmations, and slot reservations can only occur under currently active semesters.
- **Service Implementation:** `SemesterService`, `ScheduleConfirmationService.ConfirmClassAsync`, `ReservationService.CreateReservationAsync`.
- **Controller / Endpoint:** `AdminController.SetActiveSemester`, `TeacherController.ConfirmClass`.
- **Database / Schema Enforcements:** `Semesters.IsActive`, check constraint / business guard in services.
- **Automated Tests:**
  - `AcademicManagementTests.Test_03_ActivateSemester_DeactivatesPreviousSemesters`
  - `SchedulingAndReservationTests.Test_16_InactiveSemester_BlocksClassConfirmation`
  - `BackendHardeningAndValidationTests.Test_11_ActiveSemesterIntegrityConstraint`

---

### BR-15: Comprehensive Audit Logging & Retention Policy
- **Requirement:** All administrative mutations, security modifications, academic alterations, schedule state transitions, and workspace modifications must be immutably recorded in the audit trail and retained for at least one full academic year (365 days).
- **Service Implementation:** `AuditService.LogEventAsync`, `AuditService.PurgeAuditLogsOlderThanOneYearAsync` (enforcing minimum 365-day cutoff).
- **Controller / Endpoint:** `AdminController.PurgeAuditLogs` (`POST /Admin/PurgeAuditLogs`).
- **Database / Schema Enforcements:** `dbo.AuditLogs (LogId, ActorUserId, ActorName, Role, Action, Category, EntityName, Timestamp, Details)`.
- **Automated Tests:**
  - `SchedulingAndReservationTests.Test_14_AuditRecords_AreCreated_DuringWorkflow`
  - `CourseWorkspaceTests.Test_19_ResourceAndAssignmentMutations_CreateAuditLogs`
  - `BackendHardeningAndValidationTests.Test_05_AuditService_EnforcesOneYearRetentionPolicy`
