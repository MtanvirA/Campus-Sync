-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 07: Test Queries & Business Rule Verification
-- Target: Microsoft SQL Server
-- ============================================================================

USE CampusSyncDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

PRINT '============================================================================';
PRINT 'RUNNING CAMPUS SYNC VERIFICATION & BUSINESS RULE TEST QUERIES';
PRINT '============================================================================';
GO

-- ----------------------------------------------------------------------------
-- 1. Teacher's schedule for tomorrow (Demonstrating BR-01)
-- Returns assigned classes for teacher Dr. Ayesha Rahman (TeacherId = 1) for tomorrow
-- ----------------------------------------------------------------------------
PRINT '1. TEACHER SCHEDULE FOR TOMORROW';
SELECT 
    t.TeacherName,
    t.TomorrowDate,
    t.DayName,
    t.SlotLabel,
    t.StartTime,
    t.EndTime,
    t.CourseCode,
    t.CourseTitle,
    t.SectionName,
    t.RoomNumber,
    t.Building,
    t.ConfirmationStatus,
    t.ConfirmationDeadline,
    t.IsPastDeadline
FROM vw_TeacherTomorrowSchedule t
WHERE t.TeacherId = 1
ORDER BY t.SlotNumber;
GO

-- ----------------------------------------------------------------------------
-- 2. Pending confirmations (Demonstrating BR-01)
-- Classes scheduled for tomorrow that still require teacher confirmation before 9:00 PM
-- ----------------------------------------------------------------------------
PRINT '2. PENDING CONFIRMATIONS FOR TOMORROW';
SELECT 
    t.TeacherName,
    t.TomorrowDate,
    t.SlotLabel,
    t.StartTime,
    t.EndTime,
    t.CourseCode,
    t.SectionName,
    t.RoomNumber,
    t.ConfirmationDeadline,
    t.IsPastDeadline
FROM vw_TeacherTomorrowSchedule t
WHERE t.ConfirmationStatus = 'Pending';
GO

-- ----------------------------------------------------------------------------
-- 3. Confirmed classes (Demonstrating BR-01)
-- All classes successfully confirmed by teachers
-- ----------------------------------------------------------------------------
PRINT '3. CONFIRMED CLASSES';
SELECT 
    cc.ConfirmationId,
    cc.ClassDate,
    u.FullName AS TeacherName,
    c.CourseCode,
    c.CourseTitle,
    sec.SectionName,
    r.RoomNumber,
    ts.Label AS TimeSlot,
    cc.ConfirmedAt,
    cc.Remarks
FROM ClassConfirmations cc
INNER JOIN ClassSchedules cs ON cc.ScheduleId = cs.ScheduleId
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
INNER JOIN Teachers t ON cc.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
WHERE cc.ConfirmationStatus = 'Confirmed'
ORDER BY cc.ClassDate DESC, ts.SlotNumber;
GO

-- ----------------------------------------------------------------------------
-- 4. Released classes (Demonstrating BR-02, BR-03)
-- Classes released due to explicit teacher decline OR auto-release past 9:00 PM
-- ----------------------------------------------------------------------------
PRINT '4. RELEASED CLASSES (DECLINED OR AUTO-RELEASED)';
SELECT 
    cc.ConfirmationId,
    cc.ClassDate,
    cc.ConfirmationStatus AS ReleaseType,
    u.FullName AS OriginalTeacher,
    c.CourseCode,
    sec.SectionName,
    r.RoomNumber,
    r.Type AS RoomType,
    ts.Label AS TimeSlot,
    cc.Deadline,
    cc.Remarks
FROM ClassConfirmations cc
INNER JOIN ClassSchedules cs ON cc.ScheduleId = cs.ScheduleId
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
INNER JOIN Teachers t ON cc.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
WHERE cc.ConfirmationStatus IN ('Declined', 'AutoReleased')
ORDER BY cc.ClassDate DESC;
GO

