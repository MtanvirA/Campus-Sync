-- ============================================================================
-- CAMPUS SYNC — MASTER DATABASE RESET SCRIPT
-- WARNING: This script drops and completely recreates 'CampusSyncDB'.
-- TARGET: ONLY 'CampusSyncDB' ON MICROSOFT SQL SERVER
-- ============================================================================

USE master;
GO

SET NOCOUNT ON;
PRINT '============================================================================';
PRINT 'CAMPUS SYNC — INITIATING CLEAN DATABASE RESET FOR CampusSyncDB';
PRINT '============================================================================';

-- Ensure single-user mode to sever existing connections, then drop dedicated database
IF EXISTS (SELECT 1 FROM sys.databases WHERE name = N'CampusSyncDB')
BEGIN
    PRINT 'Terminating existing connections to CampusSyncDB...';
    ALTER DATABASE CampusSyncDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    PRINT 'Dropping database CampusSyncDB...';
    DROP DATABASE CampusSyncDB;
END;
GO

PRINT 'Creating database CampusSyncDB with Snapshot Isolation...';
CREATE DATABASE CampusSyncDB
COLLATE Latin1_General_100_CI_AS_SC_UTF8;
GO

ALTER DATABASE CampusSyncDB SET ALLOW_SNAPSHOT_ISOLATION ON;
ALTER DATABASE CampusSyncDB SET READ_COMMITTED_SNAPSHOT ON;
GO

PRINT '✓ Database CampusSyncDB recreated successfully.';
PRINT 'Next step: Execute scripts 02 through 06 to rebuild tables, constraints, indexes, views, and seed data.';
PRINT 'Convenience pipeline command:';
PRINT '  sqlcmd -S . -E -C -i database\02_create_tables.sql';
PRINT '  sqlcmd -S . -E -C -i database\03_create_constraints.sql';
PRINT '  sqlcmd -S . -E -C -i database\04_create_indexes.sql';
PRINT '  sqlcmd -S . -E -C -i database\05_create_views.sql';
PRINT '  sqlcmd -S . -E -C -i database\06_seed_data.sql';
PRINT '  sqlcmd -S . -E -C -i database\07_test_queries.sql';
PRINT '  sqlcmd -S . -E -C -i database\08_business_rule_tests.sql';
PRINT '  sqlcmd -S . -E -C -i database\09_integrity_checks.sql';
PRINT '============================================================================';
GO
