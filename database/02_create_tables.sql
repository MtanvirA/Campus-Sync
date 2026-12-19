-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 02: Table Definitions (Clean, Normalized 3NF Schema)
-- Target: Microsoft SQL Server / EF Core Compatibility
-- ============================================================================

USE CampusSyncDB;
GO

-- 1. USERS & AUTHENTICATION (Mapped cleanly to future ASP.NET Core Identity)
CREATE TABLE Users (
    UserId INT IDENTITY(1,1) NOT NULL,
    Email NVARCHAR(160) NOT NULL,
    PasswordHash NVARCHAR(MAX) NOT NULL,
    FullName NVARCHAR(120) NOT NULL,
    Initials NVARCHAR(10) NULL,
    PhoneNumber NVARCHAR(30) NULL,
    Role NVARCHAR(20) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Users_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (UserId)
);
GO

-- 2. ACADEMIC STRUCTURE (Departments, Semesters, Sections)
CREATE TABLE Departments (
    DepartmentId INT IDENTITY(1,1) NOT NULL,
    Code NVARCHAR(20) NOT NULL,
    Name NVARCHAR(150) NOT NULL,
    Faculty NVARCHAR(150) NOT NULL,
    HeadOfDepartmentUserId INT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Departments_IsActive DEFAULT 1,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Departments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Departments PRIMARY KEY CLUSTERED (DepartmentId)
);
GO

CREATE TABLE Semesters (
    SemesterId INT IDENTITY(1,1) NOT NULL,
    SemesterNumber TINYINT NOT NULL,
    Batch NVARCHAR(30) NOT NULL,
    AcademicYear NVARCHAR(20) NOT NULL,
    Title NVARCHAR(100) NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Semesters_IsActive DEFAULT 0,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Semesters_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Semesters PRIMARY KEY CLUSTERED (SemesterId)
);
GO

CREATE TABLE Sections (
    SectionId INT IDENTITY(1,1) NOT NULL,
    DepartmentId INT NOT NULL,
    SemesterId INT NOT NULL,
    SectionName NVARCHAR(10) NOT NULL,
    ClassRepresentativeUserId INT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Sections_IsActive DEFAULT 1,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Sections_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Sections PRIMARY KEY CLUSTERED (SectionId)
);
GO

-- 3. PROFILES (Teachers & Students)
CREATE TABLE Teachers (
    TeacherId INT IDENTITY(1,1) NOT NULL,
    UserId INT NOT NULL,
    DepartmentId INT NOT NULL,
    Designation NVARCHAR(60) NOT NULL,
    LecturerInitials NVARCHAR(20) NULL,
    OfficeRoom NVARCHAR(60) NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Teachers_Status DEFAULT 'Active',
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Teachers_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Teachers PRIMARY KEY CLUSTERED (TeacherId)
);
GO

CREATE TABLE Students (
    StudentId INT IDENTITY(1,1) NOT NULL,
    UserId INT NOT NULL,
    StudentIdNumber NVARCHAR(30) NOT NULL,
    DepartmentId INT NOT NULL,
    SemesterId INT NOT NULL,
    SectionId INT NOT NULL,
    EnrollmentSession NVARCHAR(30) NOT NULL,
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_Students_Status DEFAULT 'Active',
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Students_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Students PRIMARY KEY CLUSTERED (StudentId)
);
GO

-- 4. PHYSICAL INFRASTRUCTURE (Rooms & Laboratories)
CREATE TABLE Rooms (
    RoomId INT IDENTITY(1,1) NOT NULL,
    RoomNumber NVARCHAR(50) NOT NULL,
    Building NVARCHAR(100) NOT NULL,
    Type NVARCHAR(30) NOT NULL,
    Capacity INT NOT NULL,
    IsAvailable BIT NOT NULL CONSTRAINT DF_Rooms_IsAvailable DEFAULT 1,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Rooms_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Rooms PRIMARY KEY CLUSTERED (RoomId)
);
GO

-- 5. COURSES & OFFERINGS
CREATE TABLE Courses (
    CourseId INT IDENTITY(1,1) NOT NULL,
    DepartmentId INT NOT NULL,
    CourseCode NVARCHAR(20) NOT NULL,
    CourseTitle NVARCHAR(150) NOT NULL,
    Credits DECIMAL(3,2) NOT NULL,
    SemesterNumber TINYINT NOT NULL,
    CourseType NVARCHAR(30) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Courses_IsActive DEFAULT 1,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Courses_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Courses PRIMARY KEY CLUSTERED (CourseId)
);
GO

CREATE TABLE CourseOfferings (
    OfferingId INT IDENTITY(1,1) NOT NULL,
    CourseId INT NOT NULL,
    SemesterId INT NOT NULL,
    SectionId INT NOT NULL,
    PrimaryTeacherId INT NOT NULL,
    MaxStudents INT NOT NULL CONSTRAINT DF_CourseOfferings_MaxStudents DEFAULT 60,
    IsActive BIT NOT NULL CONSTRAINT DF_CourseOfferings_IsActive DEFAULT 1,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_CourseOfferings_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_CourseOfferings PRIMARY KEY CLUSTERED (OfferingId)
);
GO

