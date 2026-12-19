-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER TEST DATABASE INITIALIZATION
-- Script: Dedicated Test Database (CampusSyncTestDB)
-- Target: Microsoft SQL Server (CampusSyncTestDB)
-- Description: Isolated test database matching CampusSyncDB structure and baseline.
-- ============================================================================

USE master;
GO

IF DB_ID('CampusSyncTestDB') IS NOT NULL
BEGIN
    ALTER DATABASE CampusSyncTestDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE CampusSyncTestDB;
END
GO

CREATE DATABASE CampusSyncTestDB
COLLATE Latin1_General_100_CI_AS_SC_UTF8;
GO

USE CampusSyncTestDB;
GO

ALTER DATABASE CampusSyncTestDB SET ALLOW_SNAPSHOT_ISOLATION ON;
ALTER DATABASE CampusSyncTestDB SET READ_COMMITTED_SNAPSHOT ON;
GO

PRINT '✓ Database CampusSyncTestDB created and configured successfully.';
GO

-- >>> START OF 02_create_tables.sql >>>
-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 02: Table Definitions (Clean, Normalized 3NF Schema)
-- Target: Microsoft SQL Server / EF Core Compatibility
-- ============================================================================

USE CampusSyncTestDB;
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

-- <<< END OF 02_create_tables.sql <<<

-- >>> START OF 10_identity_tables.sql >>>
-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 10: ASP.NET Core Identity Schema & Role Integration
-- Target: Microsoft SQL Server (CampusSyncDB)
-- Coexists safely with 3NF Academic Schema (Zero Data Loss)
-- ============================================================================

USE CampusSyncTestDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

PRINT '============================================================================';
PRINT 'CAMPUS SYNC — SCRIPT 10: INTEGRATING ASP.NET CORE IDENTITY SCHEMA';
PRINT '============================================================================';
GO

-- 1. EXTEND Users TABLE WITH IDENTITY PROPERTIES IF NOT ALREADY PRESENT
IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'UserName')
BEGIN
    ALTER TABLE dbo.Users ADD 
        UserName NVARCHAR(160) NULL,
        NormalizedUserName NVARCHAR(160) NULL,
        NormalizedEmail NVARCHAR(160) NULL,
        EmailConfirmed BIT NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT 1,
        SecurityStamp NVARCHAR(MAX) NULL,
        ConcurrencyStamp NVARCHAR(MAX) NULL,
        PhoneNumberConfirmed BIT NOT NULL CONSTRAINT DF_Users_PhoneNumberConfirmed DEFAULT 0,
        TwoFactorEnabled BIT NOT NULL CONSTRAINT DF_Users_TwoFactorEnabled DEFAULT 0,
        LockoutEnd DATETIMEOFFSET NULL,
        LockoutEnabled BIT NOT NULL CONSTRAINT DF_Users_LockoutEnabled DEFAULT 1,
        AccessFailedCount INT NOT NULL CONSTRAINT DF_Users_AccessFailedCount DEFAULT 0;

    PRINT '✓ Added Identity columns to Users table.';
END;
GO

-- Synchronize Identity fields from existing user emails
UPDATE dbo.Users
SET 
    UserName = ISNULL(UserName, Email),
    NormalizedUserName = ISNULL(NormalizedUserName, UPPER(Email)),
    NormalizedEmail = ISNULL(NormalizedEmail, UPPER(Email)),
    SecurityStamp = ISNULL(SecurityStamp, CONVERT(NVARCHAR(36), NEWID())),
    ConcurrencyStamp = ISNULL(ConcurrencyStamp, CONVERT(NVARCHAR(36), NEWID()))
WHERE UserName IS NULL OR NormalizedEmail IS NULL;
GO

-- Set UserName to NOT NULL and create index
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Users') AND name = 'UserName' AND is_nullable = 1)
BEGIN
    ALTER TABLE dbo.Users ALTER COLUMN UserName NVARCHAR(160) NOT NULL;
    ALTER TABLE dbo.Users ALTER COLUMN NormalizedUserName NVARCHAR(160) NOT NULL;
    ALTER TABLE dbo.Users ALTER COLUMN NormalizedEmail NVARCHAR(160) NOT NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Users_NormalizedUserName' AND object_id = OBJECT_ID('dbo.Users'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Users_NormalizedUserName ON dbo.Users (NormalizedUserName);
    CREATE NONCLUSTERED INDEX IX_Users_NormalizedEmail ON dbo.Users (NormalizedEmail);
    PRINT '✓ Created Identity normalized email/username indexes on Users.';
END;
GO

-- 2. CREATE IDENTITY ROLES TABLE (AspNetRoles)
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetRoles')
BEGIN
    CREATE TABLE dbo.AspNetRoles (
        Id INT IDENTITY(1,1) NOT NULL,
        Name NVARCHAR(256) NULL,
        NormalizedName NVARCHAR(256) NULL,
        ConcurrencyStamp NVARCHAR(MAX) NULL,
        CONSTRAINT PK_AspNetRoles PRIMARY KEY CLUSTERED (Id)
    );

    CREATE UNIQUE NONCLUSTERED INDEX RoleNameIndex 
    ON dbo.AspNetRoles (NormalizedName) 
    WHERE NormalizedName IS NOT NULL;

    PRINT '✓ Created AspNetRoles table.';
END;
GO

-- 3. CREATE IDENTITY USER ROLES TABLE (AspNetUserRoles)
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserRoles')
BEGIN
    CREATE TABLE dbo.AspNetUserRoles (
        UserId INT NOT NULL,
        RoleId INT NOT NULL,
        CONSTRAINT PK_AspNetUserRoles PRIMARY KEY CLUSTERED (UserId, RoleId),
        CONSTRAINT FK_AspNetUserRoles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId) ON DELETE CASCADE,
        CONSTRAINT FK_AspNetUserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.AspNetRoles (Id) ON DELETE CASCADE
    );

    CREATE NONCLUSTERED INDEX IX_AspNetUserRoles_RoleId ON dbo.AspNetUserRoles (RoleId);
    PRINT '✓ Created AspNetUserRoles table.';
END;
GO

-- 4. CREATE IDENTITY CLAIMS, LOGINS, TOKENS, ROLE-CLAIMS TABLES
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserClaims')
BEGIN
    CREATE TABLE dbo.AspNetUserClaims (
        Id INT IDENTITY(1,1) NOT NULL,
        UserId INT NOT NULL,
        ClaimType NVARCHAR(MAX) NULL,
        ClaimValue NVARCHAR(MAX) NULL,
        CONSTRAINT PK_AspNetUserClaims PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AspNetUserClaims_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId) ON DELETE CASCADE
    );

    CREATE NONCLUSTERED INDEX IX_AspNetUserClaims_UserId ON dbo.AspNetUserClaims (UserId);
    PRINT '✓ Created AspNetUserClaims table.';
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetRoleClaims')
BEGIN
    CREATE TABLE dbo.AspNetRoleClaims (
        Id INT IDENTITY(1,1) NOT NULL,
        RoleId INT NOT NULL,
        ClaimType NVARCHAR(MAX) NULL,
        ClaimValue NVARCHAR(MAX) NULL,
        CONSTRAINT PK_AspNetRoleClaims PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_AspNetRoleClaims_Roles FOREIGN KEY (RoleId) REFERENCES dbo.AspNetRoles (Id) ON DELETE CASCADE
    );

    CREATE NONCLUSTERED INDEX IX_AspNetRoleClaims_RoleId ON dbo.AspNetRoleClaims (RoleId);
    PRINT '✓ Created AspNetRoleClaims table.';
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserLogins')
BEGIN
    CREATE TABLE dbo.AspNetUserLogins (
        LoginProvider NVARCHAR(128) NOT NULL,
        ProviderKey NVARCHAR(128) NOT NULL,
        ProviderDisplayName NVARCHAR(MAX) NULL,
        UserId INT NOT NULL,
        CONSTRAINT PK_AspNetUserLogins PRIMARY KEY CLUSTERED (LoginProvider, ProviderKey),
        CONSTRAINT FK_AspNetUserLogins_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId) ON DELETE CASCADE
    );

    CREATE NONCLUSTERED INDEX IX_AspNetUserLogins_UserId ON dbo.AspNetUserLogins (UserId);
    PRINT '✓ Created AspNetUserLogins table.';
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'AspNetUserTokens')
BEGIN
    CREATE TABLE dbo.AspNetUserTokens (
        UserId INT NOT NULL,
        LoginProvider NVARCHAR(128) NOT NULL,
        Name NVARCHAR(128) NOT NULL,
        Value NVARCHAR(MAX) NULL,
        CONSTRAINT PK_AspNetUserTokens PRIMARY KEY CLUSTERED (UserId, LoginProvider, Name),
        CONSTRAINT FK_AspNetUserTokens_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId) ON DELETE CASCADE
    );

    PRINT '✓ Created AspNetUserTokens table.';
END;
GO

-- 5. SEED THE 4 CANONICAL APPLICATION ROLES
IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'ADMINISTRATOR')
    INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('Administrator', 'ADMINISTRATOR', CONVERT(NVARCHAR(36), NEWID()));

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'TEACHER')
    INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('Teacher', 'TEACHER', CONVERT(NVARCHAR(36), NEWID()));

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'STUDENT')
    INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('Student', 'STUDENT', CONVERT(NVARCHAR(36), NEWID()));

IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'CLASSREPRESENTATIVE')
    INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('ClassRepresentative', 'CLASSREPRESENTATIVE', CONVERT(NVARCHAR(36), NEWID()));

PRINT '✓ Seeded 4 canonical roles: Administrator, Teacher, Student, ClassRepresentative.';
GO

-- 6. MAP SEED USERS TO CANONICAL IDENTITY ROLES
DECLARE @AdminRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'ADMINISTRATOR');
DECLARE @TeacherRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'TEACHER');
DECLARE @StudentRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'STUDENT');
DECLARE @CRRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'CLASSREPRESENTATIVE');

-- Administrator (UserId 1)
IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = 1)
   AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId = 1 AND RoleId = @AdminRoleId)
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (1, @AdminRoleId);

-- Teachers (UserIds 2, 3, 4, 5)
INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
SELECT u.UserId, @TeacherRoleId
FROM dbo.Users u
WHERE u.UserId IN (2, 3, 4, 5)
  AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles ur WHERE ur.UserId = u.UserId AND ur.RoleId = @TeacherRoleId);

-- Students (UserIds 6, 7, 8)
INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
SELECT u.UserId, @StudentRoleId
FROM dbo.Users u
WHERE u.UserId IN (6, 7, 8)
  AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles ur WHERE ur.UserId = u.UserId AND ur.RoleId = @StudentRoleId);

-- Class Representative (UserId 9)
IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = 9)
   AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId = 9 AND RoleId = @CRRoleId)
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (9, @CRRoleId);

PRINT '✓ Mapped existing seed users to Identity roles.';
GO

-- 7. RE-VERIFY ROLE ASSIGNMENT INTEGRITY
SELECT 
    u.UserId,
    u.Email,
    u.FullName,
    r.Name AS IdentityRole
FROM dbo.Users u
INNER JOIN dbo.AspNetUserRoles ur ON u.UserId = ur.UserId
INNER JOIN dbo.AspNetRoles r ON ur.RoleId = r.Id
ORDER BY u.UserId;
GO

PRINT '============================================================================';
PRINT 'ASP.NET CORE IDENTITY INTEGRATION COMPLETED SUCCESSFULLY.';
PRINT '============================================================================';
GO

-- <<< END OF 10_identity_tables.sql <<<

-- >>> START OF 03_create_constraints.sql >>>
-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 03: Constraints (Foreign Keys, Unique Keys, Check Constraints)
-- Target: Microsoft SQL Server
-- ============================================================================

