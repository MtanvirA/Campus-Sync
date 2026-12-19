-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 03: Constraints (Foreign Keys, Unique Keys, Check Constraints)
-- Target: Microsoft SQL Server
-- ============================================================================

USE CampusSyncDB;
GO

-- ============================================================================
-- 1. UNIQUE CONSTRAINTS
-- ============================================================================

-- Users: Email must be unique
ALTER TABLE Users
ADD CONSTRAINT UQ_Users_Email UNIQUE (Email);
GO

-- Departments: Department code unique
ALTER TABLE Departments
ADD CONSTRAINT UQ_Departments_Code UNIQUE (Code);
GO

-- Semesters: Unique semester per batch & academic year
ALTER TABLE Semesters
ADD CONSTRAINT UQ_Semesters_Batch_Semester UNIQUE (Batch, SemesterNumber, AcademicYear);
GO

-- Sections: Unique section name per department & semester
ALTER TABLE Sections
ADD CONSTRAINT UQ_Sections_Dept_Sem_Name UNIQUE (DepartmentId, SemesterId, SectionName);
GO

-- Students: Student ID / Roll number unique
ALTER TABLE Students
ADD CONSTRAINT UQ_Students_StudentIdNumber UNIQUE (StudentIdNumber);
GO

-- Rooms: Room number / label unique across university
ALTER TABLE Rooms
ADD CONSTRAINT UQ_Rooms_RoomNumber UNIQUE (RoomNumber);
GO

-- Courses: Course code unique across university
ALTER TABLE Courses
ADD CONSTRAINT UQ_Courses_CourseCode UNIQUE (CourseCode);
GO

-- CourseOfferings: One offering per course, semester, and section
ALTER TABLE CourseOfferings
ADD CONSTRAINT UQ_CourseOfferings_Course_Sem_Sec UNIQUE (CourseId, SemesterId, SectionId);
GO

-- CourseEnrollments: Student cannot enroll twice in same course offering (BR-09)
ALTER TABLE CourseEnrollments
ADD CONSTRAINT UQ_CourseEnrollments_Student_Offering UNIQUE (StudentId, OfferingId);
GO

-- ClassSchedules: Room collision prevention in master routine (BR-06)
ALTER TABLE ClassSchedules
ADD CONSTRAINT UQ_ClassSchedules_Day_Slot_Room UNIQUE (DayOfWeek, SlotNumber, RoomId);
GO

-- ClassSchedules: In a multi-semester schedule with distinct effective dates, teacher occupancy
-- and busy-time conflicts are evaluated globally across all semesters via ConflictDetectionService.
GO

-- ClassConfirmations: Exactly one confirmation record per daily schedule occurrence (BR-01)
ALTER TABLE ClassConfirmations
ADD CONSTRAINT UQ_ClassConfirmations_Schedule_ClassDate UNIQUE (ScheduleId, ClassDate);
GO

-- AssignmentExtensions: Exactly one extension per student per assignment (BR-11)
ALTER TABLE AssignmentExtensions
ADD CONSTRAINT UQ_AssignmentExtensions_Assignment_Student UNIQUE (AssignmentId, StudentId);
GO

-- AssignmentSubmissions: Exactly one submission record per student per assignment
ALTER TABLE AssignmentSubmissions
ADD CONSTRAINT UQ_AssignmentSubmissions_Assignment_Student UNIQUE (AssignmentId, StudentId);
GO

-- ============================================================================
-- 2. CHECK CONSTRAINTS
-- ============================================================================

-- Users: Valid platform roles
ALTER TABLE Users
ADD CONSTRAINT CK_Users_Role CHECK (Role IN ('admin', 'teacher', 'student', 'cr'));
GO

-- Semesters: Academic semester numbering and valid dates
ALTER TABLE Semesters
ADD CONSTRAINT CK_Semesters_SemesterNumber CHECK (SemesterNumber BETWEEN 1 AND 8),
    CONSTRAINT CK_Semesters_Dates CHECK (EndDate >= StartDate);
GO

-- Teachers: Status constraint
ALTER TABLE Teachers
ADD CONSTRAINT CK_Teachers_Status CHECK (Status IN ('Active', 'On leave', 'Retired'));
GO

-- Students: Status constraint
ALTER TABLE Students
ADD CONSTRAINT CK_Students_Status CHECK (Status IN ('Active', 'Inactive', 'Graduated', 'Suspended'));
GO