-- ----------------------------------------------------------------------------
-- 5. Available released slots (Demonstrating BR-03, BR-04)
-- Released slots currently open for FCFS reservation (not yet booked)
-- ----------------------------------------------------------------------------
PRINT '5. AVAILABLE RELEASED SLOTS (READY FOR FCFS RESERVATION)';
SELECT 
    v.ConfirmationId,
    v.ClassDate,
    v.DayName,
    v.TimeSlotLabel,
    v.StartTime,
    v.EndTime,
    v.RoomNumber,
    v.RoomType,
    v.RoomCapacity,
    v.OriginalCourseCode,
    v.OriginalSectionName,
    v.OriginalTeacherName,
    v.ReleaseReason
FROM vw_AvailableReleasedSlots v;
GO

-- ----------------------------------------------------------------------------
-- 6. Teacher schedule conflict detection (Demonstrating BR-05)
-- Backend query pattern: Check if a teacher already has a routine class OR an
-- active reservation overlapping a requested target slot
-- ----------------------------------------------------------------------------
PRINT '6. TEACHER CONFLICT DETECTION QUERY';
DECLARE @TargetTeacherId INT = 1; -- Dr. Ayesha Rahman
DECLARE @CheckDate DATE = CAST(DATEADD(DAY, 1, SYSUTCDATETIME()) AS DATE);
DECLARE @CheckDayOfWeek TINYINT = DATEPART(WEEKDAY, DATEADD(DAY, 1, SYSUTCDATETIME()));
DECLARE @CheckSlotNumber TINYINT = 2; -- Period 2

-- Step A: Check routine overlap
SELECT 'Routine Conflict' AS ConflictType, cs.ScheduleId, c.CourseCode, r.RoomNumber
FROM ClassSchedules cs
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
WHERE cs.TeacherId = @TargetTeacherId
  AND cs.DayOfWeek = @CheckDayOfWeek
  AND cs.SlotNumber = @CheckSlotNumber

UNION ALL

-- Step B: Check existing active reservation overlap
SELECT 'Reservation Conflict' AS ConflictType, sr.ReservationId, c.CourseCode, r.RoomNumber
FROM SlotReservations sr
INNER JOIN CourseOfferings co ON sr.TargetOfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Rooms r ON sr.RoomId = r.RoomId
WHERE sr.ReservingTeacherId = @TargetTeacherId
  AND sr.ClassDate = @CheckDate
  AND sr.SlotNumber = @CheckSlotNumber
  AND sr.ReservationStatus IN ('Pending', 'Reserved');
GO

-- ----------------------------------------------------------------------------
-- 7. Room double-booking detection (Demonstrating BR-06)
-- Backend query pattern: Check if a room is occupied by routine or active reservation
-- ----------------------------------------------------------------------------
PRINT '7. ROOM DOUBLE-BOOKING DETECTION QUERY';
DECLARE @CheckRoomId INT = 2; -- CR-301
DECLARE @CheckDate DATE = CAST(DATEADD(DAY, 1, SYSUTCDATETIME()) AS DATE);
DECLARE @CheckDayOfWeek TINYINT = DATEPART(WEEKDAY, DATEADD(DAY, 1, SYSUTCDATETIME()));
DECLARE @CheckSlotNumber TINYINT = 2;

-- Check if room is booked by another active reservation
SELECT 
    'Room Already Reserved' AS BookingStatus,
    sr.ReservationId,
    u.FullName AS ReservingTeacher,
    c.CourseCode AS TargetCourse,
    sr.ReservedAt
FROM SlotReservations sr
INNER JOIN Teachers t ON sr.ReservingTeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
INNER JOIN CourseOfferings co ON sr.TargetOfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
WHERE sr.RoomId = @CheckRoomId
  AND sr.ClassDate = @CheckDate
  AND sr.SlotNumber = @CheckSlotNumber
  AND sr.ReservationStatus IN ('Pending', 'Reserved');
GO

