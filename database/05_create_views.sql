-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 05: Core Business Views
-- Target: Microsoft SQL Server
-- ============================================================================

USE CampusSyncDB;
GO

-- ============================================================================
-- 1. VIEW: Available Released Slots (BR-02, BR-03, BR-04)
-- Returns all slots made available by Decline or Auto-Release that are NOT yet reserved
-- ============================================================================
CREATE OR ALTER VIEW vw_AvailableReleasedSlots
AS
SELECT 
    cc.ConfirmationId,
    cs.ScheduleId,
    cc.ClassDate,
    cs.DayOfWeek,
    cs.DayName,
    cs.SlotNumber,
    ts.Label AS TimeSlotLabel,
    ts.StartTime,
    ts.EndTime,
    r.RoomId,
    r.RoomNumber,
    r.Building,
    r.Type AS RoomType,
    r.Capacity AS RoomCapacity,
    c.CourseId,
    c.CourseCode AS OriginalCourseCode,
    c.CourseTitle AS OriginalCourseTitle,
    sec.SectionId AS OriginalSectionId,
    sec.SectionName AS OriginalSectionName,
    t.TeacherId AS OriginalTeacherId,
    u.FullName AS OriginalTeacherName,
    t.LecturerInitials AS OriginalTeacherInitials,
    cc.ConfirmationStatus AS ReleaseReason,
    cc.Deadline,
    cc.ConfirmedAt AS ReleasedAt,
    cc.Remarks
FROM ClassConfirmations cc
INNER JOIN ClassSchedules cs ON cc.ScheduleId = cs.ScheduleId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Teachers t ON cs.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
WHERE cc.ConfirmationStatus IN ('Declined', 'AutoReleased')
  AND NOT EXISTS (
      -- Exclude any slot that already has an active reservation
      SELECT 1 
      FROM SlotReservations sr 
      WHERE sr.OriginalScheduleId = cs.ScheduleId 
        AND sr.ClassDate = cc.ClassDate
        AND sr.ReservationStatus IN ('Pending', 'Reserved')
  );
GO

-- ============================================================================
-- 2. VIEW: Teacher Tomorrow's Schedule (BR-01)
-- Shows upcoming assigned classes with confirmation status and 9:00 PM deadline
-- ============================================================================
CREATE OR ALTER VIEW vw_TeacherTomorrowSchedule
AS
SELECT 
    t.TeacherId,
    u.UserId AS TeacherUserId,
    u.FullName AS TeacherName,
    t.LecturerInitials,
    cs.ScheduleId,
    CAST(DATEADD(DAY, 1, CAST(SYSUTCDATETIME() AS DATE)) AS DATE) AS TomorrowDate,
    cs.DayOfWeek,
    cs.DayName,
    cs.SlotNumber,
    ts.Label AS SlotLabel,
    ts.StartTime,
    ts.EndTime,
    c.CourseCode,
    c.CourseTitle,
    c.CourseType,
    sec.SectionId,
    sec.SectionName,
    r.RoomId,
    r.RoomNumber,
    r.Building,
    r.Type AS RoomType,
    ISNULL(cc.ConfirmationStatus, 'Pending') AS ConfirmationStatus,
    cc.ConfirmedAt,
    ISNULL(cc.Deadline, 
        CAST(CONCAT(CONVERT(VARCHAR(10), SYSUTCDATETIME(), 120), ' 21:00:00.000') AS DATETIME2(3))
    ) AS ConfirmationDeadline,
    CASE 
        WHEN SYSUTCDATETIME() > ISNULL(cc.Deadline, CAST(CONCAT(CONVERT(VARCHAR(10), SYSUTCDATETIME(), 120), ' 21:00:00.000') AS DATETIME2(3)))
        THEN 1 ELSE 0 
    END AS IsPastDeadline
FROM ClassSchedules cs
INNER JOIN Teachers t ON cs.TeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
INNER JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
LEFT JOIN ClassConfirmations cc 
    ON cs.ScheduleId = cc.ScheduleId 
    AND cc.ClassDate = CAST(DATEADD(DAY, 1, CAST(SYSUTCDATETIME() AS DATE)) AS DATE)
WHERE cs.DayOfWeek = DATEPART(WEEKDAY, DATEADD(DAY, 1, CAST(SYSUTCDATETIME() AS DATE)));
GO

-- ============================================================================
-- 3. VIEW: Student Timetable (BR-09)
-- Master timetable for students linked to their enrolled course offerings
-- ============================================================================
CREATE OR ALTER VIEW vw_StudentTimetable
AS
SELECT 
    s.StudentId,
    u.UserId AS StudentUserId,
    u.FullName AS StudentName,
    s.StudentIdNumber,
    sec.SectionId,
    sec.SectionName,
    sem.SemesterId,
    sem.SemesterNumber,
    sem.Batch,
    c.CourseId,
    c.CourseCode,
    c.CourseTitle,
    c.CourseType,
    c.Credits,
    cs.ScheduleId,
    cs.DayOfWeek,
    cs.DayName,
    cs.SlotNumber,
    ts.Label AS TimeSlotLabel,
    ts.StartTime,
    ts.EndTime,
    r.RoomId,
    r.RoomNumber,
    r.Building,
    r.Type AS RoomType,
    t.TeacherId,
    tu.FullName AS TeacherName,
    t.LecturerInitials
