# Campus Sync — Viva Technical Reference & Architectural Justifications

**Document Purpose:** Architectural and technical defensibility reference for academic examiners and technical reviewers during defense.

---

## 1. Database Architecture & Design Decisions

### Why Microsoft SQL Server?
- **Enterprise ACID Compliance**: Strict transaction isolation guarantees that reservation bookings and status releases never suffer from dirty reads or phantom writes.
- **Relational Integrity**: Built-in declarative foreign keys, check constraints, and unique compound indexes enforce business constraints directly at the storage engine level.
- **Production Alignment**: Native integration with .NET 10, Microsoft Azure SQL Database, and Windows authentication.

### Why a Normalized Schema (3NF)?
- Prevents data anomalies: Faculty, student, room, and course metadata exist in single authoritative tables without redundancy.
- Modifications to course details or teacher designations immediately reflect across all associated schedules and offerings.

### Key Relationships & Foreign Keys
- `ClassSchedules` -> `CourseOfferings` (`OfferingId`), `Rooms` (`RoomId`), `Teachers` (`TeacherId`).
- `CourseOfferings` -> `Courses` (`CourseId`), `Semesters` (`SemesterId`), `Sections` (`SectionId`), `Teachers` (`PrimaryTeacherId`).
- `SlotReservations` -> `ClassSchedules` (`OriginalScheduleId`), `Teachers` (`ReservingTeacherId`), `Rooms` (`RoomId`).
- `AuditLogs` -> `Users` (`ActorId`, nullable for system automated actions).

### Critical Constraints & Indexes
- **Compound Unique Constraints**: `UQ_Schedule_Room_Slot_Day` prevents multiple classes in the same room at the same time.
- **Check Constraints**: `CK_SlotNumber` (1 to 8), `CK_ConfirmationStatus` (`Pending`, `Confirmed`, `Declined`, `AutoReleased`).
- **Filtered Performance Indexes**: Index on `ClassConfirmations(ScheduleId, ClassDate)` and `SlotReservations(ClassDate, SlotNumber, RoomId)` for sub-millisecond conflict checks.

---

## 2. Backend Architecture

### Why ASP.NET Core MVC & Web API?
- **Unified Architecture**: Serves both semantic web views and structured JSON REST APIs from a single high-performance pipeline.
- **Dependency Injection**: First-class inversion of control enables decoupled, testable services (`IReservationService`, `IConflictDetectionService`, `IScheduleConfirmationService`).
- **High Throughput**: Kestrel web server is ranked among the fastest web application runtimes in industry benchmarks.

### Why Entity Framework Core 10?
- **Type-Safe Queries**: LINQ prevents SQL injection vulnerabilities by design through parameterization.
- **Change Tracking**: Efficient change detection and atomic unit-of-work commits via `SaveChangesAsync()`.
- **Async Execution**: Non-blocking I/O operations (`ToListAsync()`, `FirstOrDefaultAsync()`) maximize server scalability.

### Service Layer Organization
- `ScheduleConfirmationService`: Encapsulates 9:00 PM cutoff checks and teacher confirmation/decline logic.
- `ReservationService`: Orchestrates atomic booking transactions and released slot availability.
- `ConflictDetectionService`: Enforces mathematical slot intersection models for faculty and rooms.
- `CampusCalendarService`: Resolves next teaching day schedules taking university holidays and weekends into account.
- `AuditService`: Centralized write-only audit logger capturing actor context and timestamp.

### Identity & Role-Based Authorization
- Implements `Microsoft.AspNetCore.Identity` with PBKDF2 password hashing (100,000 iterations).
- Roles: `Administrator`, `Teacher`, `Student`, `ClassRepresentative`.
- Enforced declaratively via `[Authorize(Roles = "...")]` attributes on controller actions and checked inside domain services.

---

## 3. Academic Scheduling & Cutoff Engine

### The 9:00 PM Confirmation Cutoff (BR-01 & BR-02)
- Teachers are given until 21:00 BST to confirm their classes for the next teaching day.
- A background worker (`ScheduleCutoffBackgroundService`) triggers at the deadline, executing an atomic batch update:
  ```csharp
  // Transition all remaining Pending confirmations to AutoReleased
  confirmation.ConfirmationStatus = "AutoReleased";
  ```
- Frees underutilized lecture halls and labs for immediate reservation.

### First-Come, First-Served Reservation (BR-03 & BR-04)
- When a class is declined or auto-released, its room and time slot enter the released slot inventory.
- Any authenticated faculty member can claim the slot for a makeup lecture or review session.

### Conflict Detection Algorithms (BR-05 & BR-06)
- **Teacher Double-Booking Prevention**: Checks if the requesting teacher is already committed to another confirmed lecture or reservation on that date during the specified time slot.
- **Room Occupancy Clash Prevention**: Checks if the requested physical room is already booked by another offering or approved reservation.
- **Back-to-Back vs Overlapping**: Discrete time slots (e.g. Slot 2 [10:00–11:00] vs Slot 3 [11:00–12:00]) are strictly permitted as adjacent, whereas partial overlaps within a slot are rejected.

---

## 4. Frontend Architecture

### Why Vanilla HTML5, CSS & JavaScript?
- **Zero Build Toolchain Fragility**: Eliminates heavy npm/node dependencies, Webpack complexity, and security vulnerabilities from transient packages.
- **Instantaneous Page Loads**: Sub-100ms first contentful paint (FCP) and tiny network payloads.
- **Long-Term Maintainability**: Adheres to standard W3C and ECMAScript specifications without framework deprecation churn.

### Centralized API Client (`api-client.js`)
- Standardized `fetch` wrapper handling base URLs, JSON serialization, automatic Anti-Forgery CSRF header attachment (`X-CSRF-TOKEN`), and centralized HTTP 401/403/500 error routing.

### Backend as the Single Source of Truth
- The frontend maintains **zero authoritative state**. All tables, badges, and counters refresh from actual server responses. Client-side mock states are completely bypassed in production.

---

## 5. Security & Attack Surface Hardening

### Authentication & Session Security
- Authenticated via secure, HttpOnly, SameSite=Lax session cookies.
- Prevents Cross-Site Scripting (XSS) from reading session credentials.

### Anti-Forgery Protection (CSRF)
- ASP.NET Core Antiforgery middleware issues tokens validated on all state-modifying requests (POST, PUT, DELETE).

### Insecure Direct Object Reference (IDOR) Hardening
- Every entity mutation validates that the authenticated `ClaimsPrincipal` possesses rightful ownership or administrative privileges.
  - Teachers cannot confirm or decline another teacher's class.
  - Class Representatives cannot publish notices for other sections.
  - Students cannot delete or modify other students' assignment submissions.

### Server-Side Input Validation
- All inputs are validated via Data Annotations and custom service checks before EF Core execution. Malformed or out-of-range dates/times return structured HTTP 400 Bad Request responses.

---

## 6. System Reliability & Cross-Role Synchronization

### Notification Dispatch (BR-10)
- Domain actions emit real-time notifications saved to the database.
- Enrolled students receive notifications immediately when their class is confirmed, cancelled, or when a new notice is published.

### Comprehensive Audit Trail (BR-15)
- All significant mutations write immutable records to `AuditLogs`.
- Tracks `ActorId`, `Action`, `EntityName`, `EntityId`, `Timestamp`, and serialized operational details.
- System-initiated automated actions (e.g. 9:00 PM cutoff releases) record `ActorId = NULL` with system identifier remarks.
