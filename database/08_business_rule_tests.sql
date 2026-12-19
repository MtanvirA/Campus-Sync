-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE VALIDATION
-- Script 08: Comprehensive Business Rule Testing & Edge Case Scenarios
-- Domain: PSTU CSE Department (4th Semester Context)
-- Target: Microsoft SQL Server 2019 / 2022 / 2025
-- ============================================================================

USE CampusSyncDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

PRINT '============================================================================';
PRINT 'CAMPUS SYNC — SCRIPT 08: EXECUTING BUSINESS RULE VERIFICATION SUITE';
PRINT '============================================================================';
GO

-- ============================================================================
-- BR-01: TEACHER SCHEDULE CONFIRMATION DEADLINE (9:00 PM CUTOFF)
-- Tests: Identification of tomorrow''s classes, teacher ownership, confirmation
-- status (Pending, Confirmed, Declined), and independent teacher states.
-- ============================================================================
PRINT '--- [BR-01] TEACHER SCHEDULE CONFIRMATION (INDEPENDENT TEACHER STATES) ---';

DECLARE @Tomorrow DATE = CAST(DATEADD(DAY, 1, SYSUTCDATETIME()) AS DATE);
DECLARE @TomorrowDOW TINYINT = DATEPART(WEEKDAY, DATEADD(DAY, 1, SYSUTCDATETIME()));

SELECT 
    t.TeacherId,
    u.FullName AS TeacherName,
    cs.ScheduleId,
    @Tomorrow AS ClassDate,
    cs.DayName,
    ts.Label AS Period,
    ts.StartTime,
    c.CourseCode,
    sec.SectionName,
    r.RoomNumber,
    ISNULL(cc.ConfirmationStatus, 'Pending') AS CurrentStatus,
    ISNULL(cc.Deadline, CAST(CONCAT(CONVERT(VARCHAR(10), SYSUTCDATETIME(), 120), ' 21:00:00.000') AS DATETIME2(3))) AS CutoffDeadline
FROM ClassSchedules cs
INNER JOIN Teachers t ON cs.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
LEFT JOIN ClassConfirmations cc 
    ON cs.ScheduleId = cc.ScheduleId AND cc.ClassDate = @Tomorrow
WHERE cs.DayOfWeek = @TomorrowDOW
ORDER BY t.TeacherId, ts.SlotNumber;
GO

-- ============================================================================
-- BR-02: AUTOMATIC RELEASE DETECTION
-- Tests: Identifying classes scheduled for tomorrow that remain 'Pending'
-- after the 9:00 PM (21:00:00) deadline has expired.
-- ============================================================================
PRINT '--- [BR-02] AUTOMATIC RELEASE CANDIDATE QUERY ---';

DECLARE @SimulatedCurrentTime DATETIME2(3) = CAST(CONCAT(CONVERT(VARCHAR(10), SYSUTCDATETIME(), 120), ' 21:30:00.000') AS DATETIME2(3));
DECLARE @TargetClassDate DATE = CAST(DATEADD(DAY, 1, SYSUTCDATETIME()) AS DATE);
DECLARE @TargetDOW TINYINT = DATEPART(WEEKDAY, DATEADD(DAY, 1, SYSUTCDATETIME()));

SELECT 
    cs.ScheduleId,
    @TargetClassDate AS ClassDate,
    c.CourseCode,
    c.CourseTitle,
    sec.SectionName,
    r.RoomNumber,
    u.FullName AS AssignedTeacher,
    ts.Label AS SlotLabel,
    'AutoRelease Required' AS ActionRequired,
    @SimulatedCurrentTime AS CurrentSimulatedTime,
    CAST(CONCAT(CONVERT(VARCHAR(10), SYSUTCDATETIME(), 120), ' 21:00:00.000') AS DATETIME2(3)) AS CutoffThreshold
FROM ClassSchedules cs
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
INNER JOIN Teachers t ON cs.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
LEFT JOIN ClassConfirmations cc 
    ON cs.ScheduleId = cc.ScheduleId AND cc.ClassDate = @TargetClassDate
WHERE cs.DayOfWeek = @TargetDOW
  AND (cc.ConfirmationId IS NULL OR cc.ConfirmationStatus = 'Pending')
  AND @SimulatedCurrentTime > CAST(CONCAT(CONVERT(VARCHAR(10), SYSUTCDATETIME(), 120), ' 21:00:00.000') AS DATETIME2(3));
