-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 04: Indexes (Query Optimization & Concurrency Performance)
-- Target: Microsoft SQL Server
-- ============================================================================

USE CampusSyncDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- 1. SCHEDULING & CONFLICT DETECTION INDEXES
-- ============================================================================

-- Teacher schedule lookup by DayOfWeek & SlotNumber
DROP INDEX IF EXISTS IX_ClassSchedules_Teacher_Day_Slot ON ClassSchedules;
CREATE NONCLUSTERED INDEX IX_ClassSchedules_Teacher_Day_Slot
ON ClassSchedules (TeacherId, DayOfWeek, SlotNumber)
INCLUDE (OfferingId, RoomId, IsVerified);
GO

-- Section schedule lookup for student timetables
DROP INDEX IF EXISTS IX_ClassSchedules_Offering_Day_Slot ON ClassSchedules;
CREATE NONCLUSTERED INDEX IX_ClassSchedules_Offering_Day_Slot
ON ClassSchedules (OfferingId, DayOfWeek, SlotNumber)
INCLUDE (RoomId, TeacherId);
GO

-- Room occupancy lookup in master routine
DROP INDEX IF EXISTS IX_ClassSchedules_Room_Day_Slot ON ClassSchedules;
CREATE NONCLUSTERED INDEX IX_ClassSchedules_Room_Day_Slot
ON ClassSchedules (RoomId, DayOfWeek, SlotNumber)
INCLUDE (OfferingId, TeacherId);
GO

-- Class Confirmations lookup by Schedule & ClassDate (Confirmation status checks)
DROP INDEX IF EXISTS IX_ClassConfirmations_Date_Status ON ClassConfirmations;
CREATE NONCLUSTERED INDEX IX_ClassConfirmations_Date_Status
ON ClassConfirmations (ClassDate, ConfirmationStatus)
INCLUDE (ScheduleId, TeacherId, Deadline, ConfirmedAt);
GO

DROP INDEX IF EXISTS IX_ClassConfirmations_Teacher_Date ON ClassConfirmations;
CREATE NONCLUSTERED INDEX IX_ClassConfirmations_Teacher_Date
ON ClassConfirmations (TeacherId, ClassDate, ConfirmationStatus)
INCLUDE (ScheduleId, Deadline);
GO

-- Active Slot Reservations: Filtered Unique Index to prevent double booking of reservations!
-- A room cannot be reserved twice for the exact same date & slot while active
DROP INDEX IF EXISTS UQ_SlotReservations_Room_Date_Slot_Active ON SlotReservations;
CREATE UNIQUE NONCLUSTERED INDEX UQ_SlotReservations_Room_Date_Slot_Active
ON SlotReservations (RoomId, ClassDate, SlotNumber)
WHERE ReservationStatus IN ('Pending', 'Reserved');
GO

-- Reserving Teacher conflict index: A teacher cannot hold two active reservations for the same date & slot
DROP INDEX IF EXISTS UQ_SlotReservations_Teacher_Date_Slot_Active ON SlotReservations;
CREATE UNIQUE NONCLUSTERED INDEX UQ_SlotReservations_Teacher_Date_Slot_Active
ON SlotReservations (ReservingTeacherId, ClassDate, SlotNumber)
WHERE ReservationStatus IN ('Pending', 'Reserved');
GO

-- Released Slot Reservation uniqueness: A released slot occurrence cannot be reserved more than once while active (BR-04)
DROP INDEX IF EXISTS UQ_SlotReservations_OriginalSchedule_Date_Active ON SlotReservations;
CREATE UNIQUE NONCLUSTERED INDEX UQ_SlotReservations_OriginalSchedule_Date_Active
ON SlotReservations (OriginalScheduleId, ClassDate)
WHERE ReservationStatus IN ('Pending', 'Reserved');
GO

-- Slot Reservations lookup by ClassDate & OriginalScheduleId
DROP INDEX IF EXISTS IX_SlotReservations_OriginalSchedule_Date ON SlotReservations;
CREATE NONCLUSTERED INDEX IX_SlotReservations_OriginalSchedule_Date
ON SlotReservations (OriginalScheduleId, ClassDate, ReservationStatus)
INCLUDE (ReservingTeacherId, RoomId, TargetOfferingId);
GO

-- Reserving Teacher lookup for teacher dashboard/reservations page
DROP INDEX IF EXISTS IX_SlotReservations_Teacher_Date ON SlotReservations;
CREATE NONCLUSTERED INDEX IX_SlotReservations_Teacher_Date
ON SlotReservations (ReservingTeacherId, ClassDate, ReservationStatus)
INCLUDE (SlotNumber, RoomId, TargetOfferingId, Purpose, ReservedAt);
GO

-- ============================================================================
-- 2. ACADEMIC STRUCTURE & ENROLLMENT INDEXES
-- ============================================================================

-- Student course enrollments by student
DROP INDEX IF EXISTS IX_CourseEnrollments_StudentId ON CourseEnrollments;
CREATE NONCLUSTERED INDEX IX_CourseEnrollments_StudentId
ON CourseEnrollments (StudentId, Status)
INCLUDE (OfferingId, EnrolledAt);
GO

-- Student course enrollments by offering (for class lists)
DROP INDEX IF EXISTS IX_CourseEnrollments_OfferingId ON CourseEnrollments;
CREATE NONCLUSTERED INDEX IX_CourseEnrollments_OfferingId
ON CourseEnrollments (OfferingId, Status)
INCLUDE (StudentId, EnrolledAt);
GO