CREATE TABLE CourseEnrollments (
    EnrollmentId INT IDENTITY(1,1) NOT NULL,
    StudentId INT NOT NULL,
    OfferingId INT NOT NULL,
    EnrolledAt DATETIME2(3) NOT NULL CONSTRAINT DF_CourseEnrollments_EnrolledAt DEFAULT SYSUTCDATETIME(),
    Status NVARCHAR(20) NOT NULL CONSTRAINT DF_CourseEnrollments_Status DEFAULT 'Enrolled',
    CONSTRAINT PK_CourseEnrollments PRIMARY KEY CLUSTERED (EnrollmentId)
);
GO

-- 6. SCHEDULING INFRASTRUCTURE
CREATE TABLE TimeSlots (
    SlotNumber TINYINT NOT NULL,
    Label NVARCHAR(20) NOT NULL,
    StartTime TIME(0) NOT NULL,
    EndTime TIME(0) NOT NULL,
    CONSTRAINT PK_TimeSlots PRIMARY KEY CLUSTERED (SlotNumber)
);
GO

CREATE TABLE ClassSchedules (
    ScheduleId INT IDENTITY(1,1) NOT NULL,
    DayOfWeek TINYINT NOT NULL,
    DayName NVARCHAR(15) NOT NULL,
    SlotNumber TINYINT NOT NULL,
    OfferingId INT NOT NULL,
    RoomId INT NOT NULL,
    TeacherId INT NOT NULL,
    SecondaryTeacherId INT NULL,
    ClassGroup NVARCHAR(10) NULL,
    SourceRoomLabel NVARCHAR(50) NULL,
    SourceTeacherAbbreviation NVARCHAR(50) NULL,
    EffectiveFrom DATE NULL,
    IsVerified BIT NOT NULL CONSTRAINT DF_ClassSchedules_IsVerified DEFAULT 1,
    Notes NVARCHAR(255) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_ClassSchedules_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_ClassSchedules PRIMARY KEY CLUSTERED (ScheduleId)
);
GO

-- 7. DYNAMIC SCHEDULE CONFIRMATION & FCFS RESERVATIONS (Core Engine)
CREATE TABLE ClassConfirmations (
    ConfirmationId INT IDENTITY(1,1) NOT NULL,
    ScheduleId INT NOT NULL,
    ClassDate DATE NOT NULL,
    TeacherId INT NOT NULL,
    ConfirmationStatus NVARCHAR(20) NOT NULL,
    Deadline DATETIME2(3) NOT NULL,
    ConfirmedAt DATETIME2(3) NULL,
    Remarks NVARCHAR(255) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_ClassConfirmations_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_ClassConfirmations PRIMARY KEY CLUSTERED (ConfirmationId)
);
GO

CREATE TABLE SlotReservations (
    ReservationId INT IDENTITY(1,1) NOT NULL,
    OriginalScheduleId INT NOT NULL,
    ClassDate DATE NOT NULL,
    SlotNumber TINYINT NOT NULL,
    RoomId INT NOT NULL,
    ReservingTeacherId INT NOT NULL,
    TargetOfferingId INT NOT NULL,
    Purpose NVARCHAR(200) NOT NULL,
    ReservationStatus NVARCHAR(20) NOT NULL CONSTRAINT DF_SlotReservations_Status DEFAULT 'Reserved',
    ReservedAt DATETIME2(3) NOT NULL CONSTRAINT DF_SlotReservations_ReservedAt DEFAULT SYSUTCDATETIME(),
    CancelledAt DATETIME2(3) NULL,
    CONSTRAINT PK_SlotReservations PRIMARY KEY CLUSTERED (ReservationId)
);
GO

-- 8. COURSE WORKSPACE (Resources, Notices, Assignments, Extensions, Submissions)
CREATE TABLE CourseResources (
    ResourceId INT IDENTITY(1,1) NOT NULL,
    OfferingId INT NOT NULL,
    Title NVARCHAR(150) NOT NULL,
    Description NVARCHAR(500) NULL,
    FileType NVARCHAR(20) NOT NULL CONSTRAINT DF_CourseResources_FileType DEFAULT 'PDF',
    FileSize NVARCHAR(30) NOT NULL CONSTRAINT DF_CourseResources_FileSize DEFAULT '1.5 MB',
    StoragePath NVARCHAR(500) NOT NULL,
    UploadedByUserId INT NOT NULL,
    UploadedAt DATETIME2(3) NOT NULL CONSTRAINT DF_CourseResources_UploadedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_CourseResources PRIMARY KEY CLUSTERED (ResourceId)
);
GO

CREATE TABLE Notices (
    NoticeId INT IDENTITY(1,1) NOT NULL,
    Title NVARCHAR(150) NOT NULL,
    Body NVARCHAR(MAX) NOT NULL,
    AudienceScope NVARCHAR(30) NOT NULL,
    DepartmentId INT NULL,
    SemesterId INT NULL,
    SectionId INT NULL,
    AuthorUserId INT NOT NULL,
    AuthorRole NVARCHAR(20) NOT NULL,
    PublishedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Notices_PublishedAt DEFAULT SYSUTCDATETIME(),
    IsActive BIT NOT NULL CONSTRAINT DF_Notices_IsActive DEFAULT 1,
    CONSTRAINT PK_Notices PRIMARY KEY CLUSTERED (NoticeId)
);
GO