GO

-- ============================================================================
-- BR-03: RELEASED SLOT AVAILABILITY INVENTORY
-- Tests: Querying available released slots via view vw_AvailableReleasedSlots.
-- Ensures that slots surrendered via 'Declined' or 'AutoReleased' are visible,
-- while already reserved slots are excluded.
-- ============================================================================
PRINT '--- [BR-03] AVAILABLE RELEASED SLOTS INVENTORY ---';

SELECT 
    v.ConfirmationId,
    v.ClassDate,
    v.DayName,
    v.TimeSlotLabel,
    v.StartTime,
    v.EndTime,
    v.RoomNumber,
    v.RoomType,
    v.OriginalCourseCode,
    v.OriginalSectionName,
    v.OriginalTeacherName,
    v.ReleaseReason,
    v.ReleasedAt
FROM vw_AvailableReleasedSlots v
ORDER BY v.ClassDate, v.StartTime;
GO

-- ============================================================================
-- BR-04: FIRST-COME-FIRST-SERVED (FCFS) RESERVATION ENFORCEMENT
-- Tests: Attempting to insert a duplicate active reservation for the exact same
-- room, date, and slot. The filtered unique index must block the second attempt!
-- ============================================================================
PRINT '--- [BR-04] FCFS RESERVATION CONCURRENCY INTEGRITY ---';

DECLARE @TestDate DATE = CAST(DATEADD(DAY, 1, SYSUTCDATETIME()) AS DATE);

BEGIN TRY
    -- Attempt to insert a second active reservation for CR-301 on the same date/slot
    -- (SlotReservations already has ReservationId=1 for CR-301 on @TomorrowDate, Slot 2)
    INSERT INTO SlotReservations (
        OriginalScheduleId, ClassDate, SlotNumber, RoomId, 
        ReservingTeacherId, TargetOfferingId, Purpose, ReservationStatus, ReservedAt
    )
    VALUES (
        5, @TestDate, 2, 2, 
        3, 3, 'Second concurrent reservation attempt (Should Fail)', 'Reserved', SYSUTCDATETIME()
    );
    PRINT 'TEST FAILED: Duplicate active reservation was permitted!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Database blocked duplicate reservation (Error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE(), ')');
END CATCH;
GO

-- ============================================================================
-- BR-05: TEACHER SCHEDULE OVERLAP & CONFLICT DETECTION
-- Tests mathematical overlap formula: RequestedStart < ExistingEnd AND RequestedEnd > ExistingStart
-- Boundary tests:
-- 1. 10:00-11:00 vs 10:30-11:30 -> OVERLAP (CONFLICT)
-- 2. 10:00-11:00 vs 09:00-10:00 -> NO OVERLAP (Adjacent)
-- 3. 10:00-11:00 vs 11:00-12:00 -> NO OVERLAP (Adjacent)
-- 4. 10:00-11:00 vs 09:30-11:30 -> OVERLAP (Encloses)
-- ============================================================================
PRINT '--- [BR-05] TEACHER TIME OVERLAP FORMULA & BOUNDARY TESTS ---';

-- Test table-variable simulating intervals
DECLARE @Intervals TABLE (
    Scenario NVARCHAR(60),
    ExistingStart TIME(0),
    ExistingEnd TIME(0),
    RequestedStart TIME(0),
    RequestedEnd TIME(0),
    ExpectedResult NVARCHAR(20)
);

INSERT INTO @Intervals VALUES
('Partial Overlap (Late start)',   '10:00:00', '11:00:00', '10:30:00', '11:30:00', 'CONFLICT'),
('Adjacent Preceding (No overlap)','10:00:00', '11:00:00', '09:00:00', '10:00:00', 'NO OVERLAP'),
('Adjacent Succeeding (No overlap)','10:00:00', '11:00:00', '11:00:00', '12:00:00', 'NO OVERLAP'),
('Enclosing Interval (Full overlap)','10:00:00', '11:00:00', '09:30:00', '11:30:00', 'CONFLICT');

