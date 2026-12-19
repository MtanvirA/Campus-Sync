-- ============================================================================
-- CAMPUS SYNC — SCRIPT 11: OCCUPANCY & CONFLICT DETECTION AUDIT
-- ============================================================================
USE CampusSyncDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

PRINT '============================================================================';
PRINT 'GLOBAL TEACHER & RESOURCE OCCUPANCY CONFLICT TEST AUDIT';
PRINT '============================================================================';

-- Overlap Rule:
-- Existing.StartTime < Requested.EndTime AND Existing.EndTime > Requested.StartTime

DECLARE @Results TABLE (
    Category VARCHAR(50),
    TestCase VARCHAR(100),
    EntityName VARCHAR(100),
    DayOfWeek INT,
    ReqStart TIME,
    ReqEnd TIME,
    ExistingBlocks INT,
    ExpectedResult VARCHAR(20),
    ActualResult VARCHAR(20),
    Status VARCHAR(10)
);

-- ----------------------------------------------------------------------------
-- 1. TEACHER OCCUPANCY TESTS (Murad Sir: TeacherId = 1)
-- Murad Sir has Sunday P1: 09:00-09:40 (4th Sem CCE-221)
-- Murad Sir has Sunday P5: 12:00-12:40 (7th Sem CCE-415)
-- ----------------------------------------------------------------------------

-- Test 1.1: Exact Same-Time Overlap (Sunday 09:00 - 09:40)
DECLARE @cnt INT;
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE (cs.TeacherId = 1 OR cs.SecondaryTeacherId = 1)
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '09:40:00' AND ts.EndTime > '09:00:00';