-- Rooms: Valid capacity and room classifications
ALTER TABLE Rooms
ADD CONSTRAINT CK_Rooms_Capacity CHECK (Capacity > 0),
    CONSTRAINT CK_Rooms_Type CHECK (Type IN ('Classroom', 'Laboratory', 'Study Space', 'Auditorium', 'Shared / External Resource', 'Shared Resource'));
GO

-- Courses: Valid academic credits and classifications
ALTER TABLE Courses
ADD CONSTRAINT CK_Courses_Credits CHECK (Credits >= 0 AND Credits <= 6.00),
    CONSTRAINT CK_Courses_SemesterNumber CHECK (SemesterNumber BETWEEN 1 AND 8),
    CONSTRAINT CK_Courses_CourseType CHECK (CourseType IN ('Theory', 'Sessional'));
GO

-- TimeSlots: Slot sequence and chronologically valid periods
ALTER TABLE TimeSlots
ADD CONSTRAINT CK_TimeSlots_SlotNumber CHECK (SlotNumber BETWEEN 1 AND 7),
    CONSTRAINT CK_TimeSlots_TimeRange CHECK (EndTime > StartTime);
GO

-- ClassSchedules: Day of week (1=Sunday, 2=Monday, 3=Tuesday, 4=Wednesday, 5=Thursday, 6=Friday, 7=Saturday)
ALTER TABLE ClassSchedules
ADD CONSTRAINT CK_ClassSchedules_DayOfWeek CHECK (DayOfWeek BETWEEN 1 AND 7);
GO

-- ClassConfirmations: Controlled confirmation states (BR-01, BR-02)
ALTER TABLE ClassConfirmations
ADD CONSTRAINT CK_ClassConfirmations_Status CHECK (ConfirmationStatus IN ('Pending', 'Confirmed', 'Declined', 'AutoReleased'));
GO

-- SlotReservations: Controlled reservation states (BR-03, BR-04)
ALTER TABLE SlotReservations
ADD CONSTRAINT CK_SlotReservations_Status CHECK (ReservationStatus IN ('Pending', 'Reserved', 'Cancelled', 'Completed'));
GO

-- CourseResources: Storage path required
ALTER TABLE CourseResources
ADD CONSTRAINT CK_CourseResources_Path CHECK (LEN(TRIM(StoragePath)) > 0);
GO

-- Notices: Scope & author role constraints (BR-08)
ALTER TABLE Notices
ADD CONSTRAINT CK_Notices_AudienceScope CHECK (AudienceScope IN ('All', 'Department', 'Semester', 'Section')),
    CONSTRAINT CK_Notices_AuthorRole CHECK (AuthorRole IN ('admin', 'teacher', 'cr'));
GO

-- Assignments: Positive maximum marks
ALTER TABLE Assignments
ADD CONSTRAINT CK_Assignments_MaxMarks CHECK (MaxMarks > 0);
GO

-- AssignmentSubmissions: Valid status & grades
ALTER TABLE AssignmentSubmissions
ADD CONSTRAINT CK_AssignmentSubmissions_Status CHECK (Status IN ('Submitted', 'Graded', 'Returned')),
    CONSTRAINT CK_AssignmentSubmissions_Marks CHECK (MarksAwarded IS NULL OR (MarksAwarded >= 0));
GO

-- Notifications: Valid categories & types
ALTER TABLE Notifications
ADD CONSTRAINT CK_Notifications_Type CHECK (Type IN ('info', 'warning', 'success', 'danger')),
    CONSTRAINT CK_Notifications_Category CHECK (Category IN ('Schedule', 'Reservation', 'Notice', 'Assignment', 'Resource', 'System'));
GO

-- AuditLogs: Valid categories (BR-15)
ALTER TABLE AuditLogs
ADD CONSTRAINT CK_AuditLogs_Category CHECK (Category IN ('Schedule', 'Reservation', 'Notice', 'Assignment', 'Resource', 'System', 'User/Admin'));
GO

-- ============================================================================
-- 3. FOREIGN KEY RELATIONSHIPS
-- ============================================================================

-- Departments -> Users (Head of Department)
ALTER TABLE Departments
ADD CONSTRAINT FK_Departments_HeadUser FOREIGN KEY (HeadOfDepartmentUserId)
    REFERENCES Users(UserId)
    ON DELETE SET NULL;
GO

-- Sections -> Departments, Semesters, Users (CR)
ALTER TABLE Sections
ADD CONSTRAINT FK_Sections_Department FOREIGN KEY (DepartmentId)
    REFERENCES Departments(DepartmentId),
    CONSTRAINT FK_Sections_Semester FOREIGN KEY (SemesterId)
    REFERENCES Semesters(SemesterId),
    CONSTRAINT FK_Sections_ClassRepUser FOREIGN KEY (ClassRepresentativeUserId)
    REFERENCES Users(UserId)
    ON DELETE SET NULL;