FROM Students s
INNER JOIN Users u ON s.UserId = u.UserId
INNER JOIN CourseEnrollments ce ON s.StudentId = ce.StudentId AND ce.Status = 'Enrolled'
INNER JOIN CourseOfferings co ON ce.OfferingId = co.OfferingId AND co.IsActive = 1
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId
INNER JOIN Semesters sem ON co.SemesterId = sem.SemesterId
INNER JOIN ClassSchedules cs ON co.OfferingId = cs.OfferingId
INNER JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
INNER JOIN Rooms r ON cs.RoomId = r.RoomId
INNER JOIN Teachers t ON cs.TeacherId = t.TeacherId
INNER JOIN Users tu ON t.UserId = tu.UserId;
GO

-- ============================================================================
-- 4. VIEW: Active Teacher Reservations (BR-04, BR-05)
-- Shows all reserved slots with target course and reserving teacher details
-- ============================================================================
CREATE OR ALTER VIEW vw_TeacherReservations
AS
SELECT 
    sr.ReservationId,
    sr.OriginalScheduleId,
    sr.ClassDate,
    sr.SlotNumber,
    ts.Label AS TimeSlotLabel,
    ts.StartTime,
    ts.EndTime,
    r.RoomId,
    r.RoomNumber,
    r.Building,
    r.Type AS RoomType,
    t.TeacherId AS ReservingTeacherId,
    u.FullName AS ReservingTeacherName,
    t.LecturerInitials AS ReservingTeacherInitials,
    c.CourseCode AS TargetCourseCode,
    c.CourseTitle AS TargetCourseTitle,
    sec.SectionName AS TargetSectionName,
    sr.Purpose,
    sr.ReservationStatus,
    sr.ReservedAt,
    sr.CancelledAt
FROM SlotReservations sr
INNER JOIN TimeSlots ts ON sr.SlotNumber = ts.SlotNumber
INNER JOIN Rooms r ON sr.RoomId = r.RoomId
INNER JOIN Teachers t ON sr.ReservingTeacherId = t.TeacherId
INNER JOIN Users u ON t.UserId = u.UserId
INNER JOIN CourseOfferings co ON sr.TargetOfferingId = co.OfferingId
INNER JOIN Courses c ON co.CourseId = c.CourseId
INNER JOIN Sections sec ON co.SectionId = sec.SectionId;
GO

-- ============================================================================
-- 5. VIEW: Section Notices (BR-08, BR-09)
-- Formatted view for notice board filtering by CR / Section / Department
-- ============================================================================
CREATE OR ALTER VIEW vw_SectionNotices
AS
SELECT 
    n.NoticeId,
    n.Title,
    n.Body,
    n.AudienceScope,
    n.DepartmentId,
    d.Code AS DepartmentCode,
    n.SemesterId,
    sem.SemesterNumber,
    n.SectionId,
    sec.SectionName,
    n.AuthorUserId,
    u.FullName AS AuthorName,
    n.AuthorRole,
    n.PublishedAt,
    n.IsActive
FROM Notices n
INNER JOIN Users u ON n.AuthorUserId = u.UserId
LEFT JOIN Departments d ON n.DepartmentId = d.DepartmentId
LEFT JOIN Semesters sem ON n.SemesterId = sem.SemesterId
LEFT JOIN Sections sec ON n.SectionId = sec.SectionId;
GO

-- ============================================================================
-- 6. VIEW: Admin Dashboard KPIs
-- Real-time aggregations matching the frontend Admin dashboard
-- ============================================================================
CREATE OR ALTER VIEW vw_AdminDashboardKPIs
AS
SELECT 
    (SELECT COUNT(*) FROM Users WHERE IsActive = 1) AS TotalActiveUsers,
    (SELECT COUNT(*) FROM Teachers WHERE Status = 'Active') AS TotalActiveTeachers,
    (SELECT COUNT(*) FROM Students WHERE Status = 'Active') AS TotalActiveStudents,
    (SELECT COUNT(*) FROM Courses WHERE IsActive = 1) AS TotalActiveCourses,
    (SELECT COUNT(*) FROM Rooms WHERE IsAvailable = 1) AS TotalAvailableRooms,
    (SELECT COUNT(*) FROM ClassSchedules WHERE IsVerified = 1) AS TotalWeeklySchedules,
    (SELECT COUNT(*) FROM ClassConfirmations WHERE ConfirmationStatus = 'Pending') AS TotalPendingConfirmations,
    (SELECT COUNT(*) FROM ClassConfirmations WHERE ConfirmationStatus = 'Confirmed') AS TotalConfirmedClasses,
    (SELECT COUNT(*) FROM ClassConfirmations WHERE ConfirmationStatus IN ('Declined', 'AutoReleased')) AS TotalReleasedClasses,
    (SELECT COUNT(*) FROM SlotReservations WHERE ReservationStatus = 'Reserved') AS TotalActiveReservations;
GO

PRINT '✓ Views created successfully.';
GO