-- Course offerings by Semester & Section (for section timetables)
DROP INDEX IF EXISTS IX_CourseOfferings_Semester_Section ON CourseOfferings;
CREATE NONCLUSTERED INDEX IX_CourseOfferings_Semester_Section
ON CourseOfferings (SemesterId, SectionId, IsActive)
INCLUDE (CourseId, PrimaryTeacherId);
GO

-- Students by Section & Semester (for CR and class directories)
DROP INDEX IF EXISTS IX_Students_Section_Semester ON Students;
CREATE NONCLUSTERED INDEX IX_Students_Section_Semester
ON Students (SectionId, SemesterId, Status)
INCLUDE (UserId, StudentIdNumber);
GO

-- ============================================================================
-- 3. COURSE WORKSPACE (Resources, Notices, Assignments)
-- ============================================================================

-- Course resources by Offering
DROP INDEX IF EXISTS IX_CourseResources_OfferingId ON CourseResources;
CREATE NONCLUSTERED INDEX IX_CourseResources_OfferingId
ON CourseResources (OfferingId, UploadedAt DESC)
INCLUDE (Title, FileType, FileSize, StoragePath, UploadedByUserId);
GO

-- Notices by Audience Scope and publishing timestamp (for student/teacher feeds)
DROP INDEX IF EXISTS IX_Notices_Audience_Date ON Notices;
CREATE NONCLUSTERED INDEX IX_Notices_Audience_Date
ON Notices (AudienceScope, PublishedAt DESC)
INCLUDE (Title, AuthorUserId, AuthorRole, DepartmentId, SemesterId, SectionId, IsActive);
GO

DROP INDEX IF EXISTS IX_Notices_Section_Date ON Notices;
CREATE NONCLUSTERED INDEX IX_Notices_Section_Date
ON Notices (SectionId, PublishedAt DESC)
WHERE SectionId IS NOT NULL;
GO

-- Assignments by Offering & Deadline
DROP INDEX IF EXISTS IX_Assignments_Offering_Deadline ON Assignments;
CREATE NONCLUSTERED INDEX IX_Assignments_Offering_Deadline
ON Assignments (OfferingId, Deadline ASC)
INCLUDE (TeacherId, Title, MaxMarks);
GO

-- Assignment Submissions by Assignment & Student
DROP INDEX IF EXISTS IX_AssignmentSubmissions_Assignment_Student ON AssignmentSubmissions;
CREATE NONCLUSTERED INDEX IX_AssignmentSubmissions_Assignment_Student
ON AssignmentSubmissions (AssignmentId, StudentId, Status)
INCLUDE (SubmittedAt, IsLate, MarksAwarded);
GO

-- Assignment Extensions lookup
DROP INDEX IF EXISTS IX_AssignmentExtensions_Assignment_Student ON AssignmentExtensions;
CREATE NONCLUSTERED INDEX IX_AssignmentExtensions_Assignment_Student
ON AssignmentExtensions (AssignmentId, StudentId)
INCLUDE (ExtendedDeadline, GrantedByTeacherId);
GO

-- Course Discussions lookup
DROP INDEX IF EXISTS IX_CourseDiscussions_OfferingId_ParentDiscussionId ON CourseDiscussions;
CREATE NONCLUSTERED INDEX IX_CourseDiscussions_OfferingId_ParentDiscussionId
ON CourseDiscussions (OfferingId, ParentDiscussionId, CreatedAt)
INCLUDE (AuthorUserId, AuthorRole, Title, IsHidden);
GO

DROP INDEX IF EXISTS IX_CourseDiscussions_AuthorUserId ON CourseDiscussions;
CREATE NONCLUSTERED INDEX IX_CourseDiscussions_AuthorUserId
ON CourseDiscussions (AuthorUserId, CreatedAt DESC);
GO

-- ============================================================================
-- 4. NOTIFICATIONS & AUDIT TRAIL INDEXES
-- ============================================================================

-- Notifications by user and read status (for instant bell icon badge & dropdowns)
DROP INDEX IF EXISTS IX_Notifications_User_Read_Date ON Notifications;
CREATE NONCLUSTERED INDEX IX_Notifications_User_Read_Date
ON Notifications (UserId, IsRead, CreatedAt DESC)
INCLUDE (Title, Message, Type, Category, RelatedEntityType, RelatedEntityId);
GO

-- Audit Logs chronological ordering and filtering
DROP INDEX IF EXISTS IX_AuditLogs_Timestamp ON AuditLogs;
CREATE NONCLUSTERED INDEX IX_AuditLogs_Timestamp
ON AuditLogs (Timestamp DESC)
INCLUDE (ActorUserId, ActorName, ActorRole, Action, Category, EntityType, EntityId);
GO

DROP INDEX IF EXISTS IX_AuditLogs_Category_Date ON AuditLogs;
CREATE NONCLUSTERED INDEX IX_AuditLogs_Category_Date
ON AuditLogs (Category, Timestamp DESC)
INCLUDE (ActorUserId, Action, EntityType, EntityId, Target);
GO

DROP INDEX IF EXISTS IX_AuditLogs_Actor_Date ON AuditLogs;
CREATE NONCLUSTERED INDEX IX_AuditLogs_Actor_Date
ON AuditLogs (ActorUserId, Timestamp DESC)
INCLUDE (Action, Category, EntityType, EntityId);
GO

PRINT '✓ Indexes created successfully.';
GO
