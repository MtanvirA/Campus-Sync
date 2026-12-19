-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE UPGRADE
-- Script 12: Course Discussion Forum (Threads, Replies, and Moderation)
-- Target: Microsoft SQL Server / EF Core Compatibility
-- ============================================================================

USE CampusSyncDB;
GO

-- 1. Table: CourseDiscussions
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CourseDiscussions')
BEGIN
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
END
GO

-- 2. Foreign Keys
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseDiscussions_Offering')
BEGIN
    ALTER TABLE CourseDiscussions
    ADD CONSTRAINT FK_CourseDiscussions_Offering FOREIGN KEY (OfferingId)
        REFERENCES CourseOfferings(OfferingId)
        ON DELETE CASCADE;
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseDiscussions_Parent')
BEGIN
    ALTER TABLE CourseDiscussions
    ADD CONSTRAINT FK_CourseDiscussions_Parent FOREIGN KEY (ParentDiscussionId)
        REFERENCES CourseDiscussions(DiscussionId)
        ON DELETE NO ACTION;
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseDiscussions_AuthorUser')
BEGIN
    ALTER TABLE CourseDiscussions
    ADD CONSTRAINT FK_CourseDiscussions_AuthorUser FOREIGN KEY (AuthorUserId)
        REFERENCES Users(UserId);
END
GO

IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseDiscussions_HiddenByUser')
BEGIN
    ALTER TABLE CourseDiscussions
    ADD CONSTRAINT FK_CourseDiscussions_HiddenByUser FOREIGN KEY (HiddenByUserId)
        REFERENCES Users(UserId);
END
GO

-- 3. Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CourseDiscussions_OfferingId_ParentDiscussionId' AND object_id = OBJECT_ID('CourseDiscussions'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_CourseDiscussions_OfferingId_ParentDiscussionId
    ON CourseDiscussions (OfferingId, ParentDiscussionId, CreatedAt)
    INCLUDE (AuthorUserId, AuthorRole, Title, IsHidden);
END
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CourseDiscussions_AuthorUserId' AND object_id = OBJECT_ID('CourseDiscussions'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_CourseDiscussions_AuthorUserId
    ON CourseDiscussions (AuthorUserId, CreatedAt DESC);
END
GO

PRINT '✓ CourseDiscussions table, constraints, and indexes created successfully.';
GO