GO

-- Teachers -> Users, Departments
ALTER TABLE Teachers
ADD CONSTRAINT FK_Teachers_User FOREIGN KEY (UserId)
    REFERENCES Users(UserId)
    ON DELETE CASCADE,
    CONSTRAINT FK_Teachers_Department FOREIGN KEY (DepartmentId)
    REFERENCES Departments(DepartmentId);
GO

-- Students -> Users, Departments, Semesters, Sections
ALTER TABLE Students
ADD CONSTRAINT FK_Students_User FOREIGN KEY (UserId)
    REFERENCES Users(UserId)
    ON DELETE CASCADE,
    CONSTRAINT FK_Students_Department FOREIGN KEY (DepartmentId)
    REFERENCES Departments(DepartmentId),
    CONSTRAINT FK_Students_Semester FOREIGN KEY (SemesterId)
    REFERENCES Semesters(SemesterId),
    CONSTRAINT FK_Students_Section FOREIGN KEY (SectionId)
    REFERENCES Sections(SectionId);
GO

-- Courses -> Departments
ALTER TABLE Courses
ADD CONSTRAINT FK_Courses_Department FOREIGN KEY (DepartmentId)
    REFERENCES Departments(DepartmentId);
GO

-- CourseOfferings -> Courses, Semesters, Sections, Teachers
ALTER TABLE CourseOfferings
ADD CONSTRAINT FK_CourseOfferings_Course FOREIGN KEY (CourseId)
    REFERENCES Courses(CourseId),
    CONSTRAINT FK_CourseOfferings_Semester FOREIGN KEY (SemesterId)
    REFERENCES Semesters(SemesterId),
    CONSTRAINT FK_CourseOfferings_Section FOREIGN KEY (SectionId)
    REFERENCES Sections(SectionId),
    CONSTRAINT FK_CourseOfferings_PrimaryTeacher FOREIGN KEY (PrimaryTeacherId)
    REFERENCES Teachers(TeacherId);
GO

-- CourseEnrollments -> Students, CourseOfferings
ALTER TABLE CourseEnrollments
ADD CONSTRAINT FK_CourseEnrollments_Student FOREIGN KEY (StudentId)
    REFERENCES Students(StudentId)
    ON DELETE CASCADE,
    CONSTRAINT FK_CourseEnrollments_Offering FOREIGN KEY (OfferingId)
    REFERENCES CourseOfferings(OfferingId);
GO

-- ClassSchedules -> TimeSlots, CourseOfferings, Rooms, Teachers
ALTER TABLE ClassSchedules
ADD CONSTRAINT FK_ClassSchedules_TimeSlot FOREIGN KEY (SlotNumber)
    REFERENCES TimeSlots(SlotNumber),
    CONSTRAINT FK_ClassSchedules_Offering FOREIGN KEY (OfferingId)
    REFERENCES CourseOfferings(OfferingId),
    CONSTRAINT FK_ClassSchedules_Room FOREIGN KEY (RoomId)
    REFERENCES Rooms(RoomId),
    CONSTRAINT FK_ClassSchedules_Teacher FOREIGN KEY (TeacherId)
    REFERENCES Teachers(TeacherId),
    CONSTRAINT FK_ClassSchedules_SecondaryTeacher FOREIGN KEY (SecondaryTeacherId)
    REFERENCES Teachers(TeacherId);
GO

-- ClassConfirmations -> ClassSchedules, Teachers
ALTER TABLE ClassConfirmations
ADD CONSTRAINT FK_ClassConfirmations_Schedule FOREIGN KEY (ScheduleId)
    REFERENCES ClassSchedules(ScheduleId),
    CONSTRAINT FK_ClassConfirmations_Teacher FOREIGN KEY (TeacherId)
    REFERENCES Teachers(TeacherId);
GO

-- SlotReservations -> ClassSchedules, TimeSlots, Rooms, Teachers, CourseOfferings
ALTER TABLE SlotReservations
ADD CONSTRAINT FK_SlotReservations_OriginalSchedule FOREIGN KEY (OriginalScheduleId)
    REFERENCES ClassSchedules(ScheduleId),
    CONSTRAINT FK_SlotReservations_TimeSlot FOREIGN KEY (SlotNumber)
    REFERENCES TimeSlots(SlotNumber),
    CONSTRAINT FK_SlotReservations_Room FOREIGN KEY (RoomId)
    REFERENCES Rooms(RoomId),
    CONSTRAINT FK_SlotReservations_Teacher FOREIGN KEY (ReservingTeacherId)
    REFERENCES Teachers(TeacherId),
    CONSTRAINT FK_SlotReservations_TargetOffering FOREIGN KEY (TargetOfferingId)
    REFERENCES CourseOfferings(OfferingId);