SELECT 
    Scenario,
    ExistingStart,
    ExistingEnd,
    RequestedStart,
    RequestedEnd,
    ExpectedResult,
    CASE 
        WHEN (RequestedStart < ExistingEnd AND RequestedEnd > ExistingStart)
        THEN 'CONFLICT'
        ELSE 'NO OVERLAP'
    END AS ComputedResult,
    CASE 
        WHEN (CASE WHEN (RequestedStart < ExistingEnd AND RequestedEnd > ExistingStart) THEN 'CONFLICT' ELSE 'NO OVERLAP' END) = ExpectedResult
        THEN 'VERIFIED PASS'
        ELSE 'VERIFIED FAIL'
    END AS VerificationStatus
FROM @Intervals;
GO

-- ============================================================================
-- BR-06: ROOM DOUBLE BOOKING DETECTION
-- Tests: Detecting room conflicts across routine schedules and active reservations.
-- Room A (10:00-11:00) vs (10:30-11:30) => CONFLICT
-- Room A (10:00-11:00) vs (11:00-12:00) => NO OVERLAP
-- Room B (10:00-11:00) vs Room A (10:30-11:30) => NO CONFLICT
-- ============================================================================
PRINT '--- [BR-06] ROOM DOUBLE BOOKING SIMULATION ---';

DECLARE @TestRoom1 INT = 1; -- Room 204
DECLARE @TestRoom2 INT = 2; -- CR-301

DECLARE @RoomScenarios TABLE (
    Scenario NVARCHAR(60),
    ExistingRoomId INT,
    ExistingStart TIME(0),
    ExistingEnd TIME(0),
    RequestedRoomId INT,
    RequestedStart TIME(0),
    RequestedEnd TIME(0),
    ExpectedResult NVARCHAR(20)
);

INSERT INTO @RoomScenarios VALUES
('Same Room Overlap',       @TestRoom1, '10:00:00', '11:00:00', @TestRoom1, '10:30:00', '11:30:00', 'CONFLICT'),
('Same Room Adjacent',      @TestRoom1, '10:00:00', '11:00:00', @TestRoom1, '11:00:00', '12:00:00', 'NO OVERLAP'),
('Different Room Same Time',@TestRoom1, '10:00:00', '11:00:00', @TestRoom2, '10:30:00', '11:30:00', 'NO CONFLICT');

SELECT 
    Scenario,
    ExistingRoomId,
    RequestedRoomId,
    ExpectedResult,
    CASE 
        WHEN ExistingRoomId <> RequestedRoomId THEN 'NO CONFLICT'
        WHEN (RequestedStart < ExistingEnd AND RequestedEnd > ExistingStart) THEN 'CONFLICT'
        ELSE 'NO OVERLAP'
    END AS ComputedResult,
    CASE 
        WHEN (
            CASE 
                WHEN ExistingRoomId <> RequestedRoomId THEN 'NO CONFLICT'
                WHEN (RequestedStart < ExistingEnd AND RequestedEnd > ExistingStart) THEN 'CONFLICT'
                ELSE 'NO OVERLAP'
            END
        ) = ExpectedResult THEN 'VERIFIED PASS' ELSE 'VERIFIED FAIL'
    END AS VerificationStatus
FROM @RoomScenarios;
GO

-- ============================================================================
-- BR-07: ADMINISTRATIVE RECORD MANAGEMENT
-- Tests: Verifying that Administrator can query and manage all master entities
-- (Users, Teachers, Students, Courses, Rooms, Offerings).
-- ============================================================================
PRINT '--- [BR-07] ADMINISTRATIVE ENTITY AUDIT ---';

SELECT 
    'Users' AS Entity, COUNT(*) AS RecordCount FROM Users
UNION ALL
SELECT 'Teachers', COUNT(*) FROM Teachers
UNION ALL
SELECT 'Students', COUNT(*) FROM Students
UNION ALL
SELECT 'Courses', COUNT(*) FROM Courses
UNION ALL
SELECT 'CourseOfferings', COUNT(*) FROM CourseOfferings
UNION ALL
SELECT 'Rooms', COUNT(*) FROM Rooms;
GO

-- ============================================================================
-- BR-08: CLASS REPRESENTATIVE NOTICE SCOPE
-- Tests: CR belongs to Section A. Notice published for Section A is VALID.
-- Querying whether a notice target section matches the author's represented section.
-- ============================================================================
PRINT '--- [BR-08] CR NOTICE SECTION SCOPE VALIDATION ---';

