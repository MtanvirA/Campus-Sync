-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INTEGRITY DIAGNOSTICS
-- Script 09: System-Wide Data Integrity & Referential Consistency Checks
-- Target: Microsoft SQL Server 2019 / 2022 / 2025
-- ============================================================================

USE CampusSyncDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

PRINT '============================================================================';
PRINT 'CAMPUS SYNC — SCRIPT 09: EXECUTING DATABASE INTEGRITY DIAGNOSTICS';
PRINT '============================================================================';
GO

-- Diagnostic Results Table
DECLARE @Diagnostics TABLE (
    CheckCategory NVARCHAR(50),
    CheckName NVARCHAR(100),
    ViolationCount INT,
    Status NVARCHAR(20)
);

-- ----------------------------------------------------------------------------
-- 1. ORPHAN RECORD CHECKS (Referential Integrity)
-- ----------------------------------------------------------------------------

-- Check 1.1: Teachers without valid User account
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Orphan Teachers without User',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM Teachers t LEFT JOIN Users u ON t.UserId = u.UserId WHERE u.UserId IS NULL;

-- Check 1.2: Students without valid User account
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Orphan Students without User',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM Students s LEFT JOIN Users u ON s.UserId = u.UserId WHERE u.UserId IS NULL;

-- Check 1.3: Students with invalid Section
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Students with invalid Section',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM Students s LEFT JOIN Sections sec ON s.SectionId = sec.SectionId WHERE sec.SectionId IS NULL;

-- Check 1.4: Enrollments without valid Student
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Enrollments without valid Student',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM CourseEnrollments ce LEFT JOIN Students s ON ce.StudentId = s.StudentId WHERE s.StudentId IS NULL;

-- Check 1.5: Enrollments without valid CourseOffering
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Enrollments without valid Offering',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM CourseEnrollments ce LEFT JOIN CourseOfferings co ON ce.OfferingId = co.OfferingId WHERE co.OfferingId IS NULL;

-- Check 1.6: ClassSchedules with invalid Room
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Schedules with invalid Room',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM ClassSchedules cs LEFT JOIN Rooms r ON cs.RoomId = r.RoomId WHERE r.RoomId IS NULL;

-- Check 1.7: ClassSchedules with invalid Teacher
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Schedules with invalid Teacher',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM ClassSchedules cs LEFT JOIN Teachers t ON cs.TeacherId = t.TeacherId WHERE t.TeacherId IS NULL;

-- Check 1.8: ClassConfirmations with invalid Schedule
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Confirmations with invalid Schedule',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM ClassConfirmations cc LEFT JOIN ClassSchedules cs ON cc.ScheduleId = cs.ScheduleId WHERE cs.ScheduleId IS NULL;

-- Check 1.9: SlotReservations with invalid Room
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Referential Integrity', 'Reservations with invalid Room',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM SlotReservations sr LEFT JOIN Rooms r ON sr.RoomId = r.RoomId WHERE r.RoomId IS NULL;

-- ----------------------------------------------------------------------------
-- 2. DUPLICATE & UNIQUENESS VIOLATION CHECKS
-- ----------------------------------------------------------------------------

-- Check 2.1: Duplicate Emails
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Uniqueness', 'Duplicate User Emails',
    ISNULL(SUM(Cnt - 1), 0), CASE WHEN ISNULL(SUM(Cnt - 1), 0) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM (SELECT Email, COUNT(*) AS Cnt FROM Users GROUP BY Email HAVING COUNT(*) > 1) d;

-- Check 2.2: Duplicate Student Roll Numbers
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Uniqueness', 'Duplicate Student ID Numbers',
    ISNULL(SUM(Cnt - 1), 0), CASE WHEN ISNULL(SUM(Cnt - 1), 0) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM (SELECT StudentIdNumber, COUNT(*) AS Cnt FROM Students GROUP BY StudentIdNumber HAVING COUNT(*) > 1) d;

-- Check 2.3: Duplicate Room Numbers
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Uniqueness', 'Duplicate Room Numbers',
    ISNULL(SUM(Cnt - 1), 0), CASE WHEN ISNULL(SUM(Cnt - 1), 0) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM (SELECT RoomNumber, COUNT(*) AS Cnt FROM Rooms GROUP BY RoomNumber HAVING COUNT(*) > 1) d;

-- Check 2.4: Duplicate Course Codes
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Uniqueness', 'Duplicate Course Codes',
    ISNULL(SUM(Cnt - 1), 0), CASE WHEN ISNULL(SUM(Cnt - 1), 0) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM (SELECT CourseCode, COUNT(*) AS Cnt FROM Courses GROUP BY CourseCode HAVING COUNT(*) > 1) d;