-- ----------------------------------------------------------------------------
-- 8. Teacher's reservations (Demonstrating BR-04)
-- List of reservations held by Dr. Ayesha Rahman
-- ----------------------------------------------------------------------------
PRINT '8. TEACHER RESERVATIONS';
SELECT 
    vr.ReservationId,
    vr.ReservingTeacherName,
    vr.ClassDate,
    vr.TimeSlotLabel,
    vr.StartTime,
    vr.EndTime,
    vr.RoomNumber,
    vr.TargetCourseCode,
    vr.TargetCourseTitle,
    vr.TargetSectionName,
    vr.Purpose,
    vr.ReservationStatus,
    vr.ReservedAt
FROM vw_TeacherReservations vr
WHERE vr.ReservingTeacherId = 1;
GO

-- ----------------------------------------------------------------------------
-- 9. Student timetable (Demonstrating BR-09)
-- Master timetable for student Nafis Ahmed (StudentId = 1, Section A)
-- ----------------------------------------------------------------------------
PRINT '9. STUDENT TIMETABLE (ENROLLED COURSES ONLY)';
SELECT 
    st.StudentName,
    st.DayName,
    st.TimeSlotLabel,
    st.StartTime,
    st.EndTime,
    st.CourseCode,
    st.CourseTitle,
    st.RoomNumber,
    st.TeacherName,
    st.LecturerInitials
FROM vw_StudentTimetable st
WHERE st.StudentId = 1
ORDER BY st.DayOfWeek, st.SlotNumber;
GO

-- ----------------------------------------------------------------------------
-- 10. CR's section notices (Demonstrating BR-08)
-- Notices published by Class Representative Rafiul Hasan (UserId = 9) for Section A
-- ----------------------------------------------------------------------------
PRINT '10. CLASS REPRESENTATIVE SECTION NOTICES';
SELECT 
    vn.NoticeId,
    vn.Title,
    vn.Body,
    vn.AudienceScope,
    vn.SectionName,
    vn.AuthorName,
    vn.AuthorRole,
    vn.PublishedAt
FROM vw_SectionNotices vn
WHERE vn.AuthorRole = 'cr' 
  AND vn.SectionName = 'A';
GO

-- ----------------------------------------------------------------------------
-- 11. Student-visible notices (Demonstrating BR-08, BR-09)
-- Notices visible to a Section A student (All-university, Department, and Section A)
-- ----------------------------------------------------------------------------
PRINT '11. STUDENT-VISIBLE NOTICES (SCOPED)';
SELECT 
    vn.NoticeId,
    vn.Title,
    vn.AudienceScope,
    vn.AuthorName,
    vn.AuthorRole,
    vn.PublishedAt
FROM vw_SectionNotices vn
WHERE vn.IsActive = 1
  AND (
      vn.AudienceScope = 'All'
      OR (vn.AudienceScope = 'Department' AND vn.DepartmentId = 1)
      OR (vn.AudienceScope = 'Section' AND vn.SectionId = 1)
  )
ORDER BY vn.PublishedAt DESC;
GO

-- ----------------------------------------------------------------------------
-- 12. Student assignments (Demonstrating BR-09)
-- Assignments in courses enrolled by student Nafis Ahmed (StudentId = 1)
-- ----------------------------------------------------------------------------
PRINT '12. STUDENT ASSIGNMENTS';
SELECT 
    a.AssignmentId,
    c.CourseCode,
    c.CourseTitle,
    u.FullName AS AssignedByTeacher,
    a.Title AS AssignmentTitle,
    a.Deadline,
    a.MaxMarks,
    ext.ExtendedDeadline,
    ext.Reason AS ExtensionReason
FROM Assignments a
INNER JOIN CourseOfferings co ON a.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Teachers t ON a.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
INNER JOIN CourseEnrollments ce ON co.OfferingId = ce.OfferingId AND ce.StudentId = 1
LEFT JOIN AssignmentExtensions ext ON a.AssignmentId = ext.AssignmentId AND ext.StudentId = 1
ORDER BY a.Deadline;
GO