CREATE TABLE Assignments (
    AssignmentId INT IDENTITY(1,1) NOT NULL,
    OfferingId INT NOT NULL,
    TeacherId INT NOT NULL,
    Title NVARCHAR(150) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    Deadline DATETIME2(3) NOT NULL,
    MaxMarks DECIMAL(5,2) NOT NULL CONSTRAINT DF_Assignments_MaxMarks DEFAULT 20.00,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Assignments_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Assignments PRIMARY KEY CLUSTERED (AssignmentId)
);
GO

CREATE TABLE AssignmentExtensions (
    ExtensionId INT IDENTITY(1,1) NOT NULL,
    AssignmentId INT NOT NULL,
    StudentId INT NOT NULL,
    GrantedByTeacherId INT NOT NULL,
    ExtendedDeadline DATETIME2(3) NOT NULL,
    Reason NVARCHAR(255) NOT NULL,
    GrantedAt DATETIME2(3) NOT NULL CONSTRAINT DF_AssignmentExtensions_GrantedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_AssignmentExtensions PRIMARY KEY CLUSTERED (ExtensionId)
);
GO

CREATE TABLE AssignmentSubmissions (
    SubmissionId INT IDENTITY(1,1) NOT NULL,
    AssignmentId INT NOT NULL,
    StudentId INT NOT NULL,
    SubmittedAt DATETIME2(3) NOT NULL CONSTRAINT DF_AssignmentSubmissions_SubmittedAt DEFAULT SYSUTCDATETIME(),
    ContentNotes NVARCHAR(MAX) NULL,
    AttachmentPath NVARCHAR(500) NULL,
    IsLate BIT NOT NULL CONSTRAINT DF_AssignmentSubmissions_IsLate DEFAULT 0,
    ExtensionId INT NULL,
    MarksAwarded DECIMAL(5,2) NULL,
    Feedback NVARCHAR(MAX) NULL,
    Status NVARCHAR(30) NOT NULL CONSTRAINT DF_AssignmentSubmissions_Status DEFAULT 'Submitted',
    CONSTRAINT PK_AssignmentSubmissions PRIMARY KEY CLUSTERED (SubmissionId)
);
GO

CREATE TABLE CourseDiscussions (
    DiscussionId INT IDENTITY(1,1) NOT NULL,
    OfferingId INT NOT NULL,
    ParentDiscussionId INT NULL,
    AuthorUserId INT NOT NULL,
    AuthorRole NVARCHAR(50) NOT NULL,
    Title NVARCHAR(150) NULL,
    Content NVARCHAR(3000) NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_CourseDiscussions_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt DATETIME2(3) NULL,
    IsHidden BIT NOT NULL CONSTRAINT DF_CourseDiscussions_IsHidden DEFAULT 0,
    HiddenByUserId INT NULL,
    HiddenReason NVARCHAR(500) NULL,
    HiddenAt DATETIME2(3) NULL,
    CONSTRAINT PK_CourseDiscussions PRIMARY KEY CLUSTERED (DiscussionId)
);
GO

-- 9. SYSTEM AUDIT & NOTIFICATIONS
CREATE TABLE Notifications (
    NotificationId BIGINT IDENTITY(1,1) NOT NULL,
    UserId INT NOT NULL,
    Title NVARCHAR(150) NOT NULL,
    Message NVARCHAR(MAX) NOT NULL,
    Type NVARCHAR(20) NOT NULL CONSTRAINT DF_Notifications_Type DEFAULT 'info',
    Category NVARCHAR(50) NOT NULL CONSTRAINT DF_Notifications_Category DEFAULT 'Schedule',
    RelatedEntityType NVARCHAR(50) NULL,
    RelatedEntityId NVARCHAR(50) NULL,
    IsRead BIT NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT 0,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT SYSUTCDATETIME(),
    ReadAt DATETIME2(3) NULL,
    CONSTRAINT PK_Notifications PRIMARY KEY CLUSTERED (NotificationId)
);
GO

CREATE TABLE AuditLogs (
    AuditLogId BIGINT IDENTITY(1,1) NOT NULL,
    ActorUserId INT NULL,
    ActorName NVARCHAR(120) NOT NULL,
    ActorRole NVARCHAR(30) NOT NULL,
    Action NVARCHAR(100) NOT NULL,
    Category NVARCHAR(50) NOT NULL,
    EntityType NVARCHAR(50) NOT NULL,
    EntityId NVARCHAR(100) NULL,
    Target NVARCHAR(255) NULL,
    Details NVARCHAR(MAX) NULL,
    Timestamp DATETIME2(3) NOT NULL CONSTRAINT DF_AuditLogs_Timestamp DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_AuditLogs PRIMARY KEY CLUSTERED (AuditLogId)
);
GO

PRINT '✓ Tables created successfully.';
GO