SELECT 
    n.NoticeId,
    u.FullName AS AuthorName,
    u.Role AS AuthorRole,
    crSec.SectionName AS AuthorRepresentedSection,
    n.AudienceScope,
    targetSec.SectionName AS TargetNoticeSection,
    CASE 
        WHEN u.Role = 'cr' AND n.AudienceScope = 'Section' AND n.SectionId = crSec.SectionId 
        THEN 'VALID SECTION NOTICE'
        WHEN u.Role = 'cr' AND n.AudienceScope = 'Section' AND n.SectionId <> crSec.SectionId 
        THEN 'INVALID: OUT OF SCOPE'
        ELSE 'AUTHORIZED'
    END AS ScopeValidationStatus
FROM Notices n
INNER JOIN Users u ON n.AuthorUserId = u.UserId
LEFT JOIN Sections targetSec ON n.SectionId = targetSec.SectionId
LEFT JOIN Sections crSec ON u.UserId = crSec.ClassRepresentativeUserId
WHERE u.Role = 'cr';
GO

-- ============================================================================
-- BR-09: STUDENT ENROLLMENT SCOPED ACCESS
-- Tests: Student Nafis Ahmed (StudentId = 1, Section A) retrieves ONLY
-- Course Offerings, Assignments, and Resources in which he is enrolled.
-- ============================================================================
PRINT '--- [BR-09] STUDENT SCOPED ACCESS (SECTION A vs SECTION B ISOLATION) ---';

DECLARE @NafisStudentId INT = 1;

-- Verify enrolled courses accessible to Nafis
SELECT 
    'Authorized Enrolled Course' AS AccessType,
    c.CourseCode,
    c.CourseTitle,
    sec.SectionName,
    u.FullName AS Instructor
FROM CourseEnrollments ce
INNER JOIN CourseOfferings co ON ce.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Teachers t ON co.PrimaryTeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
WHERE ce.StudentId = @NafisStudentId

UNION ALL

-- Verify Section B offerings (OfferingId 6, 7) are NOT accessible
SELECT 
    'Unenrolled Restricted Course' AS AccessType,
    c.CourseCode,
    c.CourseTitle,
    sec.SectionName,
    u.FullName AS Instructor
FROM CourseOfferings co
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Teachers t ON co.PrimaryTeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
WHERE co.SectionId = 2 -- Section B
  AND NOT EXISTS (
      SELECT 1 FROM CourseEnrollments ce 
      WHERE ce.OfferingId = co.OfferingId AND ce.StudentId = @NafisStudentId
  );
GO

-- ============================================================================
-- BR-10: NOTIFICATION GENERATION SUPPORT
-- Tests: Querying notifications across all major operational categories
-- (Schedule, Reservation, Notice, Assignment).
-- ============================================================================
PRINT '--- [BR-10] MULTI-ROLE NOTIFICATION COVERAGE ---';

SELECT 
    n.NotificationId,
    u.FullName AS RecipientName,
    u.Role AS RecipientRole,
    n.Category,
    n.Type,
    n.Title,
    n.RelatedEntityType,
    n.RelatedEntityId,
    n.IsRead,
    n.CreatedAt
FROM Notifications n
INNER JOIN Users u ON n.UserId = u.UserId
ORDER BY n.CreatedAt DESC;
GO

-- ============================================================================
-- BR-11: ASSIGNMENT DEADLINES & EXTENSION EVALUATION
-- Tests: On-time vs Late submission calculation, taking into account approved
-- medical extensions in AssignmentExtensions.
-- ============================================================================
PRINT '--- [BR-11] ASSIGNMENT SUBMISSION & EXTENSION EVALUATION ---';

SELECT 
    sub.SubmissionId,
    a.Title AS AssignmentTitle,
    u.FullName AS StudentName,
    a.Deadline AS OriginalDeadline,
    ext.ExtendedDeadline,
    sub.SubmittedAt,
    CASE 
        WHEN ext.ExtendedDeadline IS NOT NULL AND sub.SubmittedAt <= ext.ExtendedDeadline THEN 0
        WHEN ext.ExtendedDeadline IS NULL AND sub.SubmittedAt <= a.Deadline THEN 0
        ELSE 1
    END AS CalculatedIsLate,
    sub.IsLate AS StoredIsLate,
    CASE 
        WHEN ext.ExtendedDeadline IS NOT NULL THEN 'Approved Extension Applied'
        ELSE 'Standard Deadline'
    END AS PolicyApplied