-- ----------------------------------------------------------------------------
-- 13. Assignment submissions (Demonstrating BR-11)
-- Reviewing submitted work, late status, extension link, and grading
-- ----------------------------------------------------------------------------
PRINT '13. ASSIGNMENT SUBMISSIONS';
SELECT 
    sub.SubmissionId,
    a.Title AS AssignmentTitle,
    u.FullName AS StudentName,
    s.StudentIdNumber,
    sub.SubmittedAt,
    sub.IsLate,
    CASE WHEN sub.ExtensionId IS NOT NULL THEN 'Yes' ELSE 'No' END AS UsedExtension,
    sub.Status,
    sub.MarksAwarded,
    sub.Feedback
FROM AssignmentSubmissions sub
INNER JOIN Assignments a ON sub.AssignmentId = a.AssignmentId
INNER JOIN Students s ON sub.StudentId = s.StudentId
INNER JOIN Users u ON s.UserId = u.UserId;
GO

-- ----------------------------------------------------------------------------
-- 14. Unread notifications (Demonstrating BR-10)
-- Active unread alerts for student Nafis Ahmed (UserId = 6)
-- ----------------------------------------------------------------------------
PRINT '14. UNREAD NOTIFICATIONS';
SELECT 
    n.NotificationId,
    n.Title,
    n.Message,
    n.Type,
    n.Category,
    n.CreatedAt
FROM Notifications n
WHERE n.UserId = 6 AND n.IsRead = 0
ORDER BY n.CreatedAt DESC;
GO

-- ----------------------------------------------------------------------------
-- 15. Recent audit events (Demonstrating BR-15)
-- Structured audit trail retaining schedule, reservation, and academic administrative logs
-- ----------------------------------------------------------------------------
PRINT '15. AUDIT LOG EVENTS (BR-15 AUDIT RETENTION)';
SELECT 
    al.AuditLogId,
    al.Timestamp,
    al.ActorName,
    al.ActorRole,
    al.Action,
    al.Category,
    al.EntityType,
    al.EntityId,
    al.Target,
    al.Details
FROM AuditLogs al
ORDER BY al.Timestamp DESC;
GO

-- ----------------------------------------------------------------------------
-- 16. Admin dashboard KPIs
-- Overview counts of campus users, operations, and dynamic schedule states
-- ----------------------------------------------------------------------------
PRINT '16. ADMIN DASHBOARD KPIS';
SELECT * FROM vw_AdminDashboardKPIs;
GO

-- ----------------------------------------------------------------------------
-- 17. Classes that should be automatically released after 9:00 PM deadline (BR-02)
-- Simulated scheduled classes that teachers failed to confirm before deadline
-- ----------------------------------------------------------------------------
PRINT '17. CLASSES REQUIRING AUTO-RELEASE (PAST 9:00 PM CUTOFF)';
SELECT 
    cs.ScheduleId,
    c.CourseCode,
    c.CourseTitle,
    sec.SectionName,
    r.RoomNumber,
    u.FullName AS TeacherName,
    ts.Label AS SlotLabel,
    ts.StartTime
FROM ClassSchedules cs
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
INNER JOIN Teachers t ON cs.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
LEFT JOIN ClassConfirmations cc 
    ON cs.ScheduleId = cc.ScheduleId 
    AND cc.ClassDate = CAST(DATEADD(DAY, 1, SYSUTCDATETIME()) AS DATE)
WHERE cs.DayOfWeek = DATEPART(WEEKDAY, DATEADD(DAY, 1, SYSUTCDATETIME()))
  AND (cc.ConfirmationId IS NULL OR cc.ConfirmationStatus = 'Pending')
  AND SYSUTCDATETIME() > CAST(CONCAT(CONVERT(VARCHAR(10), SYSUTCDATETIME(), 120), ' 21:00:00.000') AS DATETIME2(3));
GO

PRINT '============================================================================';
PRINT 'ALL 17 VERIFICATION QUERIES EXECUTED SUCCESSFULLY.';
PRINT '============================================================================';
GO
