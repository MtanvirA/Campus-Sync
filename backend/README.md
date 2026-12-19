# Campus Sync — ASP.NET Core Backend
**Phase 3E: Course Workspace, Resources, Notices, Assignments & Notifications**  
**Department of Computer Science and Engineering, Patuakhali Science and Technology University (PSTU)**

---

## 1. Overview & System Status
The Campus Sync backend is built on **ASP.NET Core MVC (.NET 10.0 LTS — modernized from the CIT-222 proposal's .NET 8 target after .NET 8 reached end of support in November 2026, preserving the ASP.NET Core MVC + EF Core + SQL Server architecture)** and connects directly to the normalized, 3NF Microsoft SQL Server database (`CampusSyncDB`). 

Phase 3E implements the authoritative backend academic coordination engine:
- **Course Workspace**: Role-specific, IDOR-safe course aggregation for students, teachers, CRs, and administrators.
- **Course Access Service (`ICourseAccessService`)**: Centralized authorization enforcing BR-09, ensuring students and faculty can only view academic data for offerings and courses they are legitimately enrolled in or assigned to teach.
- **Resource Management (`IResourceService`)**: Upload, view, and lifecycle management for course materials, strictly enforcing BR-12 (only uploading teacher or Administrator can delete or replace).
- **Notice Board (`INoticeService`)**: Departmental, semester, and section notice broadcasting, strictly enforcing BR-08 (Class Representatives can only post for the section they represent).
- **Assignment & Submission Engine (`IAssignmentService`, `IAssignmentSubmissionService`)**: Server-side deadline evaluation, student submission tracking, and extension granting enforcing BR-11 (late submissions rejected unless approved by teacher/admin).
- **Notifications & Audit Trails**: Real-time multi-user in-app notification dispatch (`dbo.Notifications`) and tamper-evident audit logging (`dbo.AuditLogs`) for all workspace actions.

---

## 2. Architecture & Service Layer Pattern

```
[CourseController]              ───►  ICourseWorkspaceService       ───►  CampusSyncDbContext (EF Core)
[ResourceController]            ───►  IResourceService              ───►  SQL Server (CampusSyncDB)
[NoticeController]              ───►  INoticeService
[AssignmentController]          ───►  IAssignmentService
[AssignmentSubmissionController]───►  IAssignmentSubmissionService
[NotificationController]        ───►  ICourseAccessService
[ScheduleController]            ───►  INotificationService
[ReservationController]         ───►  IAuditService
                                      ICurrentUserService
```

### 2.1 Domain Services
1. **`CourseAccessService` (`ICourseAccessService`)**:
   - Centralizes role-based entity ownership and membership checks.
   - Evaluates active student enrollments (`dbo.CourseEnrollments`), teacher assignments (`dbo.CourseOfferings`), and CR section representation (`dbo.Sections.ClassRepresentativeUserId`).
2. **`CourseWorkspaceService` (`ICourseWorkspaceService`)**:
   - Aggregates course metadata, active resources, filtered notices, and assignments into a unified `CourseWorkspaceViewModel`.
   - Protects against IDOR: Student A cannot inspect details of Student B's courses.
3. **`ResourceService` (`IResourceService`)**:
   - Manages educational file metadata and storage paths.
   - Enforces **BR-12**: Only the uploading teacher or an administrator can update or delete a resource.
   - Dispatches notifications to all students enrolled in the offering upon upload.
4. **`NoticeService` (`INoticeService`)**:
   - Manages notices across `All`, `Department`, `Semester`, and `Section` audience scopes.
   - Enforces **BR-08**: A Class Representative can only publish notices with `Section` scope for their represented section.
   - Enforces **BR-09**: Students only see notices relevant to their section, semester, department, or campus-wide.
5. **`AssignmentService` (`IAssignmentService`)**:
   - Assignment creation with future deadline validation and positive marks constraint.
   - Extension engine: Only assigned teacher or administrator can grant extensions; students cannot grant extensions to themselves.
6. **`AssignmentSubmissionService` (`IAssignmentSubmissionService`)**:
   - Enforces **BR-11**: Deadline evaluation strictly based on UTC timestamps. Rejects submissions past deadline unless an approved extension exists (`submissionTime <= ExtendedDeadline`).
   - IDOR-safe: Students can only view their own submissions; faculty can view all submissions for their offering.
7. **`NotificationService` (`INotificationService`)**:
   - In-app notification creation with user isolation (User A cannot view or mark User B's notifications as read).

---

## 3. Security & IDOR Defense

All workspace controllers use ASP.NET Core authentication and role-based policies:
- Identity claims extraction via `ICurrentUserService.UserId` guarantees the authenticated user identity is used.
- Browser-supplied IDs (`teacherId`, `studentId`, `sectionId`) are NEVER trusted as proof of authorization.
- 10 explicit IDOR and permission test scenarios are tested and validated in the test suite.

---

## 4. API & Controller Endpoints

All endpoints require authentication and return clean JSON payloads:

### 4.1 Course Workspace Controller (`/Course/*`)
- `GET /Course/MyCourses` — Retrieves the authenticated user's enrolled/assigned course offerings.
- `GET /Course/Workspace?offeringId=X` — Returns full course workspace (resources, notices, assignments) if authorized.
- `GET /Course/Details?id=X` — Returns course workspace by Course ID after verifying enrollment.

### 4.2 Resource Controller (`/Resource/*`)
- `GET /Resource/CourseResources?offeringId=X` — Lists resources for a course offering.
- `GET /Resource/Details?id=X` — Retrieves details of a specific resource.
- `POST /Resource/Create` — Uploads a new resource (Teacher/Admin only).
- `POST /Resource/Update` — Updates a resource (Uploading teacher or Admin only, BR-12).
- `POST /Resource/Delete` — Deletes a resource (Uploading teacher or Admin only, BR-12).

### 4.3 Notice Controller (`/Notice/*`)
- `GET /Notice/VisibleNotices?scope=X` — Returns notices visible to the logged-in user.
- `GET /Notice/Details?id=X` — Retrieves a notice by ID if visible.
- `POST /Notice/Create` — Publishes a notice (Teacher/Admin/CR; CR restricted to represented section, BR-08).
- `POST /Notice/Deactivate` — Deactivates a notice (Author or Admin only).

### 4.4 Assignment Controller (`/Assignment/*`)
- `GET /Assignment/CourseAssignments?offeringId=X` — Lists assignments for an offering.
- `GET /Assignment/Details?id=X` — Retrieves assignment details and student's personal submission status.
- `POST /Assignment/Create` — Creates an assignment (Teacher/Admin only).
- `POST /Assignment/GrantExtension` — Grants a submission deadline extension (Teacher/Admin only, BR-11).

### 4.5 Assignment Submission Controller (`/AssignmentSubmission/*`)
- `POST /AssignmentSubmission/Submit` — Submits or re-submits an assignment (Student/CR only, BR-11 deadline checks).
- `GET /AssignmentSubmission/MySubmission?assignmentId=X` — Retrieves the student's own submission.
- `GET /AssignmentSubmission/AllSubmissions?assignmentId=X` — Retrieves all submissions for grading (Teacher/Admin only).

### 4.6 Notification Controller (`/Notification/*`)
- `GET /Notification/List?limit=20` — Retrieves notifications for the logged-in user.
- `GET /Notification/UnreadCount` — Returns unread notification count.
- `POST /Notification/MarkAsRead` — Marks a notification as read (user-isolated).
- `POST /Notification/MarkAllAsRead` — Marks all notifications for user as read.

---

## 5. How to Run & Test

### 5.1 Build the Solution
```bash
cd backend/CampusSync.Web
dotnet build
```

### 5.2 Run All Automated Tests
```bash
cd backend/CampusSync.Tests
dotnet test
```
*Current test suite: **83 passing tests** covering:*
- *DbContext mapping, connection, and seed data verification*
- *ASP.NET Core Identity authentication, password hashes, and canonical roles*
- *Role authorization boundaries, anonymous redirects, and 403 Forbidden enforcement*
- *Current user and profile mapping (TeacherId, StudentId, CR SectionId)*
- *18 Academic Management CRUD tests (Phase 3C)*
- *18 Dynamic Scheduling, Release, Conflict, and FCFS Concurrency tests (Phase 3D)*
- *24 Course Workspace, Resource (BR-12), Notice (BR-08), Assignment/Extension (BR-11), Notification, and IDOR Security tests (Phase 3E)*

### 5.3 Run the Web Application
```bash
cd backend/CampusSync.Web
dotnet run
```
Default URL: `http://localhost:5000`

---

## 6. Business Rule Traceability
See [BUSINESS_RULE_TRACEABILITY.md](../docs/architecture/BUSINESS_RULE_TRACEABILITY.md) and [FUNCTIONAL_SPRINT_FINAL_REPORT.md](../docs/reports/FUNCTIONAL_SPRINT_FINAL_REPORT.md) for compliance mappings and verification results on BR-01 through BR-15.
