-- ============================================================================
-- CAMPUS SYNC — PSTU CSE BASELINE MULTI-SEMESTER ROUTINE VALIDATION SCRIPT
-- Script 10: Rigorous Automated Verification for Section 29, 30, and 31
-- ============================================================================

USE CampusSyncDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

PRINT '============================================================================';
PRINT 'CAMPUS SYNC — PSTU CSE BASELINE ROUTINE VALIDATION AUDIT';
PRINT '============================================================================';
GO

DECLARE @Results TABLE (
    CheckItem NVARCHAR(100),
    Expected NVARCHAR(50),
    Actual NVARCHAR(50),
    Status NVARCHAR(10)
);

-- 1. CSE Faculty Count = 26
DECLARE @CSETeacherCount INT = (SELECT COUNT(*) FROM Teachers WHERE DepartmentId = 1);
INSERT INTO @Results VALUES ('CSE Faculty Count', '26', CAST(@CSETeacherCount AS NVARCHAR(50)), CASE WHEN @CSETeacherCount = 26 THEN 'PASS' ELSE 'FAIL' END);

-- 2. External Instructors Count = 5
DECLARE @ExtTeacherCount INT = (SELECT COUNT(*) FROM Teachers WHERE DepartmentId = 2);
INSERT INTO @Results VALUES ('External Instructors Count', '5', CAST(@ExtTeacherCount AS NVARCHAR(50)), CASE WHEN @ExtTeacherCount = 5 THEN 'PASS' ELSE 'FAIL' END);

-- 3. Total Teachers Count = 31
DECLARE @TotalTeacherCount INT = (SELECT COUNT(*) FROM Teachers);
INSERT INTO @Results VALUES ('Total Teachers Count', '31', CAST(@TotalTeacherCount AS NVARCHAR(50)), CASE WHEN @TotalTeacherCount = 31 THEN 'PASS' ELSE 'FAIL' END);

-- 4. Student Count = 62 (2023-2024 cohort, Level-2 Semester-II)
DECLARE @StudentCount INT = (SELECT COUNT(*) FROM Students);
INSERT INTO @Results VALUES ('Student Count', '62', CAST(@StudentCount AS NVARCHAR(50)), CASE WHEN @StudentCount = 62 THEN 'PASS' ELSE 'FAIL' END);

-- 5. Total Semesters Count = 5 (1st, 2nd, 4th, 6th, 7th)
DECLARE @SemesterCount INT = (SELECT COUNT(*) FROM Semesters WHERE SemesterNumber IN (1, 2, 4, 6, 7));
INSERT INTO @Results VALUES ('Imported Semesters Count', '5', CAST(@SemesterCount AS NVARCHAR(50)), CASE WHEN @SemesterCount = 5 THEN 'PASS' ELSE 'FAIL' END);

-- 6. Total Courses Count = 47
DECLARE @CourseCount INT = (SELECT COUNT(*) FROM Courses);
INSERT INTO @Results VALUES ('Total Course Count', '47', CAST(@CourseCount AS NVARCHAR(50)), CASE WHEN @CourseCount = 47 THEN 'PASS' ELSE 'FAIL' END);

-- 7. 4th-Semester Courses = 10
DECLARE @Sem4CourseCount INT = (SELECT COUNT(*) FROM Courses WHERE SemesterNumber = 4);
INSERT INTO @Results VALUES ('4th-Semester Courses', '10', CAST(@Sem4CourseCount AS NVARCHAR(50)), CASE WHEN @Sem4CourseCount = 10 THEN 'PASS' ELSE 'FAIL' END);

-- 8. Official Classrooms = 5
DECLARE @ClassroomCount INT = (SELECT COUNT(*) FROM Rooms WHERE Type = 'Classroom' AND RoomNumber IN ('301', '302', '303', '501', 'Virtual Classroom'));
INSERT INTO @Results VALUES ('Official Classrooms', '5', CAST(@ClassroomCount AS NVARCHAR(50)), CASE WHEN @ClassroomCount = 5 THEN 'PASS' ELSE 'FAIL' END);

-- 9. Official CSE Laboratories = 5
DECLARE @LabCount INT = (SELECT COUNT(*) FROM Rooms WHERE Type = 'Laboratory' AND RoomNumber IN ('CIT Lab', 'ACL Lab', 'Mobile Lab', 'Networking Lab', 'DLD Lab'));
INSERT INTO @Results VALUES ('Official CSE Laboratories', '5', CAST(@LabCount AS NVARCHAR(50)), CASE WHEN @LabCount = 5 THEN 'PASS' ELSE 'FAIL' END);