USE CampusSyncTestDB;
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

-- <<< END OF 03_create_constraints.sql <<<

-- >>> START OF 04_create_indexes.sql >>>
-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 04: Indexes (Query Optimization & Concurrency Performance)
-- Target: Microsoft SQL Server
-- ============================================================================

USE CampusSyncTestDB;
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

-- <<< END OF 04_create_indexes.sql <<<

-- >>> START OF 05_create_views.sql >>>
-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 05: Core Business Views
-- Target: Microsoft SQL Server
-- ============================================================================

USE CampusSyncTestDB;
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

-- <<< END OF 05_create_views.sql <<<

-- >>> START OF 06_seed_data.sql >>>
-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 06: Authoritative PSTU CSE Baseline Routine & Multi-Semester Seed Data
-- Target: Microsoft SQL Server (CampusSyncDB)
-- Description: Authoritative academic baseline derived from PSTU CSE class routine,
--              official faculty roster, curriculum, and 2023-2024 cohort results.
-- Semesters: 1st, 2nd, 4th (Active cohort), 6th, and 7th Semesters.
-- ============================================================================

USE CampusSyncTestDB;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

-- ============================================================================
-- 0. CLEANUP EXISTING DATA (Reverse Dependency Order)
-- ============================================================================
PRINT 'Starting cleanup of old academic records...';

DELETE FROM AuditLogs;
DELETE FROM Notifications;
IF OBJECT_ID('dbo.CourseDiscussions', 'U') IS NOT NULL DELETE FROM dbo.CourseDiscussions;
DELETE FROM AssignmentSubmissions;
DELETE FROM AssignmentExtensions;
DELETE FROM Assignments;
DELETE FROM Notices;
DELETE FROM CourseResources;
DELETE FROM SlotReservations;
DELETE FROM ClassConfirmations;
DELETE FROM ClassSchedules;
DELETE FROM CourseEnrollments;
DELETE FROM CourseOfferings;
DELETE FROM Courses;
DELETE FROM Rooms;
DELETE FROM Students;
DELETE FROM Teachers;
DELETE FROM Sections;
DELETE FROM Semesters;
DELETE FROM Departments;

-- Identity linking tables
IF OBJECT_ID('dbo.AspNetUserRoles', 'U') IS NOT NULL DELETE FROM dbo.AspNetUserRoles;
IF OBJECT_ID('dbo.AspNetUserClaims', 'U') IS NOT NULL DELETE FROM dbo.AspNetUserClaims;
IF OBJECT_ID('dbo.AspNetUserLogins', 'U') IS NOT NULL DELETE FROM dbo.AspNetUserLogins;
IF OBJECT_ID('dbo.AspNetUserTokens', 'U') IS NOT NULL DELETE FROM dbo.AspNetUserTokens;

DELETE FROM Users;
DELETE FROM TimeSlots;

-- Reset Identity counters
DBCC CHECKIDENT ('Users', RESEED, 0);
DBCC CHECKIDENT ('Departments', RESEED, 0);
DBCC CHECKIDENT ('Semesters', RESEED, 0);
DBCC CHECKIDENT ('Sections', RESEED, 0);
DBCC CHECKIDENT ('Teachers', RESEED, 0);
DBCC CHECKIDENT ('Students', RESEED, 0);
DBCC CHECKIDENT ('Rooms', RESEED, 0);
DBCC CHECKIDENT ('Courses', RESEED, 0);
DBCC CHECKIDENT ('CourseOfferings', RESEED, 0);
DBCC CHECKIDENT ('CourseEnrollments', RESEED, 0);
DBCC CHECKIDENT ('ClassSchedules', RESEED, 0);
IF OBJECT_ID('dbo.CourseDiscussions', 'U') IS NOT NULL DBCC CHECKIDENT ('CourseDiscussions', RESEED, 0);
DBCC CHECKIDENT ('AuditLogs', RESEED, 0);
DBCC CHECKIDENT ('Notices', RESEED, 0);
DBCC CHECKIDENT ('Notifications', RESEED, 0);

PRINT '✓ Cleaned up old academic records and reseeded identity sequences.';
GO

-- ============================================================================
-- 1. TIME SLOTS (PSTU Exact Timetable Periods)
-- ============================================================================
INSERT INTO TimeSlots (SlotNumber, Label, StartTime, EndTime) VALUES
(1, 'Period 1', '09:00:00', '09:40:00'),
(2, 'Period 2', '09:45:00', '10:25:00'),
(3, 'Period 3', '10:30:00', '11:10:00'),
(4, 'Period 4', '11:15:00', '11:55:00'),
(5, 'Period 5', '12:00:00', '12:40:00'),
(6, 'Period 6', '14:15:00', '14:55:00'),
(7, 'Period 7', '15:00:00', '15:40:00');
PRINT '✓ Inserted 7 official academic timetable periods.';
GO

-- ============================================================================
-- 2. USERS (Administrator, 26 CSE Faculty, 62 Students, 5 External Instructors)
-- ============================================================================
SET IDENTITY_INSERT Users ON;

-- 2.1 Administrator (UserId = 1)
INSERT INTO Users (UserId, Email, PasswordHash, FullName, Initials, PhoneNumber, Role, IsActive, UserName, NormalizedUserName, NormalizedEmail) VALUES
(1, 'tanvir@admin.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashAdmin2026!#SecureDev', 'Tanvir', 'TA', '+8801700000001', 'admin', 1, 'tanvir@admin.pstu.ac.bd', 'TANVIR@ADMIN.PSTU.AC.BD', 'TANVIR@ADMIN.PSTU.AC.BD');

-- 2.2 CSE Faculty Members (UserIds 2 to 27)
INSERT INTO Users (UserId, Email, PasswordHash, FullName, Initials, PhoneNumber, Role, IsActive, UserName, NormalizedUserName, NormalizedEmail) VALUES
(2,  'muradul.bashir@pstu.ac.bd',   'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Golam Md. Muradul Bashir',    'GMB',  '+8801711000001', 'teacher', 1, 'muradul.bashir@pstu.ac.bd',   'MURADUL.BASHIR@PSTU.AC.BD',   'MURADUL.BASHIR@PSTU.AC.BD'),
(3,  'samsuzzaman@pstu.ac.bd',      'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Dr. Md. Samsuzzaman',         'MSZ',  '+8801711000002', 'teacher', 1, 'samsuzzaman@pstu.ac.bd',      'SAMSUZZAMAN@PSTU.AC.BD',      'SAMSUZZAMAN@PSTU.AC.BD'),
(4,  'sarna.majumder@pstu.ac.bd',   'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Sarna Majumder',             'SM',   '+8801711000003', 'teacher', 1, 'sarna.majumder@pstu.ac.bd',   'SARNA.MAJUMDER@PSTU.AC.BD',   'SARNA.MAJUMDER@PSTU.AC.BD'),
(5,  'sajal.saha@pstu.ac.bd',       'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Sajal Saha',                 'SS',   '+8801711000004', 'teacher', 1, 'sajal.saha@pstu.ac.bd',       'SAJAL.SAHA@PSTU.AC.BD',       'SAJAL.SAHA@PSTU.AC.BD'),
(6,  'manash.sarker@pstu.ac.bd',    'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Manash Sarker',             'MS',   '+8801711000005', 'teacher', 1, 'manash.sarker@pstu.ac.bd',    'MANASH.SARKER@PSTU.AC.BD',    'MANASH.SARKER@PSTU.AC.BD'),
(7,  'arpita.howlader@pstu.ac.bd',  'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Arpita Howlader',            'AH',   '+8801711000006', 'teacher', 1, 'arpita.howlader@pstu.ac.bd',  'ARPITA.HOWLADER@PSTU.AC.BD',  'ARPITA.HOWLADER@PSTU.AC.BD'),
(8,  'jamal.hossain@pstu.ac.bd',    'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Mohammad Jamal Hossain',     'MJH',  '+8801711000007', 'teacher', 1, 'jamal.hossain@pstu.ac.bd',    'JAMAL.HOSSAIN@PSTU.AC.BD',    'JAMAL.HOSSAIN@PSTU.AC.BD'),
(9,  'abdul.masud@pstu.ac.bd',      'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Dr. Md Abdul Masud',          'MAM',  '+8801711000008', 'teacher', 1, 'abdul.masud@pstu.ac.bd',      'ABDUL.MASUD@PSTU.AC.BD',      'ABDUL.MASUD@PSTU.AC.BD'),
(10, 'chinmay.bepery@pstu.ac.bd',   'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Professor Chinmay Bepery',    'CB',   '+8801711000009', 'teacher', 1, 'chinmay.bepery@pstu.ac.bd',   'CHINMAY.BEPERY@PSTU.AC.BD',   'CHINMAY.BEPERY@PSTU.AC.BD'),
(11, 'atikur.rahaman@pstu.ac.bd',   'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Md Atikur Rahaman',          'MAR',  '+8801711000010', 'teacher', 1, 'atikur.rahaman@pstu.ac.bd',   'ATIKUR.RAHAMAN@PSTU.AC.BD',   'ATIKUR.RAHAMAN@PSTU.AC.BD'),
(12, 'mahbubur.rahman@pstu.ac.bd',  'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Md Mahbubur Rahman',         'MMR',  '+8801711000011', 'teacher', 1, 'mahbubur.rahman@pstu.ac.bd',  'MAHBUBUR.RAHMAN@PSTU.AC.BD',  'MAHBUBUR.RAHMAN@PSTU.AC.BD'),
(13, 'moinul.sayed@pstu.ac.bd',     'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Moinul Islam Sayed',         'MIS',  '+8801711000012', 'teacher', 1, 'moinul.sayed@pstu.ac.bd',     'MOINUL.SAYED@PSTU.AC.BD',     'MOINUL.SAYED@PSTU.AC.BD'),
(14, 'farjana.mim@pstu.ac.bd',      'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Dr. Farjana Sultana Mim',     'FSM',  '+8801711000013', 'teacher', 1, 'farjana.mim@pstu.ac.bd',      'FARJANA.MIM@PSTU.AC.BD',      'FARJANA.MIM@PSTU.AC.BD'),
(15, 'muhtasim@pstu.ac.bd',         'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Muhtasim',                   'MTS',  '+8801711000014', 'teacher', 1, 'muhtasim@pstu.ac.bd',         'MUHTASIM@PSTU.AC.BD',         'MUHTASIM@PSTU.AC.BD'),
(16, 'belal.hossain@pstu.ac.bd',    'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Dr. Md. Belal Hossain',      'MBH',  '+8801711000015', 'teacher', 1, 'belal.hossain@pstu.ac.bd',    'BELAL.HOSSAIN@PSTU.AC.BD',    'BELAL.HOSSAIN@PSTU.AC.BD'),
(17, 'masudur.rahaman@pstu.ac.bd',  'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Dr. Muhammad Masudur Rahaman','MSR',  '+8801711000016', 'teacher', 1, 'masudur.rahaman@pstu.ac.bd',  'MASUDUR.RAHAMAN@PSTU.AC.BD',  'MASUDUR.RAHAMAN@PSTU.AC.BD'),
(18, 'mehetaj.parvine@pstu.ac.bd',  'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Mehetaj Parvine',             'MP',   '+8801711000017', 'teacher', 1, 'mehetaj.parvine@pstu.ac.bd',  'MEHETAJ.PARVINE@PSTU.AC.BD',  'MEHETAJ.PARVINE@PSTU.AC.BD'),
(19, 'khokon.hossen@pstu.ac.bd',    'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Dr. Khokon Hossen',           'DKH',  '+8801711000018', 'teacher', 1, 'khokon.hossen@pstu.ac.bd',    'KHOKON.HOSSEN@PSTU.AC.BD',    'KHOKON.HOSSEN@PSTU.AC.BD'),
(20, 'olly.chowdhury@pstu.ac.bd',   'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Prof. Dr. Olly Roy Chowdhury','ORC',  '+8801711000019', 'teacher', 1, 'olly.chowdhury@pstu.ac.bd',   'OLLY.CHOWDHURY@PSTU.AC.BD',   'OLLY.CHOWDHURY@PSTU.AC.BD'),
(21, 'humaira.takia@pstu.ac.bd',    'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Humaira Takia',              'HT',   '+8801711000020', 'teacher', 1, 'humaira.takia@pstu.ac.bd',    'HUMAIRA.TAKIA@PSTU.AC.BD',    'HUMAIRA.TAKIA@PSTU.AC.BD'),
(22, 'taohidul.islam@pstu.ac.bd',   'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Dr. S.M. Taohidul Islam',     'SMT',  '+8801711000021', 'teacher', 1, 'taohidul.islam@pstu.ac.bd',   'TAOHIDUL.ISLAM@PSTU.AC.BD',   'TAOHIDUL.ISLAM@PSTU.AC.BD'),
(23, 'naimur.rahman@pstu.ac.bd',    'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Md. Naimur Rahman',          'NR',   '+8801711000022', 'teacher', 1, 'naimur.rahman@pstu.ac.bd',    'NAIMUR.RAHMAN@PSTU.AC.BD',    'NAIMUR.RAHMAN@PSTU.AC.BD'),
(24, 'monibor.rahman@pstu.ac.bd',   'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Md. Monibor Rahman',          'MBR',  '+8801711000023', 'teacher', 1, 'monibor.rahman@pstu.ac.bd',   'MONIBOR.RAHMAN@PSTU.AC.BD',   'MONIBOR.RAHMAN@PSTU.AC.BD'),
(25, 'masud.rana@pstu.ac.bd',       'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Muhammad Masud Rana',         'MMRa', '+8801711000024', 'teacher', 1, 'masud.rana@pstu.ac.bd',       'MASUD.RANA@PSTU.AC.BD',       'MASUD.RANA@PSTU.AC.BD'),
(26, 'ashique.sadi@pstu.ac.bd',     'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Ashique-E-Elahi Sadi',        'AES',  '+8801711000025', 'teacher', 1, 'ashique.sadi@pstu.ac.bd',     'ASHIQUE.SADI@PSTU.AC.BD',     'ASHIQUE.SADI@PSTU.AC.BD'),
(27, 'jaid.jim@pstu.ac.bd',         'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Abdullah Al Jaid Jim',        'AAJ',  '+8801711000026', 'teacher', 1, 'jaid.jim@pstu.ac.bd',         'JAID.JIM@PSTU.AC.BD',         'JAID.JIM@PSTU.AC.BD');