FROM AssignmentSubmissions sub
INNER JOIN Assignments a ON sub.AssignmentId = a.AssignmentId
INNER JOIN Students s ON sub.StudentId = s.StudentId
INNER JOIN Users u ON s.UserId = u.UserId
LEFT JOIN AssignmentExtensions ext ON sub.ExtensionId = ext.ExtensionId;
GO

-- ============================================================================
-- BR-12: COURSE RESOURCE OWNERSHIP & AUTHORIZATION
-- Tests: Verifying that each uploaded resource tracks UploadedByUserId and that
-- ownership matches the offering's instructor.
-- ============================================================================
PRINT '--- [BR-12] RESOURCE OWNERSHIP VERIFICATION ---';

SELECT 
    cr.ResourceId,
    cr.Title,
    c.CourseCode,
    sec.SectionName,
    uploader.FullName AS UploaderName,
    uploader.Role AS UploaderRole,
    instructorUser.FullName AS PrimaryInstructorName,
    CASE 
        WHEN cr.UploadedByUserId = instructorUser.UserId THEN 'Authorized: Course Instructor'
        WHEN uploader.Role = 'admin' THEN 'Authorized: Administrator'
        ELSE 'Unauthorized'
    END AS AuthorizationStatus
FROM CourseResources cr
INNER JOIN CourseOfferings co ON cr.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Users uploader ON cr.UploadedByUserId = uploader.UserId
INNER JOIN Teachers instructor ON co.PrimaryTeacherId = instructor.TeacherId
INNER JOIN Users instructorUser ON instructor.UserId = instructorUser.UserId;
GO

-- ============================================================================
-- BR-13: AUTHENTICATION & USER ROLE INTEGRITY
-- Tests: Verifying non-plaintext password hashes, role values, and active flags.
-- ============================================================================
PRINT '--- [BR-13] AUTHENTICATION & USER ROLE INTEGRITY ---';

SELECT 
    u.UserId,
    u.Email,
    u.FullName,
    u.Role,
    u.IsActive,
    CASE 
        WHEN LEN(u.PasswordHash) >= 30 AND u.PasswordHash LIKE 'AQAAAA%' 
        THEN 'SECURE_HASH_FORMAT' 
        ELSE 'INSECURE_PLAINTEXT_WARNING' 
    END AS PasswordSecurityAssessment
FROM Users u;
GO

-- ============================================================================
-- BR-14: ACTIVE SEMESTER SCHEDULING ENFORCEMENT
-- Tests: Verifying that CourseOfferings and ClassSchedules only map to Semesters
-- where IsActive = 1.
-- ============================================================================
PRINT '--- [BR-14] ACTIVE SEMESTER CONTEXT VALIDATION ---';

SELECT 
    co.OfferingId,
    c.CourseCode,
    sem.Title AS SemesterTitle,
    sem.AcademicYear,
    sem.IsActive AS SemesterIsActive,
    CASE 
        WHEN sem.IsActive = 1 THEN 'ELIGIBLE FOR SCHEDULING'
        ELSE 'BLOCKED: INACTIVE SEMESTER'
    END AS SchedulingEligibility
FROM CourseOfferings co
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Semesters sem ON co.SemesterId = sem.SemesterId;
GO

-- ============================================================================
-- BR-15: AUDIT LOG RETENTION & QUERYING
-- Tests: Querying audit log records across time windows (Last 30 Days, Last 1 Year)
-- ============================================================================
PRINT '--- [BR-15] AUDIT LOG TIME WINDOW QUERIES ---';

-- Query 1: Last 30 Days
SELECT 'Last 30 Days' AS TimeWindow, COUNT(*) AS EventCount
FROM AuditLogs
WHERE Timestamp >= DATEADD(DAY, -30, SYSUTCDATETIME())
UNION ALL
-- Query 2: Last Academic Year (365 Days)
SELECT 'Last Academic Year (365 Days)', COUNT(*)
FROM AuditLogs
WHERE Timestamp >= DATEADD(DAY, -365, SYSUTCDATETIME());
GO

-- ============================================================================
-- PART 4: EDGE CASE CONSTRAINTS VERIFICATION
-- Tests: Negative tests ensuring that database constraints prevent invalid data.
-- ============================================================================
PRINT '============================================================================';
PRINT 'PART 4: EDGE CASE CONSTRAINTS NEGATIVE TESTING';
PRINT '============================================================================';
GO