-- 10. Shared / External Resources = 2 (PME Lab, Library 1st Floor)
DECLARE @SharedCount INT = (SELECT COUNT(*) FROM Rooms WHERE RoomNumber IN ('PME Lab', 'Library 1st Floor'));
INSERT INTO @Results VALUES ('Shared/External Resources', '2', CAST(@SharedCount AS NVARCHAR(50)), CASE WHEN @SharedCount = 2 THEN 'PASS' ELSE 'FAIL' END);

-- 11. Room Allocation Group = 1 (CR-303/501)
DECLARE @GroupRoomCount INT = (SELECT COUNT(*) FROM Rooms WHERE RoomNumber = 'CR-303/501');
INSERT INTO @Results VALUES ('Room Allocation Group', '1', CAST(@GroupRoomCount AS NVARCHAR(50)), CASE WHEN @GroupRoomCount = 1 THEN 'PASS' ELSE 'FAIL' END);

-- 12. Total Resources Count = 13
DECLARE @TotalRoomsCount INT = (SELECT COUNT(*) FROM Rooms);
INSERT INTO @Results VALUES ('Total Resources Inventory', '13', CAST(@TotalRoomsCount AS NVARCHAR(50)), CASE WHEN @TotalRoomsCount = 13 THEN 'PASS' ELSE 'FAIL' END);

-- 13. Total Baseline Schedules = 127
DECLARE @ScheduleCount INT = (SELECT COUNT(*) FROM ClassSchedules);
INSERT INTO @Results VALUES ('Total Baseline Schedules', '127', CAST(@ScheduleCount AS NVARCHAR(50)), CASE WHEN @ScheduleCount = 127 THEN 'PASS' ELSE 'FAIL' END);

-- 14. Murad Sir Verified (TeacherId = 1)
DECLARE @MuradSirExists INT = (
    SELECT COUNT(*) 
    FROM Teachers t 
    INNER JOIN Users u ON t.UserId = u.UserId 
    WHERE t.TeacherId = 1 AND u.FullName = 'Golam Md. Muradul Bashir'
);
INSERT INTO @Results VALUES ('Murad Sir (TeacherId=1)', '1', CAST(@MuradSirExists AS NVARCHAR(50)), CASE WHEN @MuradSirExists = 1 THEN 'PASS' ELSE 'FAIL' END);

-- 15. ABK Verified (Professor Abul Basher Khan)
DECLARE @ABKExists INT = (
    SELECT COUNT(*) 
    FROM Teachers t 
    INNER JOIN Users u ON t.UserId = u.UserId 
    WHERE t.LecturerInitials = 'ABK' AND u.FullName = 'Professor Abul Basher Khan' AND t.DepartmentId = 2
);
INSERT INTO @Results VALUES ('ABK (Professor Abul Basher Khan)', '1', CAST(@ABKExists AS NVARCHAR(50)), CASE WHEN @ABKExists = 1 THEN 'PASS' ELSE 'FAIL' END);

-- 16. Duplicate Room Names = 0
DECLARE @DupRooms INT = (SELECT ISNULL(SUM(Cnt - 1), 0) FROM (SELECT RoomNumber, COUNT(*) AS Cnt FROM Rooms GROUP BY RoomNumber HAVING COUNT(*) > 1) d);
INSERT INTO @Results VALUES ('Duplicate Room Names', '0', CAST(@DupRooms AS NVARCHAR(50)), CASE WHEN @DupRooms = 0 THEN 'PASS' ELSE 'FAIL' END);

-- 17. Duplicate Course Codes = 0
DECLARE @DupCourses INT = (SELECT ISNULL(SUM(Cnt - 1), 0) FROM (SELECT CourseCode, COUNT(*) AS Cnt FROM Courses GROUP BY CourseCode HAVING COUNT(*) > 1) d);
INSERT INTO @Results VALUES ('Duplicate Course Codes', '0', CAST(@DupCourses AS NVARCHAR(50)), CASE WHEN @DupCourses = 0 THEN 'PASS' ELSE 'FAIL' END);