-- 2.3 CSE 2023-2024 Cohort Students (UserIds 28 to 89, 62 Students)
INSERT INTO Users (UserId, Email, PasswordHash, FullName, Initials, PhoneNumber, Role, IsActive, UserName, NormalizedUserName, NormalizedEmail) VALUES
(28, '2302002@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'SAJIB AHMED',               'SA',  '11780', 'student', 1, '2302002@student.pstu.ac.bd', '2302002@STUDENT.PSTU.AC.BD', '2302002@STUDENT.PSTU.AC.BD'),
(29, '2302004@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. MAHAFUZ AHMED',        'MMA', '11782', 'student', 1, '2302004@student.pstu.ac.bd', '2302004@STUDENT.PSTU.AC.BD', '2302004@STUDENT.PSTU.AC.BD'),
(30, '2302005@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'ARONYO BARAL',             'AB',  '11783', 'student', 1, '2302005@student.pstu.ac.bd', '2302005@STUDENT.PSTU.AC.BD', '2302005@STUDENT.PSTU.AC.BD'),
(31, '2302006@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. REHAN ISLAM',          'MRI', '11784', 'student', 1, '2302006@student.pstu.ac.bd', '2302006@STUDENT.PSTU.AC.BD', '2302006@STUDENT.PSTU.AC.BD'),
(32, '2302007@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. SELIM HOSSAIN',        'MSH', '11785', 'student', 1, '2302007@student.pstu.ac.bd', '2302007@STUDENT.PSTU.AC.BD', '2302007@STUDENT.PSTU.AC.BD'),
(33, '2302008@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. LEON ISLAM',           'MLI', '11786', 'student', 1, '2302008@student.pstu.ac.bd', '2302008@STUDENT.PSTU.AC.BD', '2302008@STUDENT.PSTU.AC.BD'),
(34, '2302010@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'SADNAN ISLAM SAMIN',       'SIS', '11788', 'student', 1, '2302010@student.pstu.ac.bd', '2302010@STUDENT.PSTU.AC.BD', '2302010@STUDENT.PSTU.AC.BD'),
(35, '2302011@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'A.A. KAFE',                'AAK', '11789', 'student', 1, '2302011@student.pstu.ac.bd', '2302011@STUDENT.PSTU.AC.BD', '2302011@STUDENT.PSTU.AC.BD'),
(36, '2302013@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'AFSANA AFRIN RUPA',        'AAR', '11791', 'student', 1, '2302013@student.pstu.ac.bd', '2302013@STUDENT.PSTU.AC.BD', '2302013@STUDENT.PSTU.AC.BD'),
(37, '2302014@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'KAZI TANVIR AHAMED',       'KTA', '11792', 'cr',      1, '2302014@student.pstu.ac.bd', '2302014@STUDENT.PSTU.AC.BD', '2302014@STUDENT.PSTU.AC.BD'),
(38, '2302015@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. ABDULLAH',             'MA',  '11793', 'student', 1, '2302015@student.pstu.ac.bd', '2302015@STUDENT.PSTU.AC.BD', '2302015@STUDENT.PSTU.AC.BD'),
(39, '2302016@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'HIND BISWAS',              'HB',  '11794', 'student', 1, '2302016@student.pstu.ac.bd', '2302016@STUDENT.PSTU.AC.BD', '2302016@STUDENT.PSTU.AC.BD'),
(40, '2302017@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. ABRAR MAHIR',          'MAM', '11795', 'student', 1, '2302017@student.pstu.ac.bd', '2302017@STUDENT.PSTU.AC.BD', '2302017@STUDENT.PSTU.AC.BD'),
(41, '2302018@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MIRAJUL ALAM SANI',        'MAS', '11796', 'student', 1, '2302018@student.pstu.ac.bd', '2302018@STUDENT.PSTU.AC.BD', '2302018@STUDENT.PSTU.AC.BD'),
(42, '2302019@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'FAOZIA ABIDA NIMMI',       'FAN', '11797', 'student', 1, '2302019@student.pstu.ac.bd', '2302019@STUDENT.PSTU.AC.BD', '2302019@STUDENT.PSTU.AC.BD'),
(43, '2302020@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MEHERUNNESSA LABONI',      'ML',  '11798', 'student', 1, '2302020@student.pstu.ac.bd', '2302020@STUDENT.PSTU.AC.BD', '2302020@STUDENT.PSTU.AC.BD'),
(44, '2302021@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'ZIHAD HOSSEN JOY',         'ZHJ', '11799', 'student', 1, '2302021@student.pstu.ac.bd', '2302021@STUDENT.PSTU.AC.BD', '2302021@STUDENT.PSTU.AC.BD'),
(45, '2302022@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'ARPITA DAS',               'AD',  '11800', 'student', 1, '2302022@student.pstu.ac.bd', '2302022@STUDENT.PSTU.AC.BD', '2302022@STUDENT.PSTU.AC.BD'),
(46, '2302023@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'NYMATUL JANNAT NISHU',     'NJN', '11801', 'student', 1, '2302023@student.pstu.ac.bd', '2302023@STUDENT.PSTU.AC.BD', '2302023@STUDENT.PSTU.AC.BD'),
(47, '2302025@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'M. TANVIR KABIR',          'MTK', '11803', 'student', 1, '2302025@student.pstu.ac.bd', '2302025@STUDENT.PSTU.AC.BD', '2302025@STUDENT.PSTU.AC.BD'),
(48, '2302026@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. HASIBUR RAHMAN',       'MHR', '11804', 'student', 1, '2302026@student.pstu.ac.bd', '2302026@STUDENT.PSTU.AC.BD', '2302026@STUDENT.PSTU.AC.BD'),
(49, '2302027@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'PRIYANTO DEBNATH',         'PD',  '11805', 'student', 1, '2302027@student.pstu.ac.bd', '2302027@STUDENT.PSTU.AC.BD', '2302027@STUDENT.PSTU.AC.BD'),
(50, '2302029@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'NAJMUL',                   'N',   '11807', 'student', 1, '2302029@student.pstu.ac.bd', '2302029@STUDENT.PSTU.AC.BD', '2302029@STUDENT.PSTU.AC.BD'),
(51, '2302031@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'TANVIR AHMED',             'TAH', '11809', 'student', 1, '2302031@student.pstu.ac.bd', '2302031@STUDENT.PSTU.AC.BD', '2302031@STUDENT.PSTU.AC.BD'),
(52, '2302032@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'SHUBRATO CHANDRA DASH',    'SCD', '11810', 'student', 1, '2302032@student.pstu.ac.bd', '2302032@STUDENT.PSTU.AC.BD', '2302032@STUDENT.PSTU.AC.BD'),
(53, '2302033@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MOST. MIM',                'MM',  '11811', 'student', 1, '2302033@student.pstu.ac.bd', '2302033@STUDENT.PSTU.AC.BD', '2302033@STUDENT.PSTU.AC.BD'),
(54, '2302034@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. TAWHID HASAN',         'MTH', '11812', 'student', 1, '2302034@student.pstu.ac.bd', '2302034@STUDENT.PSTU.AC.BD', '2302034@STUDENT.PSTU.AC.BD'),
(55, '2302035@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. SHAMIM',               'MSH', '11813', 'student', 1, '2302035@student.pstu.ac.bd', '2302035@STUDENT.PSTU.AC.BD', '2302035@STUDENT.PSTU.AC.BD'),
(56, '2302036@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. AMINUL ISLAM AKIB',    'MAI', '11814', 'student', 1, '2302036@student.pstu.ac.bd', '2302036@STUDENT.PSTU.AC.BD', '2302036@STUDENT.PSTU.AC.BD'),
(57, '2302038@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'ROWNAK ISLAM NABIL',       'RIN', '11816', 'student', 1, '2302038@student.pstu.ac.bd', '2302038@STUDENT.PSTU.AC.BD', '2302038@STUDENT.PSTU.AC.BD'),
(58, '2302039@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'JAYED AHMED SAIF',         'JAS', '11817', 'student', 1, '2302039@student.pstu.ac.bd', '2302039@STUDENT.PSTU.AC.BD', '2302039@STUDENT.PSTU.AC.BD'),
(59, '2302041@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'SHAKHAR MONDOL',           'SM',  '11819', 'cr',      1, '2302041@student.pstu.ac.bd', '2302041@STUDENT.PSTU.AC.BD', '2302041@STUDENT.PSTU.AC.BD'),
(60, '2302042@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'PRODIP HORE',               'PH',  '11820', 'student', 1, '2302042@student.pstu.ac.bd', '2302042@STUDENT.PSTU.AC.BD', '2302042@STUDENT.PSTU.AC.BD'),
(61, '2302043@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'TANZIL AHMED',             'TA',  '11821', 'student', 1, '2302043@student.pstu.ac.bd', '2302043@STUDENT.PSTU.AC.BD', '2302043@STUDENT.PSTU.AC.BD'),
(62, '2302045@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'TONMOY DATTA TOPU',        'TDT', '11823', 'student', 1, '2302045@student.pstu.ac.bd', '2302045@STUDENT.PSTU.AC.BD', '2302045@STUDENT.PSTU.AC.BD'),
(63, '2302046@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'TANMAY CHANDRA SHARMA',    'TCS', '11824', 'student', 1, '2302046@student.pstu.ac.bd', '2302046@STUDENT.PSTU.AC.BD', '2302046@STUDENT.PSTU.AC.BD'),
(64, '2302047@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'SAJIB BOSU',                'SB',  '11825', 'student', 1, '2302047@student.pstu.ac.bd', '2302047@STUDENT.PSTU.AC.BD', '2302047@STUDENT.PSTU.AC.BD'),
(65, '2302048@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MONDIRA BISWAS',           'MB',  '11826', 'student', 1, '2302048@student.pstu.ac.bd', '2302048@STUDENT.PSTU.AC.BD', '2302048@STUDENT.PSTU.AC.BD'),
(66, '2302049@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'TANVIR ISHRAK',            'TI',  '11827', 'student', 1, '2302049@student.pstu.ac.bd', '2302049@STUDENT.PSTU.AC.BD', '2302049@STUDENT.PSTU.AC.BD'),
(67, '2302050@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'AHNAF TAHMID',             'AT',  '11828', 'student', 1, '2302050@student.pstu.ac.bd', '2302050@STUDENT.PSTU.AC.BD', '2302050@STUDENT.PSTU.AC.BD'),
(68, '2302051@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. TASNIMUL HASAN',       'MTH', '11829', 'student', 1, '2302051@student.pstu.ac.bd', '2302051@STUDENT.PSTU.AC.BD', '2302051@STUDENT.PSTU.AC.BD'),
(69, '2302052@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. SHAFIUL AZAM',         'MSA', '11830', 'student', 1, '2302052@student.pstu.ac.bd', '2302052@STUDENT.PSTU.AC.BD', '2302052@STUDENT.PSTU.AC.BD'),
(70, '2302053@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'A. F. NAFI',               'AFN', '11831', 'student', 1, '2302053@student.pstu.ac.bd', '2302053@STUDENT.PSTU.AC.BD', '2302053@STUDENT.PSTU.AC.BD'),
(71, '2302054@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'SM ARIFUZZAMAN',           'SMA', '11832', 'student', 1, '2302054@student.pstu.ac.bd', '2302054@STUDENT.PSTU.AC.BD', '2302054@STUDENT.PSTU.AC.BD'),
(72, '2302055@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'AFSIA TASNIM',             'AT',  '11833', 'student', 1, '2302055@student.pstu.ac.bd', '2302055@STUDENT.PSTU.AC.BD', '2302055@STUDENT.PSTU.AC.BD'),
(73, '2302056@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD SAKIBUL ISLAM SHOVON',  'SIS', '11834', 'student', 1, '2302056@student.pstu.ac.bd', '2302056@STUDENT.PSTU.AC.BD', '2302056@STUDENT.PSTU.AC.BD'),
(74, '2302057@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'FATIN ILHAM',              'FI',  '11835', 'student', 1, '2302057@student.pstu.ac.bd', '2302057@STUDENT.PSTU.AC.BD', '2302057@STUDENT.PSTU.AC.BD'),
(75, '2302059@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'ADITI GAIN',               'AG',  '11837', 'student', 1, '2302059@student.pstu.ac.bd', '2302059@STUDENT.PSTU.AC.BD', '2302059@STUDENT.PSTU.AC.BD'),
(76, '2302061@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MAHMUD FAISAL FAHAD',      'MFF', '11839', 'student', 1, '2302061@student.pstu.ac.bd', '2302061@STUDENT.PSTU.AC.BD', '2302061@STUDENT.PSTU.AC.BD'),
(77, '2302062@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. MAMUN',                'MM',  '11840', 'student', 1, '2302062@student.pstu.ac.bd', '2302062@STUDENT.PSTU.AC.BD', '2302062@STUDENT.PSTU.AC.BD'),
(78, '2302064@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'SHAHRIAR HOSSAIN',         'SH',  '11842', 'student', 1, '2302064@student.pstu.ac.bd', '2302064@STUDENT.PSTU.AC.BD', '2302064@STUDENT.PSTU.AC.BD'),
(79, '2302065@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. MAHADI HASSAN',        'MMH', '11843', 'student', 1, '2302065@student.pstu.ac.bd', '2302065@STUDENT.PSTU.AC.BD', '2302065@STUDENT.PSTU.AC.BD'),
(80, '2302066@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. MUSTAKIN HOSSEN',      'MMH', '11844', 'student', 1, '2302066@student.pstu.ac.bd', '2302066@STUDENT.PSTU.AC.BD', '2302066@STUDENT.PSTU.AC.BD'),
(81, '2302067@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'ASIF MD. IQBAL SOURAV',    'AIS', '11845', 'student', 1, '2302067@student.pstu.ac.bd', '2302067@STUDENT.PSTU.AC.BD', '2302067@STUDENT.PSTU.AC.BD'),
(82, '2302068@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. TANVIR ANJUM',         'MTA', '11846', 'student', 1, '2302068@student.pstu.ac.bd', '2302068@STUDENT.PSTU.AC.BD', '2302068@STUDENT.PSTU.AC.BD'),
(83, '2302069@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'ASHIKUR RAHMAN',           'AR',  '11847', 'student', 1, '2302069@student.pstu.ac.bd', '2302069@STUDENT.PSTU.AC.BD', '2302069@STUDENT.PSTU.AC.BD'),
(84, '2302070@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. RAFY HOSSAIN',         'MRH', '11848', 'student', 1, '2302070@student.pstu.ac.bd', '2302070@STUDENT.PSTU.AC.BD', '2302070@STUDENT.PSTU.AC.BD'),
(85, '2302071@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'TOHA TALUKDER',            'TT',  '11849', 'student', 1, '2302071@student.pstu.ac.bd', '2302071@STUDENT.PSTU.AC.BD', '2302071@STUDENT.PSTU.AC.BD'),
(86, '2302072@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'MD. AZIZUR RAHAMAN',       'MAR', '11850', 'student', 1, '2302072@student.pstu.ac.bd', '2302072@STUDENT.PSTU.AC.BD', '2302072@STUDENT.PSTU.AC.BD'),
(87, '2302073@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'AMRAN HOSSAIN',            'AH',  '12131', 'student', 1, '2302073@student.pstu.ac.bd', '2302073@STUDENT.PSTU.AC.BD', '2302073@STUDENT.PSTU.AC.BD'),
(88, '2302075@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'YOUNUS AHMAD RONO',        'YAR', '12014', 'student', 1, '2302075@student.pstu.ac.bd', '2302075@STUDENT.PSTU.AC.BD', '2302075@STUDENT.PSTU.AC.BD'),
(89, '2302076@student.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#', 'TAHSIN BABU',               'TB',  '12136', 'student', 1, '2302076@student.pstu.ac.bd', '2302076@STUDENT.PSTU.AC.BD', '2302076@STUDENT.PSTU.AC.BD');

-- 2.4 External Instructors (UserIds 90 to 94)
INSERT INTO Users (UserId, Email, PasswordHash, FullName, Initials, PhoneNumber, Role, IsActive, UserName, NormalizedUserName, NormalizedEmail) VALUES
(90, 'badiuzzaman@external.pstu.ac.bd', 'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Prof. Dr. Badiuzzaman',              'BDZ', '+8801722000001', 'teacher', 1, 'badiuzzaman@external.pstu.ac.bd', 'BADIUZZAMAN@EXTERNAL.PSTU.AC.BD', 'BADIUZZAMAN@EXTERNAL.PSTU.AC.BD'),
(91, 'abul.basher@external.pstu.ac.bd',  'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Professor Abul Basher Khan',         'ABK', '+8801722000002', 'teacher', 1, 'abul.basher@external.pstu.ac.bd',  'ABUL.BASHER@EXTERNAL.PSTU.AC.BD',  'ABUL.BASHER@EXTERNAL.PSTU.AC.BD'),
(92, 'nizam.uddin@external.pstu.ac.bd',  'AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Professor Dr. Md. Nizam Uddin',     'DNI', '+8801722000003', 'teacher', 1, 'nizam.uddin@external.pstu.ac.bd',  'NIZAM.UDDIN@EXTERNAL.PSTU.AC.BD',  'NIZAM.UDDIN@EXTERNAL.PSTU.AC.BD'),
(93, 'shahidul.islam@external.pstu.ac.bd','AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'Professor Dr. Md. Shahidul Islam', 'MSI', '+8801722000004', 'teacher', 1, 'shahidul.islam@external.pstu.ac.bd','SHAHIDUL.ISLAM@EXTERNAL.PSTU.AC.BD','SHAHIDUL.ISLAM@EXTERNAL.PSTU.AC.BD'),
(94, 'unresolved.pea@external.pstu.ac.bd','AQAAAAIAAYagAAAAEPrototypeHashTeacher2026!#', 'PEA [UNRESOLVED SOURCE ABBREVIATION]','PEA', '+8801722000005', 'teacher', 1, 'unresolved.pea@external.pstu.ac.bd','UNRESOLVED.PEA@EXTERNAL.PSTU.AC.BD','UNRESOLVED.PEA@EXTERNAL.PSTU.AC.BD');

SET IDENTITY_INSERT Users OFF;
PRINT '✓ Inserted 94 Users (1 Admin, 26 CSE Faculty, 62 Students, 5 External Instructors).';
GO

-- ============================================================================
-- 3. ACADEMIC STRUCTURE (Departments, Semesters, Sections)
-- ============================================================================
SET IDENTITY_INSERT Departments ON;
INSERT INTO Departments (DepartmentId, Code, Name, Faculty, HeadOfDepartmentUserId, IsActive) VALUES
(1, 'CSE', 'Computer Science and Engineering', 'Faculty of Computer Science and Engineering', 2, 1),
(2, 'EXT', 'External Academic Departments', 'Faculty of Science / External', NULL, 1);
SET IDENTITY_INSERT Departments OFF;
GO

SET IDENTITY_INSERT Semesters ON;
INSERT INTO Semesters (SemesterId, SemesterNumber, Batch, AcademicYear, Title, StartDate, EndDate, IsActive) VALUES
(1, 4, '2023-2024', '2025', 'Level-2, Semester-II', '2026-06-23', '2026-12-31', 1),
(2, 1, '2025-2026', '2026', 'Level-1, Semester-I',  '2026-03-10', '2026-06-30', 0),
(3, 2, '2024-2025', '2026', 'Level-1, Semester-II', '2026-01-29', '2026-06-30', 0),
(4, 6, '2022-2023', '2025', 'Level-3, Semester-II', '2026-08-10', '2026-12-31', 0),
(5, 7, '2021-2022', '2025', 'Level-4, Semester-I',  '2026-07-18', '2026-12-31', 0);
SET IDENTITY_INSERT Semesters OFF;
GO

SET IDENTITY_INSERT Sections ON;
INSERT INTO Sections (SectionId, DepartmentId, SemesterId, SectionName, ClassRepresentativeUserId, IsActive) VALUES
(1, 1, 1, 'A', 37, 1), -- 4th Semester Section A (CR: Kazi Tanvir Ahamed, Roll: 2302014)
(2, 1, 1, 'B', 59, 1), -- 4th Semester Section B (CR: Shakhar Mondol, Roll: 2302041)
(3, 1, 2, 'A', NULL, 1), -- 1st Semester Section A
(4, 1, 3, 'A', NULL, 1), -- 2nd Semester Section A
(5, 1, 4, 'A', NULL, 1), -- 6th Semester Section A
(6, 1, 5, 'A', NULL, 1); -- 7th Semester Section A
SET IDENTITY_INSERT Sections OFF;
PRINT '✓ Inserted 2 Departments, 5 Semesters (1st, 2nd, 4th, 6th, 7th), and Sections.';
GO

-- ============================================================================
-- 4. TEACHERS (26 CSE Faculty Members + 5 External Instructors)
-- Murad Sir (Golam Md. Muradul Bashir) is TeacherId = 1
-- ============================================================================
SET IDENTITY_INSERT Teachers ON;
INSERT INTO Teachers (TeacherId, UserId, DepartmentId, Designation, LecturerInitials, OfficeRoom, Status) VALUES
-- CSE Faculty (Teachers 1 to 26)
(1,  2,  1, 'Professor',           'GMB',  'Academic Bldg-1, Room 401', 'Active'), -- Golam Md. Muradul Bashir (MB)
(2,  3,  1, 'Professor',           'MSZ',  'Academic Bldg-1, Room 402', 'Active'), -- Dr. Md. Samsuzzaman
(3,  4,  1, 'Associate Professor', 'SM',   'Academic Bldg-1, Room 403', 'Active'), -- Sarna Majumder
(4,  5,  1, 'Assistant Professor', 'SS',   'Academic Bldg-1, Room 404', 'Active'), -- Sajal Saha
(5,  6,  1, 'Assistant Professor', 'MS',   'Academic Bldg-1, Room 405', 'Active'), -- Manash Sarker
(6,  7,  1, 'Assistant Professor', 'AH',   'Academic Bldg-1, Room 406', 'Active'), -- Arpita Howlader
(7,  8,  1, 'Professor',           'MJH',  'Academic Bldg-1, Room 407', 'Active'), -- Mohammad Jamal Hossain (MJI)
(8,  9,  1, 'Professor',           'MAM',  'Academic Bldg-1, Room 408', 'Active'), -- Dr. Md Abdul Masud
(9,  10, 1, 'Professor',           'CB',   'Academic Bldg-1, Room 409', 'Active'), -- Professor Chinmay Bepery
(10, 11, 1, 'Professor',           'MAR',  'Academic Bldg-1, Room 410', 'Active'), -- Md Atikur Rahaman
(11, 12, 1, 'Associate Professor', 'MMR',  'Academic Bldg-1, Room 411', 'Active'), -- Md Mahbubur Rahman
(12, 13, 1, 'Assistant Professor', 'MIS',  'Academic Bldg-1, Room 412', 'Active'), -- Moinul Islam Sayed
(13, 14, 1, 'Lecturer',            'FSM',  'Academic Bldg-1, Room 413', 'Active'), -- Dr. Farjana Sultana Mim
(14, 15, 1, 'Lecturer',            'MTS',  'Academic Bldg-1, Room 414', 'Active'), -- Muhtasim
(15, 16, 1, 'Professor',           'MBH',  'Academic Bldg-1, Room 415', 'Active'), -- Dr. Md. Belal Hossain
(16, 17, 1, 'Professor',           'MSR',  'Academic Bldg-1, Room 416', 'Active'), -- Dr. Muhammad Masudur Rahaman
(17, 18, 1, 'Assistant Professor', 'MP',   'Academic Bldg-1, Room 417', 'Active'), -- Mehetaj Parvine
(18, 19, 1, 'Professor',           'DKH',  'Academic Bldg-1, Room 418', 'Active'), -- Dr. Khokon Hossen
(19, 20, 1, 'Professor',           'ORC',  'Academic Bldg-1, Room 419', 'Active'), -- Prof. Dr. Olly Roy Chowdhury
(20, 21, 1, 'Associate Professor', 'HT',   'Academic Bldg-1, Room 420', 'Active'), -- Humaira Takia
(21, 22, 1, 'Professor',           'SMT',  'Academic Bldg-1, Room 421', 'Active'), -- Dr. S.M. Taohidul Islam (SMI)
(22, 23, 1, 'Professor',           'NR',   'Academic Bldg-1, Room 422', 'Active'), -- Md. Naimur Rahman
(23, 24, 1, 'Assistant Professor', 'MBR',  'Academic Bldg-1, Room 423', 'Active'), -- Md. Monibor Rahman
(24, 25, 1, 'Assistant Professor', 'MMRa', 'Academic Bldg-1, Room 424', 'Active'), -- Muhammad Masud Rana
(25, 26, 1, 'Assistant Professor', 'AES',  'Academic Bldg-1, Room 425', 'Active'), -- Ashique-E-Elahi Sadi
(26, 27, 1, 'Lecturer',            'AAJ',  'Academic Bldg-1, Room 426', 'Active'), -- Abdullah Al Jaid Jim

-- External Instructors (Teachers 27 to 31, DeptId = 2)
(27, 90, 2, 'Professor',           'BDZ',  'External Academic Building', 'Active'), -- Prof. Dr. Badiuzzaman
(28, 91, 2, 'Professor',           'ABK',  'External Academic Building', 'Active'), -- Professor Abul Basher Khan
(29, 92, 2, 'Professor',           'DNI',  'External Academic Building', 'Active'), -- Professor Dr. Md. Nizam Uddin
(30, 93, 2, 'Professor',           'MSI',  'External Academic Building', 'Active'), -- Professor Dr. Md. Shahidul Islam
(31, 94, 2, 'External Instructor', 'PEA',  'External Academic Building', 'Active'); -- PEA [UNRESOLVED SOURCE ABBREVIATION]

SET IDENTITY_INSERT Teachers OFF;
PRINT '✓ Inserted 31 Teachers (26 CSE Faculty, 5 External Instructors).';
GO

-- ============================================================================
-- 5. STUDENTS (62 CSE Students from 2023-2024 Cohort, Active in 4th Semester)
-- ============================================================================
SET IDENTITY_INSERT Students ON;
INSERT INTO Students (StudentId, UserId, StudentIdNumber, DepartmentId, SemesterId, SectionId, EnrollmentSession, Status) VALUES
-- Section A (1 to 31)
(1,  28, '2302002', 1, 1, 1, '2023-2024', 'Active'),
(2,  29, '2302004', 1, 1, 1, '2023-2024', 'Active'),
(3,  30, '2302005', 1, 1, 1, '2023-2024', 'Active'),
(4,  31, '2302006', 1, 1, 1, '2023-2024', 'Active'),
(5,  32, '2302007', 1, 1, 1, '2023-2024', 'Active'),
(6,  33, '2302008', 1, 1, 1, '2023-2024', 'Active'),
(7,  34, '2302010', 1, 1, 1, '2023-2024', 'Active'),
(8,  35, '2302011', 1, 1, 1, '2023-2024', 'Active'),
(9,  36, '2302013', 1, 1, 1, '2023-2024', 'Active'),
(10, 37, '2302014', 1, 1, 1, '2023-2024', 'Active'), -- CR Section A
(11, 38, '2302015', 1, 1, 1, '2023-2024', 'Active'),
(12, 39, '2302016', 1, 1, 1, '2023-2024', 'Active'),
(13, 40, '2302017', 1, 1, 1, '2023-2024', 'Active'),
(14, 41, '2302018', 1, 1, 1, '2023-2024', 'Active'),
(15, 42, '2302019', 1, 1, 1, '2023-2024', 'Active'),
(16, 43, '2302020', 1, 1, 1, '2023-2024', 'Active'),
(17, 44, '2302021', 1, 1, 1, '2023-2024', 'Active'),
(18, 45, '2302022', 1, 1, 1, '2023-2024', 'Active'),
(19, 46, '2302023', 1, 1, 1, '2023-2024', 'Active'),
(20, 47, '2302025', 1, 1, 1, '2023-2024', 'Active'),
(21, 48, '2302026', 1, 1, 1, '2023-2024', 'Active'),
(22, 49, '2302027', 1, 1, 1, '2023-2024', 'Active'),
(23, 50, '2302029', 1, 1, 1, '2023-2024', 'Active'),
(24, 51, '2302031', 1, 1, 1, '2023-2024', 'Active'),
(25, 52, '2302032', 1, 1, 1, '2023-2024', 'Active'),
(26, 53, '2302033', 1, 1, 1, '2023-2024', 'Active'),
(27, 54, '2302034', 1, 1, 1, '2023-2024', 'Active'),
(28, 55, '2302035', 1, 1, 1, '2023-2024', 'Active'),
(29, 56, '2302036', 1, 1, 1, '2023-2024', 'Active'),
(30, 57, '2302038', 1, 1, 1, '2023-2024', 'Active'),
(31, 58, '2302039', 1, 1, 1, '2023-2024', 'Active'),
-- Section B (32 to 62)
(32, 59, '2302041', 1, 1, 2, '2023-2024', 'Active'), -- CR Section B
(33, 60, '2302042', 1, 1, 2, '2023-2024', 'Active'),
(34, 61, '2302043', 1, 1, 2, '2023-2024', 'Active'),
(35, 62, '2302045', 1, 1, 2, '2023-2024', 'Active'),
(36, 63, '2302046', 1, 1, 2, '2023-2024', 'Active'),
(37, 64, '2302047', 1, 1, 2, '2023-2024', 'Active'),
(38, 65, '2302048', 1, 1, 2, '2023-2024', 'Active'),
(39, 66, '2302049', 1, 1, 2, '2023-2024', 'Active'),
(40, 67, '2302050', 1, 1, 2, '2023-2024', 'Active'),
(41, 68, '2302051', 1, 1, 2, '2023-2024', 'Active'),
(42, 69, '2302052', 1, 1, 2, '2023-2024', 'Active'),
(43, 70, '2302053', 1, 1, 2, '2023-2024', 'Active'),
(44, 71, '2302054', 1, 1, 2, '2023-2024', 'Active'),
(45, 72, '2302055', 1, 1, 2, '2023-2024', 'Active'),
(46, 73, '2302056', 1, 1, 2, '2023-2024', 'Active'),
(47, 74, '2302057', 1, 1, 2, '2023-2024', 'Active'),
(48, 75, '2302059', 1, 1, 2, '2023-2024', 'Active'),
(49, 76, '2302061', 1, 1, 2, '2023-2024', 'Active'),
(50, 77, '2302062', 1, 1, 2, '2023-2024', 'Active'),
(51, 78, '2302064', 1, 1, 2, '2023-2024', 'Active'),
(52, 79, '2302065', 1, 1, 2, '2023-2024', 'Active'),
(53, 80, '2302066', 1, 1, 2, '2023-2024', 'Active'),
(54, 81, '2302067', 1, 1, 2, '2023-2024', 'Active'),
(55, 82, '2302068', 1, 1, 2, '2023-2024', 'Active'),
(56, 83, '2302069', 1, 1, 2, '2023-2024', 'Active'),
(57, 84, '2302070', 1, 1, 2, '2023-2024', 'Active'),
(58, 85, '2302071', 1, 1, 2, '2023-2024', 'Active'),
(59, 86, '2302072', 1, 1, 2, '2023-2024', 'Active'),
(60, 87, '2302073', 1, 1, 2, '2023-2024', 'Active'),
(61, 88, '2302075', 1, 1, 2, '2023-2024', 'Active'),
(62, 89, '2302076', 1, 1, 2, '2023-2024', 'Active');
SET IDENTITY_INSERT Students OFF;
PRINT '✓ Inserted 62 Student profiles (31 in Section A, 31 in Section B).';
GO

-- ============================================================================
-- 6. PHYSICAL INFRASTRUCTURE (Rooms, Labs & External Academic Resources)
-- Classrooms (5 official): 301, 302, 303, 501, Virtual Classroom
-- Labs (5 official): CIT Lab, ACL Lab, Mobile Lab, Networking Lab, DLD Lab
-- Shared / External (2): PME Lab, Library 1st Floor
-- Room Allocation Group (1): CR-303/501
-- ============================================================================
SET IDENTITY_INSERT Rooms ON;
INSERT INTO Rooms (RoomId, RoomNumber, Building, Type, Capacity, IsAvailable) VALUES
-- Official Classrooms (1-5)
(1,  '301',               'Academic Building', 'Classroom',                  60,  1),
(2,  '302',               'Academic Building', 'Classroom',                  60,  1),
(3,  '303',               'Academic Building', 'Classroom',                  60,  1),
(4,  '501',               'Academic Building', 'Classroom',                  60,  1),
(5,  'Virtual Classroom', 'Virtual Campus',    'Classroom',                  100, 1),
-- Official CSE Laboratories (6-10)
(6,  'CIT Lab',           'CSE Building',      'Laboratory',                 40,  1),
(7,  'ACL Lab',           'CSE Building',      'Laboratory',                 40,  1),
(8,  'Mobile Lab',        'CSE Building',      'Laboratory',                 40,  1),
(9,  'Networking Lab',    'CSE Building',      'Laboratory',                 40,  1),
(10, 'DLD Lab',           'CSE Building',      'Laboratory',                 40,  1),
-- Source Routine Shared / External Resources (11-12)
(11, 'PME Lab',           'Petroleum Building','Shared / External Resource', 40,  1),
(12, 'Library 1st Floor', 'Central Library',   'Shared / External Resource', 60,  1),
-- Room Allocation Group (13)
(13, 'CR-303/501',        'Academic Building', 'Shared / External Resource', 60,  1);
SET IDENTITY_INSERT Rooms OFF;
PRINT '✓ Inserted 13 physical resources (5 Classrooms, 5 Labs, 2 Shared/External, 1 Room Group).';
GO

-- ============================================================================
-- 7. COURSES (47 Official PSTU CSE Courses across 5 Semesters)
-- ============================================================================
SET IDENTITY_INSERT Courses ON;
INSERT INTO Courses (CourseId, DepartmentId, CourseCode, CourseTitle, Credits, SemesterNumber, CourseType, IsActive) VALUES
(1, 1, 'CCE-221', 'Digital Logic Design', 3.00, 4, 'Theory', 1),
(2, 1, 'CCE-222', 'Digital Logic Design Sessional', 1.50, 4, 'Sessional', 1),
(3, 1, 'CCE-223', 'Database System', 3.00, 4, 'Theory', 1),
(4, 1, 'CCE-224', 'Database System Sessional', 1.50, 4, 'Sessional', 1),
(5, 1, 'AES-221', 'Government and Economics', 3.00, 4, 'Theory', 1),
(6, 1, 'MAT-221', 'Mathematics-IV', 3.00, 4, 'Theory', 1),
(7, 1, 'CIT-220', 'Web Programming Project', 1.50, 4, 'Sessional', 1),
(8, 1, 'CIT-221', 'Information System Analysis and Design', 3.00, 4, 'Theory', 1),
(9, 1, 'CIT-222', 'Information System Analysis and Design Sessional', 1.50, 4, 'Sessional', 1),
(10, 1, 'CIT-224', 'Computer Programming Contest-II', 0.00, 4, 'Sessional', 1),
(11, 1, 'PHY-111', 'Physics-I', 3.00, 1, 'Theory', 1),
(12, 1, 'PHY-112', 'Physics-I Sessional', 0.75, 1, 'Sessional', 1),
(13, 1, 'CHE-111', 'Chemistry', 3.00, 1, 'Theory', 1),
(14, 1, 'CHE-112', 'Chemistry Sessional', 0.75, 1, 'Sessional', 1),
(15, 1, 'MAT-111', 'Mathematics-I', 3.00, 1, 'Theory', 1),
(16, 1, 'EEE-111', 'Basic Electrical Engineering', 3.00, 1, 'Theory', 1),
(17, 1, 'EEE-112', 'Basic Electrical Engineering Sessional', 1.50, 1, 'Sessional', 1),
(18, 1, 'CIT-111', 'Programming Language', 3.00, 1, 'Theory', 1),
(19, 1, 'CIT-112', 'Programming Language Sessional', 1.50, 1, 'Sessional', 1),
(20, 1, 'CCE-112', 'Engineering Drawing', 0.75, 1, 'Sessional', 1),
(21, 1, 'PHY-121', 'Physics-II', 3.00, 2, 'Theory', 1),
(22, 1, 'PHY-122', 'Physics-II Sessional', 0.75, 2, 'Sessional', 1),
(23, 1, 'MAT-121', 'Mathematics-II', 3.00, 2, 'Theory', 1),
(24, 1, 'CIT-121', 'Discrete Mathematics', 3.00, 2, 'Theory', 1),
(25, 1, 'EEE-121', 'Electronic Device and Circuits', 3.00, 2, 'Theory', 1),
(26, 1, 'EEE-122', 'Electronic Device and Circuits Sessional', 1.50, 2, 'Sessional', 1),
(27, 1, 'CCE-121', 'Object Oriented Programming', 3.00, 2, 'Theory', 1),
(28, 1, 'CCE-122', 'Object Oriented Programming Sessional', 1.50, 2, 'Sessional', 1),
(29, 1, 'CIT-320', 'Software Development Project-II', 1.50, 6, 'Sessional', 1),
(30, 1, 'CIT-321', 'Operating System', 3.00, 6, 'Theory', 1),
(31, 1, 'CIT-322', 'Operating System Sessional', 1.50, 6, 'Sessional', 1),
(32, 1, 'CIT-323', 'Simulation and Modeling', 3.00, 6, 'Theory', 1),
(33, 1, 'CIT-324', 'Simulation and Modeling Sessional', 1.50, 6, 'Sessional', 1),
(34, 1, 'EEE-321', 'Digital Electronics and Pulse Techniques', 3.00, 6, 'Theory', 1),
(35, 1, 'EEE-322', 'Digital Electronics and Pulse Techniques Sessional', 0.75, 6, 'Sessional', 1),
(36, 1, 'CCE-321', 'Computer Peripheral and Interfacing', 3.00, 6, 'Theory', 1),
(37, 1, 'CCE-322', 'Computer Peripheral and Interfacing Sessional', 1.50, 6, 'Sessional', 1),
(38, 1, 'CCE-323', 'Optical Fiber Communication', 3.00, 6, 'Theory', 1),
(39, 1, 'CSE-410', 'Project/Thesis', 3.00, 7, 'Theory', 1),
(40, 1, 'CSE-412', 'Industrial Training', 1.00, 7, 'Sessional', 1),
(41, 1, 'CCE-411', 'Algorithm Engineering', 3.00, 7, 'Theory', 1),
(42, 1, 'CCE-413', 'VLSI Design', 3.00, 7, 'Theory', 1),
(43, 1, 'CCE-415', 'Network Routing and Switching', 3.00, 7, 'Theory', 1),
(44, 1, 'CCE-416', 'Network Routing and Switching Sessional', 1.50, 7, 'Sessional', 1),
(45, 1, 'CCE-417', 'Data Warehousing and Mining', 3.00, 7, 'Theory', 1),
(46, 1, 'CIT-411', 'Compiler Design and Autometa Theory', 3.00, 7, 'Theory', 1),
(47, 1, 'CIT-412', 'Compiler Design and Autometa Theory Sessional', 1.50, 7, 'Sessional', 1);
SET IDENTITY_INSERT Courses OFF;
PRINT '✓ Inserted 47 Courses across 5 Semesters.';
GO

-- ============================================================================
-- 8. COURSE OFFERINGS (57 Offerings for Semester Schedules)
-- ============================================================================
SET IDENTITY_INSERT CourseOfferings ON;
INSERT INTO CourseOfferings (OfferingId, CourseId, SemesterId, SectionId, PrimaryTeacherId, MaxStudents, IsActive) VALUES
-- 4th Semester Section A (Offerings 1-10)
(1,  1,  1, 1, 1,  60, 1), -- CCE-221 (MB)
(2,  2,  1, 1, 1,  45, 1), -- CCE-222 (MB)
(3,  3,  1, 1, 2,  60, 1), -- CCE-223 (MSZ)
(4,  4,  1, 1, 2,  45, 1), -- CCE-224 (MSZ)
(5,  5,  1, 1, 27, 60, 1), -- AES-221 (BDZ)
(6,  6,  1, 1, 15, 60, 1), -- MAT-221 (MBH)
(7,  7,  1, 1, 10, 45, 1), -- CIT-220 (MAR)
(8,  8,  1, 1, 14, 60, 1), -- CIT-221 (MTS)
(9,  9,  1, 1, 14, 45, 1), -- CIT-222 (MTS)
(10, 10, 1, 1, 8,  60, 1), -- CIT-224 (MAM)

-- 4th Semester Section B (Offerings 11-20)
(11, 1,  1, 2, 1,  60, 1), -- CCE-221 (MB)
(12, 2,  1, 2, 1,  45, 1), -- CCE-222 (MB)
(13, 3,  1, 2, 2,  60, 1), -- CCE-223 (MSZ)
(14, 4,  1, 2, 2,  45, 1), -- CCE-224 (MSZ)
(15, 5,  1, 2, 27, 60, 1), -- AES-221 (BDZ)
(16, 6,  1, 2, 15, 60, 1), -- MAT-221 (MBH)
(17, 7,  1, 2, 10, 45, 1), -- CIT-220 (MAR)
(18, 8,  1, 2, 14, 60, 1), -- CIT-221 (MTS)
(19, 9,  1, 2, 14, 45, 1), -- CIT-222 (MTS)
(20, 10, 1, 2, 8,  60, 1), -- CIT-224 (MAM)

-- 1st Semester Section A (Offerings 21-30)
(21, 11, 2, 3, 18, 60, 1), -- PHY-111 (DKH)
(22, 12, 2, 3, 18, 45, 1), -- PHY-112 (DKH)
(23, 13, 2, 3, 26, 60, 1), -- CHE-111 (AAJ)
(24, 14, 2, 3, 29, 45, 1), -- CHE-112 (DNI)
(25, 15, 2, 3, 15, 60, 1), -- MAT-111 (MBH)
(26, 16, 2, 3, 26, 60, 1), -- EEE-111 (AAJ)
(27, 17, 2, 3, 26, 45, 1), -- EEE-112 (AAJ)
(28, 18, 2, 3, 8,  60, 1), -- CIT-111 (MAM)
(29, 19, 2, 3, 8,  45, 1), -- CIT-112 (MAM)
(30, 20, 2, 3, 2,  45, 1), -- CCE-112 (MSZ)

-- 2nd Semester Section A (Offerings 31-38)
(31, 21, 3, 4, 18, 60, 1), -- PHY-121 (DKH)
(32, 22, 3, 4, 18, 45, 1), -- PHY-122 (DKH)
(33, 23, 3, 4, 15, 60, 1), -- MAT-121 (MBH)
(34, 24, 3, 4, 13, 60, 1), -- CIT-121 (FSM)
(35, 25, 3, 4, 25, 60, 1), -- EEE-121 (AES)
(36, 26, 3, 4, 25, 45, 1), -- EEE-122 (AES)
(37, 27, 3, 4, 2,  60, 1), -- CCE-121 (MSZ)
(38, 28, 3, 4, 2,  45, 1), -- CCE-122 (MSZ)

-- 6th Semester Section A (Offerings 39-48)
(39, 29, 4, 5, 10, 45, 1), -- CIT-320 (MAR)
(40, 30, 4, 5, 11, 60, 1), -- CIT-321 (MMR)
(41, 31, 4, 5, 11, 45, 1), -- CIT-322 (MMR)
(42, 32, 4, 5, 8,  60, 1), -- CIT-323 (MAM)
(43, 33, 4, 5, 8,  45, 1), -- CIT-324 (MAM)
(44, 34, 4, 5, 21, 60, 1), -- EEE-321 (SMI)
(45, 35, 4, 5, 21, 45, 1), -- EEE-322 (SMI)
(46, 36, 4, 5, 2,  60, 1), -- CCE-321 (MSZ)
(47, 37, 4, 5, 2,  45, 1), -- CCE-322 (MSZ)
(48, 38, 4, 5, 2,  60, 1), -- CCE-323 (MSZ)

-- 7th Semester Section A (Offerings 49-57)
(49, 39, 5, 6, 1,  60, 1), -- CSE-410 (MB)
(50, 40, 5, 6, 1,  60, 1), -- CSE-412 (MB)
(51, 41, 5, 6, 8,  60, 1), -- CCE-411 (MAM)
(52, 42, 5, 6, 1,  60, 1), -- CCE-413 (MB)
(53, 43, 5, 6, 2,  60, 1), -- CCE-415 (MSZ)
(54, 44, 5, 6, 2,  45, 1), -- CCE-416 (MSZ)
(55, 45, 5, 6, 3,  60, 1), -- CCE-417 (SM)
(56, 46, 5, 6, 8,  60, 1), -- CIT-411 (MAM)
(57, 47, 5, 6, 8,  45, 1); -- CIT-412 (MAM)
SET IDENTITY_INSERT CourseOfferings OFF;
PRINT '✓ Inserted 57 Course Offerings across 5 Semesters.';
GO

-- ============================================================================
-- 9. COURSE ENROLLMENTS
-- Enroll all 62 students in their section's course offerings (BR-10)
-- Section A students (Students 1 to 31) -> Offerings 1 to 10
-- Section B students (Students 32 to 62) -> Offerings 11 to 20
-- ============================================================================
INSERT INTO CourseEnrollments (StudentId, OfferingId, Status)
SELECT s.StudentId, co.OfferingId, 'Enrolled'
FROM Students s
CROSS JOIN CourseOfferings co
WHERE (s.SectionId = 1 AND co.OfferingId BETWEEN 1 AND 10)
   OR (s.SectionId = 2 AND co.OfferingId BETWEEN 11 AND 20);

PRINT '✓ Enrolled all 62 students into active 4th-semester course offerings.';
GO

-- ============================================================================
-- 10. CLASS SCHEDULES (127 Authoritative Routine Blocks across 5 Semesters)
-- Preserving day, slot, offering, room, teacher, co-teacher, group, source labels, and effective dates.
-- ============================================================================
SET IDENTITY_INSERT ClassSchedules ON;
INSERT INTO ClassSchedules (
    ScheduleId, DayOfWeek, DayName, SlotNumber, OfferingId, RoomId,
    TeacherId, SecondaryTeacherId, ClassGroup, SourceRoomLabel,
    SourceTeacherAbbreviation, EffectiveFrom, IsVerified, Notes
) VALUES
(1, 1, 'Sunday', 1, 1, 11, 1, 11, NULL, 'PME Lab', 'MB/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(2, 1, 'Sunday', 2, 1, 11, 1, 11, NULL, 'PME Lab', 'MB/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(3, 1, 'Sunday', 3, 3, 11, 2, 1, NULL, 'PME Lab', 'MSZ/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(4, 1, 'Sunday', 4, 3, 11, 2, 1, NULL, 'PME Lab', 'MSZ/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(5, 1, 'Sunday', 5, 2, 11, 1, 11, 'Group A', 'PME Lab', 'MB/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(6, 1, 'Sunday', 6, 2, 11, 1, 11, 'Group B', 'PME Lab', 'MB/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(7, 1, 'Sunday', 7, 2, 11, 1, 11, 'Group C', 'PME Lab', 'MB/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(8, 1, 'Sunday', 2, 56, 2, 8, 13, NULL, 'CR-302', 'MAM/FSM', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(9, 1, 'Sunday', 5, 53, 2, 2, 1, NULL, 'CR-302', 'MSZ/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(10, 1, 'Sunday', 2, 27, 12, 26, 22, 'Group A', 'LIBRARY 1st floor', 'AAJ/NR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(11, 1, 'Sunday', 3, 27, 12, 26, 22, 'Group B', 'LIBRARY 1st floor', 'AAJ/NR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(12, 1, 'Sunday', 4, 27, 12, 26, 22, 'Group C', 'LIBRARY 1st floor', 'AAJ/NR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(13, 1, 'Sunday', 5, 25, 12, 15, 11, NULL, 'LIBRARY 1st floor', 'MBH/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(14, 1, 'Sunday', 1, 42, 13, 8, 13, NULL, 'CR-303/501', 'MAM/FSM', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(15, 1, 'Sunday', 2, 44, 13, 21, 22, NULL, 'CR-303/501', 'SMI/NR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(16, 1, 'Sunday', 3, 40, 13, 11, 14, NULL, 'CR-303/501', 'MMR/MTS', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(17, 1, 'Sunday', 5, 43, 13, 8, 13, 'Group A', 'CR-303/501', 'MAM/FSM', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(18, 1, 'Sunday', 6, 43, 13, 8, 13, 'Group B', 'CR-303/501', 'MAM/FSM', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(19, 1, 'Sunday', 7, 43, 13, 8, 13, 'Group C', 'CR-303/501', 'MAM/FSM', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(20, 1, 'Sunday', 1, 38, 1, 2, 3, 'Group A', 'CR-301', 'MSZ/SM', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(21, 1, 'Sunday', 2, 38, 1, 2, 3, 'Group B', 'CR-301', 'MSZ/SM', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(22, 1, 'Sunday', 3, 38, 1, 2, 3, 'Group C', 'CR-301', 'MSZ/SM', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(23, 1, 'Sunday', 4, 31, 1, 18, 19, NULL, 'CR-301', 'DKH/ORC', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(24, 1, 'Sunday', 5, 33, 1, 15, 11, NULL, 'CR-301', 'MBH/MMR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(25, 2, 'Monday', 1, 6, 11, 15, 11, NULL, 'PME Lab', 'MBH/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(26, 2, 'Monday', 2, 5, 11, 27, 28, NULL, 'PME Lab', 'BDZ/ABK', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(27, 2, 'Monday', 3, 1, 11, 1, 11, NULL, 'PME Lab', 'MB/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(28, 2, 'Monday', 5, 4, 11, 2, 1, 'Group A', 'PME Lab', 'MSZ/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(29, 2, 'Monday', 6, 4, 11, 2, 1, 'Group B', 'PME Lab', 'MSZ/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(30, 2, 'Monday', 7, 4, 11, 2, 1, 'Group C', 'PME Lab', 'MSZ/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(31, 2, 'Monday', 1, 52, 2, 1, 2, NULL, 'CR-302', 'MB/MSZ', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(32, 2, 'Monday', 2, 52, 2, 1, 2, NULL, 'CR-302', 'MB/MSZ', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(33, 2, 'Monday', 3, 53, 2, 2, 1, NULL, 'CR-302', 'MSZ/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(34, 2, 'Monday', 4, 51, 2, 8, 1, NULL, 'CR-302', 'MAM/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(35, 2, 'Monday', 2, 22, 12, 18, 20, 'Group A', 'LIBRARY 1st floor', 'DKH/HT', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(36, 2, 'Monday', 3, 22, 12, 18, 20, 'Group B', 'LIBRARY 1st floor', 'DKH/HT', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(37, 2, 'Monday', 4, 22, 12, 18, 20, 'Group C', 'LIBRARY 1st floor', 'DKH/HT', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(38, 2, 'Monday', 5, 26, 12, 26, 22, NULL, 'LIBRARY 1st floor', 'AAJ/NR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(39, 2, 'Monday', 6, 21, 12, 18, 20, NULL, 'LIBRARY 1st floor', 'DKH/HT', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(40, 2, 'Monday', 7, 25, 12, 15, 11, NULL, 'LIBRARY 1st floor', 'MBH/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(41, 2, 'Monday', 1, 44, 13, 21, 22, NULL, 'CR-303/501', 'SMI/NR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(42, 2, 'Monday', 2, 42, 13, 8, 13, NULL, 'CR-303/501', 'MAM/FSM', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(43, 2, 'Monday', 4, 48, 13, 2, 1, NULL, 'CR-303/501', 'MSZ/MB', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(44, 2, 'Monday', 5, 41, 13, 11, 14, 'Group A', 'CR-303/501', 'MMR/MTS', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(45, 2, 'Monday', 6, 41, 13, 11, 14, 'Group B', 'CR-303/501', 'MMR/MTS', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(46, 2, 'Monday', 7, 41, 13, 11, 14, 'Group C', 'CR-303/501', 'MMR/MTS', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(47, 2, 'Monday', 2, 32, 1, 18, 19, 'Group A', 'CR-301', 'DKH/ORC', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(48, 2, 'Monday', 3, 32, 1, 18, 19, 'Group B', 'CR-301', 'DKH/ORC', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(49, 2, 'Monday', 4, 32, 1, 18, 19, 'Group C', 'CR-301', 'DKH/ORC', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(50, 2, 'Monday', 5, 35, 1, 25, 22, NULL, 'CR-301', 'AES/NR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(51, 2, 'Monday', 6, 33, 1, 15, 11, NULL, 'CR-301', 'MBH/MMR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(52, 3, 'Tuesday', 1, 5, 11, 27, 28, NULL, 'PME Lab', 'BDZ/ABK', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(53, 3, 'Tuesday', 2, 3, 11, 2, 1, NULL, 'PME Lab', 'MSZ/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(54, 3, 'Tuesday', 3, 8, 11, 14, 1, NULL, 'PME Lab', 'MTS/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(55, 3, 'Tuesday', 1, 52, 2, 1, 2, NULL, 'CR-302', 'MB/MSZ', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(56, 3, 'Tuesday', 4, 55, 2, 3, 1, NULL, 'CR-302', 'SM/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(57, 3, 'Tuesday', 1, 29, 12, 8, 11, 'Group A', 'LIBRARY 1st floor', 'MAM/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(58, 3, 'Tuesday', 2, 29, 12, 8, 11, 'Group B', 'LIBRARY 1st floor', 'MAM/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(59, 3, 'Tuesday', 3, 29, 12, 8, 11, 'Group C', 'LIBRARY 1st floor', 'MAM/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(60, 3, 'Tuesday', 4, 28, 12, 8, 11, NULL, 'LIBRARY 1st floor', 'MAM/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(61, 3, 'Tuesday', 6, 28, 12, 8, 11, NULL, 'LIBRARY 1st floor', 'MAM/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(62, 3, 'Tuesday', 7, 28, 12, 8, 11, NULL, 'LIBRARY 1st floor', 'MAM/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(63, 3, 'Tuesday', 1, 44, 13, 21, 22, NULL, 'CR-303/501', 'SMI/NR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(64, 3, 'Tuesday', 3, 46, 13, 2, 1, NULL, 'CR-303/501', 'MSZ/MB', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(65, 3, 'Tuesday', 4, 46, 13, 2, 1, NULL, 'CR-303/501', 'MSZ/MB', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(66, 3, 'Tuesday', 5, 45, 13, 21, 22, 'Group A', 'CR-303/501', 'SMI/NR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(67, 3, 'Tuesday', 6, 45, 13, 21, 22, 'Group B', 'CR-303/501', 'SMI/NR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(68, 3, 'Tuesday', 7, 45, 13, 21, 22, 'Group C', 'CR-303/501', 'SMI/NR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(69, 3, 'Tuesday', 1, 34, 1, 13, 7, NULL, 'CR-301', 'FSM/MJI', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(70, 3, 'Tuesday', 2, 33, 1, 15, 11, NULL, 'CR-301', 'MBH/MMR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(71, 4, 'Wednesday', 1, 8, 11, 14, 1, NULL, 'PME Lab', 'MTS/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(72, 4, 'Wednesday', 2, 8, 11, 14, 1, NULL, 'PME Lab', 'MTS/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(73, 4, 'Wednesday', 4, 6, 11, 15, 11, NULL, 'PME Lab', 'MBH/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(74, 4, 'Wednesday', 5, 9, 11, 14, 1, 'Group A', 'PME Lab', 'MTS/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(75, 4, 'Wednesday', 6, 9, 11, 14, 1, 'Group B', 'PME Lab', 'MTS/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(76, 4, 'Wednesday', 7, 9, 11, 14, 1, 'Group C', 'PME Lab', 'MTS/MB', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(77, 4, 'Wednesday', 1, 56, 2, 8, 13, NULL, 'CR-302', 'MAM/FSM', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(78, 4, 'Wednesday', 3, 53, 2, 2, 1, NULL, 'CR-302', 'MSZ/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(79, 4, 'Wednesday', 4, 56, 2, 8, 13, NULL, 'CR-302', 'MAM/FSM', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(80, 4, 'Wednesday', 5, 54, 2, 2, 1, 'Group A', 'CR-302', 'MSZ/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(81, 4, 'Wednesday', 6, 54, 2, 2, 1, 'Group B', 'CR-302', 'MSZ/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(82, 4, 'Wednesday', 7, 54, 2, 2, 1, 'Group C', 'CR-302', 'MSZ/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(83, 4, 'Wednesday', 1, 24, 12, 29, 30, 'Group A', 'LIBRARY 1st floor', 'DNI/MSI', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(84, 4, 'Wednesday', 2, 24, 12, 29, 30, 'Group B', 'LIBRARY 1st floor', 'DNI/MSI', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(85, 4, 'Wednesday', 3, 24, 12, 29, 30, 'Group C', 'LIBRARY 1st floor', 'DNI/MSI', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(86, 4, 'Wednesday', 5, 21, 12, 18, 20, NULL, 'LIBRARY 1st floor', 'DKH/HT', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(87, 4, 'Wednesday', 2, 46, 13, 2, 21, NULL, 'CR-303/501', 'MSZ/SMI', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(88, 4, 'Wednesday', 3, 46, 13, 2, 21, NULL, 'CR-303/501', 'MSZ/SMI', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(89, 4, 'Wednesday', 4, 40, 13, 11, 14, NULL, 'CR-303/501', 'MMR/MTS', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(90, 4, 'Wednesday', 5, 39, 13, 10, 11, 'Group A', 'CR-303/501', 'MAR/MMR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(91, 4, 'Wednesday', 6, 39, 13, 10, 11, 'Group B', 'CR-303/501', 'MAR/MMR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(92, 4, 'Wednesday', 7, 39, 13, 10, 11, 'Group C', 'CR-303/501', 'MAR/MMR', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(93, 4, 'Wednesday', 1, 31, 1, 18, 19, NULL, 'CR-301', 'DKH/ORC', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(94, 4, 'Wednesday', 2, 31, 1, 18, 19, NULL, 'CR-301', 'DKH/ORC', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(95, 4, 'Wednesday', 3, 34, 1, 13, 7, NULL, 'CR-301', 'FSM/MJI', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(96, 4, 'Wednesday', 4, 37, 1, 2, 3, NULL, 'CR-301', 'MSZ/SM', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(97, 4, 'Wednesday', 5, 35, 1, 25, 22, NULL, 'CR-301', 'AES/NR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(98, 5, 'Thursday', 1, 5, 11, 27, 28, NULL, 'PME Lab', 'BDZ/ABK', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(99, 5, 'Thursday', 2, 6, 11, 15, 11, NULL, 'PME Lab', 'MBH/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(100, 5, 'Thursday', 5, 7, 11, 10, 11, 'Group A', 'PME Lab', 'MAR/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(101, 5, 'Thursday', 6, 7, 11, 10, 11, 'Group B', 'PME Lab', 'MAR/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(102, 5, 'Thursday', 7, 7, 11, 10, 11, 'Group C', 'PME Lab', 'MAR/MMR', '2026-06-23', 1, 'PSTU CSE Class Routine - supplied image'),
(103, 5, 'Thursday', 1, 55, 2, 3, 1, NULL, 'CR-302', 'SM/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(104, 5, 'Thursday', 2, 55, 2, 3, 1, NULL, 'CR-302', 'SM/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(105, 5, 'Thursday', 3, 51, 2, 8, 1, NULL, 'CR-302', 'MAM/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(106, 5, 'Thursday', 4, 51, 2, 8, 1, NULL, 'CR-302', 'MAM/MB', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(107, 5, 'Thursday', 5, 57, 2, 8, 13, 'Group A', 'CR-302', 'MAM/FSM', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(108, 5, 'Thursday', 6, 57, 2, 8, 13, 'Group B', 'CR-302', 'MAM/FSM', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(109, 5, 'Thursday', 7, 57, 2, 8, 13, 'Group C', 'CR-302', 'MAM/FSM', '2026-07-18', 1, 'PSTU CSE Class Routine - supplied image'),
(110, 5, 'Thursday', 1, 30, 12, 2, 1, 'Group A', 'LIBRARY 1st floor', 'MSZ/MB', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(111, 5, 'Thursday', 2, 30, 12, 2, 1, 'Group B', 'LIBRARY 1st floor', 'MSZ/MB', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(112, 5, 'Thursday', 3, 30, 12, 2, 1, 'Group C', 'LIBRARY 1st floor', 'MSZ/MB', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(113, 5, 'Thursday', 5, 26, 12, 26, 22, NULL, 'LIBRARY 1st floor', 'AAJ/NR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(114, 5, 'Thursday', 6, 23, 12, 26, 31, NULL, 'LIBRARY 1st floor', 'AAJ/PEA [UNRESOLVED EXTERNAL ABBREVIATION]', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(115, 5, 'Thursday', 7, 25, 12, 15, 11, NULL, 'LIBRARY 1st floor', 'MBH/MMR', '2026-03-10', 1, 'PSTU CSE Class Routine - supplied image'),
(116, 5, 'Thursday', 2, 42, 13, 8, 13, NULL, 'CR-303/501', 'MAM/FSM', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(117, 5, 'Thursday', 3, 46, 13, 2, 21, NULL, 'CR-303/501', 'MSZ/SMI', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(118, 5, 'Thursday', 4, 40, 13, 11, 14, NULL, 'CR-303/501', 'MMR/MTS', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(119, 5, 'Thursday', 5, 47, 13, 2, 21, 'Group A', 'CR-303/501', 'MSZ/SMI', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(120, 5, 'Thursday', 6, 47, 13, 2, 21, 'Group B', 'CR-303/501', 'MSZ/SMI', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(121, 5, 'Thursday', 7, 47, 13, 2, 21, 'Group C', 'CR-303/501', 'MSZ/SMI', '2026-08-10', 1, 'PSTU CSE Class Routine - supplied image'),
(122, 5, 'Thursday', 1, 36, 1, 25, 22, 'Group A', 'CR-301', 'AES/NR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(123, 5, 'Thursday', 2, 36, 1, 25, 22, 'Group B', 'CR-301', 'AES/NR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(124, 5, 'Thursday', 3, 36, 1, 25, 22, 'Group C', 'CR-301', 'AES/NR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(125, 5, 'Thursday', 4, 37, 1, 2, 3, NULL, 'CR-301', 'MSZ/SM', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(126, 5, 'Thursday', 5, 35, 1, 25, 22, NULL, 'CR-301', 'AES/NR', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image'),
(127, 5, 'Thursday', 6, 34, 1, 13, 7, NULL, 'CR-301', 'FSM/MJI', '2026-01-29', 1, 'PSTU CSE Class Routine - supplied image');
SET IDENTITY_INSERT ClassSchedules OFF;
PRINT '✓ Inserted 127 Authoritative Class Schedule blocks.';
GO

-- ============================================================================
-- 11. SYSTEM NOTICES & AUDIT LOGS
-- ============================================================================
SET IDENTITY_INSERT Notices ON;
INSERT INTO Notices (NoticeId, Title, Body, AudienceScope, DepartmentId, SemesterId, SectionId, AuthorUserId, AuthorRole, PublishedAt, IsActive) VALUES
(1, 'Welcome to Level-2, Semester-II (Session 2023-2024)', 
    'Welcome to the 4th semester academic coordination portal. All course spaces are now active. Class schedules and routine confirmation baseline are published.', 
    'Department', 1, 1, NULL, 1, 'admin', SYSUTCDATETIME(), 1),
(2, 'Section A Academic Coordination Notice', 
    'Dear Section A students, welcome to the 4th semester workspace. Please ensure your accounts are active and profile details verified.', 
    'Section', 1, 1, 1, 37, 'cr', SYSUTCDATETIME(), 1);
SET IDENTITY_INSERT Notices OFF;

SET IDENTITY_INSERT AuditLogs ON;
INSERT INTO AuditLogs (AuditLogId, ActorUserId, ActorName, ActorRole, Action, Category, EntityType, EntityId, Target, Details, Timestamp) VALUES
(1, 1, 'Tanvir', 'admin', 'INITIALIZE_DATASET', 'System', 'Database', 'CampusSyncDB', 'PSTU CSE Department', 'Database initialized with authoritative PSTU CSE Baseline Routine (5 Semesters, 47 Courses, 127 Routine Blocks, 31 Teachers, 13 Resources).', SYSUTCDATETIME()),
(2, 37, 'KAZI TANVIR AHAMED', 'cr', 'PUBLISH_NOTICE', 'Notice', 'Notice', '2', 'Section A', 'CR published welcome notice to Section A workspace.', SYSUTCDATETIME());
SET IDENTITY_INSERT AuditLogs OFF;
PRINT '✓ Inserted initial department notices and audit logs.';
GO

-- ============================================================================
-- 12. ASP.NET CORE IDENTITY INTEGRATION & ROLE MAPPINGS
-- ============================================================================
IF OBJECT_ID('dbo.AspNetRoles', 'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'ADMINISTRATOR')
        INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('Administrator', 'ADMINISTRATOR', CONVERT(NVARCHAR(36), NEWID()));

    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'TEACHER')
        INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('Teacher', 'TEACHER', CONVERT(NVARCHAR(36), NEWID()));

    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'STUDENT')
        INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('Student', 'STUDENT', CONVERT(NVARCHAR(36), NEWID()));

    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles WHERE NormalizedName = 'CLASSREPRESENTATIVE')
        INSERT INTO dbo.AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('ClassRepresentative', 'CLASSREPRESENTATIVE', CONVERT(NVARCHAR(36), NEWID()));

    DECLARE @AdminRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'ADMINISTRATOR');
    DECLARE @TeacherRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'TEACHER');
    DECLARE @StudentRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'STUDENT');
    DECLARE @CRRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'CLASSREPRESENTATIVE');

    -- Map Administrator (UserId 1)
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (1, @AdminRoleId);

    -- Map CSE Teachers (UserIds 2 to 27) & External Instructors (UserIds 90 to 94)
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
    SELECT u.UserId, @TeacherRoleId
    FROM dbo.Users u
    WHERE (u.UserId BETWEEN 2 AND 27) OR (u.UserId BETWEEN 90 AND 94);

    -- Map Students (UserIds 28 to 89)
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
    SELECT u.UserId, @StudentRoleId
    FROM dbo.Users u
    WHERE u.UserId BETWEEN 28 AND 89;

    -- Map Class Representatives (UserId 37 and 59)
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (37, @CRRoleId);
    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (59, @CRRoleId);

    PRINT '✓ Mapped Identity roles for all 94 users.';
END;
GO

PRINT '============================================================================';
PRINT 'PSTU CSE BASELINE MULTI-SEMESTER ROUTINE SEEDING COMPLETED SUCCESSFULLY.';
PRINT '============================================================================';
GO

-- <<< END OF 06_seed_data.sql <<<
