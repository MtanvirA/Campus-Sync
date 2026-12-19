-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 10: ASP.NET Core Identity Schema & Role Integration
-- Target: Microsoft SQL Server (CampusSyncDB)
-- Coexists safely with 3NF Academic Schema (Zero Data Loss)
-- ============================================================================

USE CampusSyncDB;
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

-- 6. MAP EXISTING SEED USERS TO CANONICAL IDENTITY ROLES (IDEMPOTENT, ROLE-COLUMN DRIVEN)
DECLARE @AdminRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'ADMINISTRATOR');
DECLARE @TeacherRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'TEACHER');
DECLARE @StudentRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'STUDENT');
DECLARE @CRRoleId INT = (SELECT Id FROM dbo.AspNetRoles WHERE NormalizedName = 'CLASSREPRESENTATIVE');

-- Administrator
INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
SELECT u.UserId, @AdminRoleId
FROM dbo.Users u
WHERE LOWER(u.Role) IN ('admin', 'administrator')
  AND @AdminRoleId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles ur WHERE ur.UserId = u.UserId AND ur.RoleId = @AdminRoleId);

-- Teacher
INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
SELECT u.UserId, @TeacherRoleId
FROM dbo.Users u
WHERE LOWER(u.Role) = 'teacher'
  AND @TeacherRoleId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles ur WHERE ur.UserId = u.UserId AND ur.RoleId = @TeacherRoleId);

-- Student (and baseline Student role for Class Representatives)
INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
SELECT u.UserId, @StudentRoleId
FROM dbo.Users u
WHERE LOWER(u.Role) IN ('student', 'cr', 'classrepresentative')
  AND @StudentRoleId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles ur WHERE ur.UserId = u.UserId AND ur.RoleId = @StudentRoleId);

-- Class Representative
INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
SELECT u.UserId, @CRRoleId
FROM dbo.Users u
WHERE LOWER(u.Role) IN ('cr', 'classrepresentative')
  AND @CRRoleId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles ur WHERE ur.UserId = u.UserId AND ur.RoleId = @CRRoleId);

PRINT '✓ Mapped existing seed users to canonical Identity roles.';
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
