-- ============================================================================
-- CAMPUS SYNC — MICROSOFT SQL SERVER DATABASE INITIALIZATION
-- Script 01: Database Creation & Configuration
-- Target: Microsoft SQL Server 2019 / 2022 / 2025
-- Author: Campus Sync Development Team
-- Department: Computer Science & Engineering, PSTU
-- ============================================================================

USE master;
GO

-- Safe, Non-Destructive Database Creation
-- If CampusSyncDB already exists, do NOT drop or overwrite it.
IF DB_ID('CampusSyncDB') IS NOT NULL
BEGIN
    PRINT '⚠ Database [CampusSyncDB] already exists. Skipping creation to prevent data loss.';
    PRINT '  If you intentionally wish to completely drop and recreate the database, execute:';
    PRINT '    sqlcmd -S localhost -E -C -i "database/RESET_DATABASE.sql"';
END
ELSE
BEGIN
    PRINT 'Creating database [CampusSyncDB] with UTF-8 collation...';
    CREATE DATABASE CampusSyncDB
    COLLATE Latin1_General_100_CI_AS_SC_UTF8;

    -- Enable Snapshot Isolation to support non-blocking reads and high-concurrency FCFS transactions
    ALTER DATABASE CampusSyncDB SET ALLOW_SNAPSHOT_ISOLATION ON;
    ALTER DATABASE CampusSyncDB SET READ_COMMITTED_SNAPSHOT ON;

    PRINT '✓ Database [CampusSyncDB] created and configured successfully with Snapshot Isolation.';
END
GO