-- Check 2.5: Duplicate Enrollments (Student + Offering)
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Uniqueness', 'Duplicate Student Enrollments',
    ISNULL(SUM(Cnt - 1), 0), CASE WHEN ISNULL(SUM(Cnt - 1), 0) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM (SELECT StudentId, OfferingId, COUNT(*) AS Cnt FROM CourseEnrollments GROUP BY StudentId, OfferingId HAVING COUNT(*) > 1) d;

-- Check 2.6: Active Double-Booked Reservations (Room + Date + Slot)
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Uniqueness', 'Active Double-Booked Reservations',
    ISNULL(SUM(Cnt - 1), 0), CASE WHEN ISNULL(SUM(Cnt - 1), 0) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM (
    SELECT RoomId, ClassDate, SlotNumber, COUNT(*) AS Cnt 
    FROM SlotReservations 
    WHERE ReservationStatus IN ('Pending', 'Reserved')
    GROUP BY RoomId, ClassDate, SlotNumber 
    HAVING COUNT(*) > 1
) d;

-- ----------------------------------------------------------------------------
-- 3. DOMAIN & ENUMERATION CHECKS (Status and Type Constraints)
-- ----------------------------------------------------------------------------

-- Check 3.1: Invalid User Roles
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Domain Constraints', 'Invalid User Roles',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM Users WHERE Role NOT IN ('admin', 'teacher', 'student', 'cr');

-- Check 3.2: Invalid Confirmation Statuses
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Domain Constraints', 'Invalid Confirmation Statuses',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM ClassConfirmations WHERE ConfirmationStatus NOT IN ('Pending', 'Confirmed', 'Declined', 'AutoReleased');

-- Check 3.3: Invalid Reservation Statuses
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Domain Constraints', 'Invalid Reservation Statuses',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM SlotReservations WHERE ReservationStatus NOT IN ('Pending', 'Reserved', 'Cancelled', 'Completed');

-- Check 3.4: Invalid Room Types
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Domain Constraints', 'Invalid Room Types',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM Rooms WHERE Type NOT IN ('Classroom', 'Laboratory', 'Study Space', 'Auditorium', 'Shared / External Resource', 'Shared Resource');

-- ----------------------------------------------------------------------------
-- 4. CHRONOLOGICAL & VALUE LOGIC CHECKS
-- ----------------------------------------------------------------------------

-- Check 4.1: Semester EndDate < StartDate
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Chronology & Logic', 'Semester EndDate earlier than StartDate',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM Semesters WHERE EndDate < StartDate;

-- Check 4.2: TimeSlot EndTime <= StartTime
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Chronology & Logic', 'TimeSlot EndTime <= StartTime',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM TimeSlots WHERE EndTime <= StartTime;

-- Check 4.3: Non-positive Room Capacities
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Chronology & Logic', 'Non-positive Room Capacity',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM Rooms WHERE Capacity <= 0;

-- Check 4.4: Submissions before Assignment Creation
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Chronology & Logic', 'Submission earlier than Assignment CreatedAt',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM AssignmentSubmissions sub 
INNER JOIN Assignments a ON sub.AssignmentId = a.AssignmentId
WHERE sub.SubmittedAt < a.CreatedAt;

-- Check 4.5: Extensions with ExtendedDeadline earlier than Original Deadline
INSERT INTO @Diagnostics (CheckCategory, CheckName, ViolationCount, Status)
SELECT 'Chronology & Logic', 'Extension earlier than Original Deadline',
    COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END
FROM AssignmentExtensions ext
INNER JOIN Assignments a ON ext.AssignmentId = a.AssignmentId
WHERE ext.ExtendedDeadline <= a.Deadline;

-- ----------------------------------------------------------------------------
-- 5. OUTPUT SUMMARY REPORT
-- ----------------------------------------------------------------------------
SELECT 
    CheckCategory,
    CheckName,
    ViolationCount,
    Status
FROM @Diagnostics
ORDER BY CheckCategory, CheckName;

-- Final Score
DECLARE @TotalChecks INT = (SELECT COUNT(*) FROM @Diagnostics);
DECLARE @PassedChecks INT = (SELECT COUNT(*) FROM @Diagnostics WHERE Status = 'PASS');
DECLARE @FailedChecks INT = (SELECT COUNT(*) FROM @Diagnostics WHERE Status = 'FAIL');

PRINT '----------------------------------------------------------------------------';
PRINT CONCAT('DIAGNOSTICS SUMMARY: ', @PassedChecks, ' / ', @TotalChecks, ' CHECKS PASSED. (FAILED: ', @FailedChecks, ')');
PRINT '----------------------------------------------------------------------------';

IF @FailedChecks = 0
    PRINT '✓ DATABASE INTEGRITY STATUS: 100% HEALTHY — ZERO INTEGRITY VIOLATIONS.';
ELSE
    PRINT '⚠ DATABASE INTEGRITY WARNING: INVESTIGATE VIOLATIONS ABOVE.';
GO