-- 18. Duplicate Routine Blocks (Day, Slot, Room) = 0
DECLARE @DupSchedules INT = (
    SELECT ISNULL(SUM(Cnt - 1), 0) 
    FROM (
        SELECT DayOfWeek, SlotNumber, RoomId, COUNT(*) AS Cnt 
        FROM ClassSchedules 
        GROUP BY DayOfWeek, SlotNumber, RoomId 
        HAVING COUNT(*) > 1
    ) d
);
INSERT INTO @Results VALUES ('Duplicate Room Schedules', '0', CAST(@DupSchedules AS NVARCHAR(50)), CASE WHEN @DupSchedules = 0 THEN 'PASS' ELSE 'FAIL' END);

-- 19. Broken Schedule Room Foreign Keys = 0
DECLARE @BrokenScheduleRooms INT = (SELECT COUNT(*) FROM ClassSchedules cs LEFT JOIN Rooms r ON cs.RoomId = r.RoomId WHERE r.RoomId IS NULL);
INSERT INTO @Results VALUES ('Broken Schedule Room FKs', '0', CAST(@BrokenScheduleRooms AS NVARCHAR(50)), CASE WHEN @BrokenScheduleRooms = 0 THEN 'PASS' ELSE 'FAIL' END);

-- 20. Broken Schedule Primary Teacher Foreign Keys = 0
DECLARE @BrokenPrimaryTeachers INT = (SELECT COUNT(*) FROM ClassSchedules cs LEFT JOIN Teachers t ON cs.TeacherId = t.TeacherId WHERE t.TeacherId IS NULL);
INSERT INTO @Results VALUES ('Broken Primary Teacher FKs', '0', CAST(@BrokenPrimaryTeachers AS NVARCHAR(50)), CASE WHEN @BrokenPrimaryTeachers = 0 THEN 'PASS' ELSE 'FAIL' END);

-- 21. Broken Schedule Secondary Teacher Foreign Keys = 0
DECLARE @BrokenSecTeachers INT = (SELECT COUNT(*) FROM ClassSchedules cs LEFT JOIN Teachers t ON cs.SecondaryTeacherId = t.TeacherId WHERE cs.SecondaryTeacherId IS NOT NULL AND t.TeacherId IS NULL);
INSERT INTO @Results VALUES ('Broken Secondary Teacher FKs', '0', CAST(@BrokenSecTeachers AS NVARCHAR(50)), CASE WHEN @BrokenSecTeachers = 0 THEN 'PASS' ELSE 'FAIL' END);

-- 22. Broken Schedule Offering Foreign Keys = 0
DECLARE @BrokenOfferings INT = (SELECT COUNT(*) FROM ClassSchedules cs LEFT JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId WHERE co.OfferingId IS NULL);
INSERT INTO @Results VALUES ('Broken Schedule Offering FKs', '0', CAST(@BrokenOfferings AS NVARCHAR(50)), CASE WHEN @BrokenOfferings = 0 THEN 'PASS' ELSE 'FAIL' END);

-- 23. Stale Fake Rooms Absent
DECLARE @StaleRoomCount INT = (
    SELECT COUNT(*) 
    FROM Rooms 
    WHERE RoomNumber IN ('Room 105', 'Room 204', 'Software Lab 1', 'Network Lab')
);
INSERT INTO @Results VALUES ('Stale Fake Rooms Absent', '0', CAST(@StaleRoomCount AS NVARCHAR(50)), CASE WHEN @StaleRoomCount = 0 THEN 'PASS' ELSE 'FAIL' END);

-- Print Results
SELECT CheckItem, Expected, Actual, Status FROM @Results;

DECLARE @TotalChecks INT = (SELECT COUNT(*) FROM @Results);
DECLARE @PassedChecks INT = (SELECT COUNT(*) FROM @Results WHERE Status = 'PASS');
DECLARE @FailedChecks INT = (SELECT COUNT(*) FROM @Results WHERE Status = 'FAIL');

PRINT '----------------------------------------------------------------------------';
PRINT CONCAT('PSTU CSE BASELINE VALIDATION: ', @PassedChecks, ' / ', @TotalChecks, ' CHECKS PASSED. (FAILURES: ', @FailedChecks, ')');
PRINT '----------------------------------------------------------------------------';

IF @FailedChecks = 0
    PRINT '✓ PSTU CSE BASELINE ROUTINE VERIFICATION SUCCEEDED — 100% PASS.';
ELSE
    PRINT '⚠ PSTU CSE BASELINE ROUTINE VERIFICATION FAILED!';
GO