-- Edge Case 1: Duplicate Course Enrollment (Student enrolled twice in same offering)
PRINT 'Testing Edge Case 1: Duplicate Enrollment...';
BEGIN TRY
    INSERT INTO CourseEnrollments (StudentId, OfferingId, Status) VALUES (1, 1, 'Enrolled');
    PRINT 'TEST FAILED: Duplicate enrollment permitted!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Blocked duplicate enrollment (Error ', ERROR_NUMBER(), ')');
END CATCH;
GO

-- Edge Case 2: Room Double-Booking in Master Routine (ClassSchedules)
PRINT 'Testing Edge Case 2: Room Collision in Master Routine...';
BEGIN TRY
    -- Sunday, Slot 2, Room 2 already occupied by Schedule 1
    INSERT INTO ClassSchedules (DayOfWeek, DayName, SlotNumber, OfferingId, RoomId, TeacherId, IsVerified)
    VALUES (1, 'Sunday', 2, 1, 2, 1, 1);
    PRINT 'TEST FAILED: Room collision permitted in ClassSchedules!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Blocked master routine room collision (Error ', ERROR_NUMBER(), ')');
END CATCH;
GO

-- Edge Case 3: Teacher Double-Booking in Master Routine (ClassSchedules)
PRINT 'Testing Edge Case 3: Teacher Collision in Master Routine...';
BEGIN TRY
    -- Sunday, Slot 2, Teacher 2 (Dr. Farhan) already teaching
    INSERT INTO ClassSchedules (DayOfWeek, DayName, SlotNumber, OfferingId, RoomId, TeacherId, IsVerified)
    VALUES (1, 'Sunday', 2, 1, 1, 2, 1);
    PRINT 'TEST FAILED: Teacher collision permitted in ClassSchedules!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Blocked master routine teacher collision (Error ', ERROR_NUMBER(), ')');
END CATCH;
GO

-- Edge Case 4: Invalid TimeSlot Sequence (EndTime <= StartTime)
PRINT 'Testing Edge Case 4: Invalid TimeSlot Range...';
BEGIN TRY
    INSERT INTO TimeSlots (SlotNumber, Label, StartTime, EndTime)
    VALUES (8, 'Period 8', '15:00:00', '14:00:00');
    PRINT 'TEST FAILED: Invalid TimeSlot permitted!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Blocked invalid TimeSlot range (Error ', ERROR_NUMBER(), ')');
END CATCH;
GO

-- Edge Case 5: Negative Room Capacity
PRINT 'Testing Edge Case 5: Negative Room Capacity...';
BEGIN TRY
    INSERT INTO Rooms (RoomNumber, Building, Type, Capacity, IsAvailable)
    VALUES ('Room Invalid', 'Building X', 'Classroom', -20, 1);
    PRINT 'TEST FAILED: Negative capacity permitted!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Blocked negative capacity (Error ', ERROR_NUMBER(), ')');
END CATCH;
GO

-- Edge Case 6: Invalid User Role
PRINT 'Testing Edge Case 6: Invalid User Role...';
BEGIN TRY
    INSERT INTO Users (Email, PasswordHash, FullName, Role, IsActive)
    VALUES ('hacker@pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHash', 'Intruder', 'superadmin', 1);
    PRINT 'TEST FAILED: Invalid role permitted!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Blocked invalid user role (Error ', ERROR_NUMBER(), ')');
END CATCH;
GO

-- Edge Case 7: Invalid Confirmation Status
PRINT 'Testing Edge Case 7: Invalid Confirmation Status...';
BEGIN TRY
    INSERT INTO ClassConfirmations (ScheduleId, ClassDate, TeacherId, ConfirmationStatus, Deadline)
    VALUES (1, '2026-10-10', 1, 'ArbitraryStatus', SYSUTCDATETIME());
    PRINT 'TEST FAILED: Arbitrary confirmation status permitted!';
END TRY
BEGIN CATCH
    PRINT CONCAT('TEST PASSED: Blocked invalid confirmation status (Error ', ERROR_NUMBER(), ')');
END CATCH;
GO

PRINT '============================================================================';
PRINT 'ALL BUSINESS RULE TESTS & EDGE CASE SCENARIOS COMPLETED.';
PRINT '============================================================================';
GO