INSERT INTO @Results VALUES (
    'Teacher Occupancy', 'Exact Overlap (P1)', 'Golam Md. Muradul Bashir', 1, '09:00:00', '09:40:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt > 0 THEN 'OVERLAP' ELSE 'NO OVERLAP' END,
    CASE WHEN @cnt > 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 1.2: Partial Overlap Start (Sunday 08:50 - 09:20)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE (cs.TeacherId = 1 OR cs.SecondaryTeacherId = 1)
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '09:20:00' AND ts.EndTime > '08:50:00';

INSERT INTO @Results VALUES (
    'Teacher Occupancy', 'Partial Overlap Start', 'Golam Md. Muradul Bashir', 1, '08:50:00', '09:20:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt > 0 THEN 'OVERLAP' ELSE 'NO OVERLAP' END,
    CASE WHEN @cnt > 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 1.3: Partial Overlap End (Sunday 09:20 - 10:00)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE (cs.TeacherId = 1 OR cs.SecondaryTeacherId = 1)
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '10:00:00' AND ts.EndTime > '09:20:00';

INSERT INTO @Results VALUES (
    'Teacher Occupancy', 'Partial Overlap End', 'Golam Md. Muradul Bashir', 1, '09:20:00', '10:00:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt > 0 THEN 'OVERLAP' ELSE 'NO OVERLAP' END,
    CASE WHEN @cnt > 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 1.4: Boundary Touching Before (Sunday 08:20 - 09:00)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE (cs.TeacherId = 1 OR cs.SecondaryTeacherId = 1)
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '09:00:00' AND ts.EndTime > '08:20:00';

INSERT INTO @Results VALUES (
    'Teacher Occupancy', 'Boundary Touching Before', 'Golam Md. Muradul Bashir', 1, '08:20:00', '09:00:00',
    @cnt, 'NO OVERLAP', CASE WHEN @cnt = 0 THEN 'NO OVERLAP' ELSE 'OVERLAP' END,
    CASE WHEN @cnt = 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 1.5: Boundary Touching Lunch Break After P5 (Sunday 12:40 - 13:20)
-- P5 ends at 12:40, P6 starts at 14:15.
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE (cs.TeacherId = 1 OR cs.SecondaryTeacherId = 1)
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '13:20:00' AND ts.EndTime > '12:40:00';

INSERT INTO @Results VALUES (
    'Teacher Occupancy', 'Boundary Touching After P5', 'Golam Md. Muradul Bashir', 1, '12:40:00', '13:20:00',
    @cnt, 'NO OVERLAP', CASE WHEN @cnt = 0 THEN 'NO OVERLAP' ELSE 'OVERLAP' END,
    CASE WHEN @cnt = 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 1.6: Cross-Semester Check (Dr. Md Abdul Masud: TeacherId = 8)
-- MAM teaches 6th Sem CIT-323 at P1 (09:00-09:40) AND 7th Sem CIT-411 at P2 (09:45-10:25)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE (cs.TeacherId = 8 OR cs.SecondaryTeacherId = 8)
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '10:25:00' AND ts.EndTime > '09:00:00';

INSERT INTO @Results VALUES (
    'Cross-Semester Teacher', 'Multi-Sem Occupancy (6th & 7th)', 'Dr. Md Abdul Masud', 1, '09:00:00', '10:25:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt >= 2 THEN 'OVERLAP' ELSE 'FAIL' END,
    CASE WHEN @cnt >= 2 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 1.7: Cross-Semester Check (Dr. Md. Samsuzzaman: TeacherId = 2)
-- MSZ teaches 2nd Sem (P1), 4th Sem (P3), 7th Sem (P5) on Sunday
SELECT @cnt = COUNT(DISTINCT co.SemesterId)
FROM ClassSchedules cs
JOIN CourseOfferings co ON cs.OfferingId = co.OfferingId
WHERE (cs.TeacherId = 2 OR cs.SecondaryTeacherId = 2)
  AND cs.DayOfWeek = 1;

INSERT INTO @Results VALUES (
    'Cross-Semester Teacher', 'Teaches Across 3 Semesters on Sun', 'Dr. Md. Samsuzzaman', 1, '09:00:00', '16:00:00',
    @cnt, '3 SEMESTERS', CAST(@cnt AS VARCHAR) + ' SEMESTERS',
    CASE WHEN @cnt = 3 THEN 'PASS' ELSE 'FAIL' END
);

-- ----------------------------------------------------------------------------
-- 2. RESOURCE OCCUPANCY TESTS (CR-302: RoomId = 2)
-- 7th Semester occupies CR-302 on Sunday at P2 (09:45-10:25) and P5 (12:00-12:40)
-- ----------------------------------------------------------------------------

-- Test 2.1: CR-302 Exact Overlap during P2 (09:45 - 10:25)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE cs.RoomId = 2
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '10:25:00' AND ts.EndTime > '09:45:00';

INSERT INTO @Results VALUES (
    'Resource Occupancy', 'CR-302 Exact Overlap (P2)', 'CR-302', 1, '09:45:00', '10:25:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt > 0 THEN 'OVERLAP' ELSE 'NO OVERLAP' END,
    CASE WHEN @cnt > 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 2.2: CR-302 Partial Overlap (09:30 - 10:00)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE cs.RoomId = 2
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '10:00:00' AND ts.EndTime > '09:30:00';

INSERT INTO @Results VALUES (
    'Resource Occupancy', 'CR-302 Partial Overlap', 'CR-302', 1, '09:30:00', '10:00:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt > 0 THEN 'OVERLAP' ELSE 'NO OVERLAP' END,
    CASE WHEN @cnt > 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 2.3: CR-302 Boundary Touching Before P2 (09:00 - 09:45)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE cs.RoomId = 2
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '09:45:00' AND ts.EndTime > '09:00:00';

INSERT INTO @Results VALUES (
    'Resource Occupancy', 'CR-302 Boundary Touching Before', 'CR-302', 1, '09:00:00', '09:45:00',
    @cnt, 'NO OVERLAP', CASE WHEN @cnt = 0 THEN 'NO OVERLAP' ELSE 'OVERLAP' END,
    CASE WHEN @cnt = 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 2.4: CR-302 Boundary Touching After P2 (10:25 - 11:15)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE cs.RoomId = 2
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '11:15:00' AND ts.EndTime > '10:25:00';

INSERT INTO @Results VALUES (
    'Resource Occupancy', 'CR-302 Boundary Touching After', 'CR-302', 1, '10:25:00', '11:15:00',
    @cnt, 'NO OVERLAP', CASE WHEN @cnt = 0 THEN 'NO OVERLAP' ELSE 'OVERLAP' END,
    CASE WHEN @cnt = 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 2.5: PME Lab (RoomId = 11) Shared Resource Occupancy (Sunday P1: 09:00-09:40)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE cs.RoomId = 11
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '09:40:00' AND ts.EndTime > '09:00:00';

INSERT INTO @Results VALUES (
    'Resource Occupancy', 'PME Lab Exact Overlap (P1)', 'PME Lab', 1, '09:00:00', '09:40:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt > 0 THEN 'OVERLAP' ELSE 'NO OVERLAP' END,
    CASE WHEN @cnt > 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Test 2.6: Library 1st Floor (RoomId = 12) Shared Resource Occupancy (Sunday P2: 09:45-10:25)
SELECT @cnt = COUNT(*)
FROM ClassSchedules cs
JOIN TimeSlots ts ON cs.SlotNumber = ts.SlotNumber
WHERE cs.RoomId = 12
  AND cs.DayOfWeek = 1
  AND ts.StartTime < '10:25:00' AND ts.EndTime > '09:45:00';

INSERT INTO @Results VALUES (
    'Resource Occupancy', 'Library 1st Fl Exact Overlap', 'Library 1st Floor', 1, '09:45:00', '10:25:00',
    @cnt, 'OVERLAP', CASE WHEN @cnt > 0 THEN 'OVERLAP' ELSE 'NO OVERLAP' END,
    CASE WHEN @cnt > 0 THEN 'PASS' ELSE 'FAIL' END
);

-- Output Results Table
SELECT 
    Category,
    TestCase,
    EntityName,
    ReqStart,
    ReqEnd,
    ExpectedResult,
    ActualResult,
    Status
FROM @Results;

-- Summary
DECLARE @totalTests INT = (SELECT COUNT(*) FROM @Results);
DECLARE @passedTests INT = (SELECT COUNT(*) FROM @Results WHERE Status = 'PASS');

PRINT '----------------------------------------------------------------------------';
PRINT 'OCCUPANCY & CONFLICT AUDIT: ' + CAST(@passedTests AS VARCHAR) + ' / ' + CAST(@totalTests AS VARCHAR) + ' TESTS PASSED.';
PRINT '----------------------------------------------------------------------------';

IF @passedTests = @totalTests
    PRINT '✓ ALL GLOBAL OCCUPANCY AND CONFLICT RULES SATISFIED (100% PASS)';
ELSE
    PRINT '✗ OCCUPANCY CONFLICT VIOLATIONS DETECTED';
GO