GO

-- CourseResources -> CourseOfferings, Users (BR-12)
ALTER TABLE CourseResources
ADD CONSTRAINT FK_CourseResources_Offering FOREIGN KEY (OfferingId)
    REFERENCES CourseOfferings(OfferingId)
    ON DELETE CASCADE,
    CONSTRAINT FK_CourseResources_Uploader FOREIGN KEY (UploadedByUserId)
    REFERENCES Users(UserId);
GO

-- Notices -> Departments, Semesters, Sections, Users
ALTER TABLE Notices
ADD CONSTRAINT FK_Notices_Department FOREIGN KEY (DepartmentId)
    REFERENCES Departments(DepartmentId),
    CONSTRAINT FK_Notices_Semester FOREIGN KEY (SemesterId)
    REFERENCES Semesters(SemesterId),
    CONSTRAINT FK_Notices_Section FOREIGN KEY (SectionId)
    REFERENCES Sections(SectionId),
    CONSTRAINT FK_Notices_AuthorUser FOREIGN KEY (AuthorUserId)
    REFERENCES Users(UserId);
GO

-- Assignments -> CourseOfferings, Teachers
ALTER TABLE Assignments
ADD CONSTRAINT FK_Assignments_Offering FOREIGN KEY (OfferingId)
    REFERENCES CourseOfferings(OfferingId)
    ON DELETE CASCADE,
    CONSTRAINT FK_Assignments_Teacher FOREIGN KEY (TeacherId)
    REFERENCES Teachers(TeacherId);
GO

-- AssignmentExtensions -> Assignments, Students, Teachers (BR-11)
ALTER TABLE AssignmentExtensions
ADD CONSTRAINT FK_AssignmentExtensions_Assignment FOREIGN KEY (AssignmentId)
    REFERENCES Assignments(AssignmentId)
    ON DELETE CASCADE,
    CONSTRAINT FK_AssignmentExtensions_Student FOREIGN KEY (StudentId)
    REFERENCES Students(StudentId),
    CONSTRAINT FK_AssignmentExtensions_Teacher FOREIGN KEY (GrantedByTeacherId)
    REFERENCES Teachers(TeacherId);
GO

-- AssignmentSubmissions -> Assignments, Students, AssignmentExtensions (BR-11)
ALTER TABLE AssignmentSubmissions
ADD CONSTRAINT FK_AssignmentSubmissions_Assignment FOREIGN KEY (AssignmentId)
    REFERENCES Assignments(AssignmentId),
    CONSTRAINT FK_AssignmentSubmissions_Student FOREIGN KEY (StudentId)
    REFERENCES Students(StudentId),
    CONSTRAINT FK_AssignmentSubmissions_Extension FOREIGN KEY (ExtensionId)
    REFERENCES AssignmentExtensions(ExtensionId);
GO

-- CourseDiscussions -> CourseOfferings, CourseDiscussions, Users
ALTER TABLE CourseDiscussions
ADD CONSTRAINT FK_CourseDiscussions_Offering FOREIGN KEY (OfferingId)
    REFERENCES CourseOfferings(OfferingId)
    ON DELETE CASCADE,
    CONSTRAINT FK_CourseDiscussions_Parent FOREIGN KEY (ParentDiscussionId)
    REFERENCES CourseDiscussions(DiscussionId)
    ON DELETE NO ACTION,
    CONSTRAINT FK_CourseDiscussions_AuthorUser FOREIGN KEY (AuthorUserId)
    REFERENCES Users(UserId),
    CONSTRAINT FK_CourseDiscussions_HiddenByUser FOREIGN KEY (HiddenByUserId)
    REFERENCES Users(UserId);
GO

-- Notifications -> Users (BR-10)
ALTER TABLE Notifications
ADD CONSTRAINT FK_Notifications_User FOREIGN KEY (UserId)
    REFERENCES Users(UserId)
    ON DELETE CASCADE;
GO

-- AuditLogs -> Users (BR-15)
ALTER TABLE AuditLogs
ADD CONSTRAINT FK_AuditLogs_ActorUser FOREIGN KEY (ActorUserId)
    REFERENCES Users(UserId)
    ON DELETE SET NULL;
GO

PRINT '✓ Constraints created successfully.';
GO
