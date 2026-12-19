# Campus Sync — Comprehensive Role & Relationship Authorization Matrix

This document defines both the high-level **Role-Based Access Control (RBAC)** policies and the granular **Resource-Based Relationship Checks (IDOR Prevention)** enforced across all controller endpoints and backend service layers.

---

## 1. Role-Level Authorization Matrix

| Feature / Endpoint Group | Administrator | Teacher | Student | Class Representative (CR) |
|---|:---:|:---:|:---:|:---:|
| **Admin Dashboard & System KPIs** (`/Admin/*`) | ✅ Full Access | ❌ Forbidden | ❌ Forbidden | ❌ Forbidden |
| **System Reports & Analytical Metrics** (`/Admin/Report*`) | ✅ Full Access | ❌ Forbidden | ❌ Forbidden | ❌ Forbidden |
| **Audit Log Viewing & Retention Purge** (`/Admin/AuditLogs*`) | ✅ Full Access | ❌ Forbidden | ❌ Forbidden | ❌ Forbidden |
| **Academic Entity CRUD** (Depts, Semesters, Courses, Rooms) | ✅ Full Access | ❌ Forbidden | ❌ Forbidden | ❌ Forbidden |
| **Section & Enrollment Management** | ✅ Full Access | ❌ Forbidden | ❌ Forbidden | ❌ Forbidden |
| **Teacher Assignments to Offerings** | ✅ Full Access | ❌ Forbidden | ❌ Forbidden | ❌ Forbidden |
| **Teacher Dashboard** (`/Teacher/Dashboard*`) | ❌ Forbidden | ✅ Full Access | ❌ Forbidden | ❌ Forbidden |
| **Schedule Viewing (Own Schedule)** | ✅ All Schedules | ✅ Own Schedule | ✅ Enrolled Only | ✅ Enrolled & Section |
| **Class Dynamic Confirmation / Decline** (`/Teacher/Confirm*`) | ❌ Forbidden | ✅ Own Assigned Classes Only | ❌ Forbidden | ❌ Forbidden |
| **Released Slot Browsing & Reservation** (`/Teacher/Reservations*`) | ❌ Forbidden | ✅ Active Teachers Only | ❌ Forbidden | ❌ Forbidden |
| **Student Dashboard** (`/Student/Dashboard*`) | ❌ Forbidden | ❌ Forbidden | ✅ Full Access | ✅ Full Access |
| **CR Dashboard** (`/CR/Dashboard*`) | ❌ Forbidden | ❌ Forbidden | ❌ Forbidden | ✅ Full Access |
| **Course Workspace Overview** (`/CourseWorkspace/{id}`) | ✅ Full Access | ✅ Assigned Teacher | ✅ Enrolled Student | ✅ Enrolled CR |
| **Course Resources — Upload & Delete** (`/Resource/Upload`) | ✅ Full Access | ✅ Assigned Teacher Only | ❌ Forbidden | ❌ Forbidden |
| **Course Resources — Download / View** (`/Resource/Download`) | ✅ Full Access | ✅ Assigned Teacher | ✅ Enrolled Student | ✅ Enrolled Student |
| **Notices — Publish Academic Notice** (`/Notice/Create`) | ✅ Full Access | ✅ Course Offerings | ❌ Forbidden | ✅ Own Section Only (BR-08) |
| **Notices — Delete Notice** (`/Notice/Delete`) | ✅ Full Access | ✅ Own Published Only | ❌ Forbidden | ✅ Own Published Only |
| **Assignments — Create & Edit** (`/Assignment/Create`) | ✅ Full Access | ✅ Assigned Teacher Only | ❌ Forbidden | ❌ Forbidden |
| **Assignments — Student Submission** (`/Assignment/Submit`) | ❌ Forbidden | ❌ Forbidden | ✅ Enrolled Student | ✅ Enrolled Student |
| **Assignment Extensions — Grant Extension** (`/Extension/Grant`) | ✅ Full Access | ✅ Assigned Teacher Only | ❌ Forbidden | ❌ Forbidden |
| **Notifications — Fetch & Mark As Read** (`/Notification/*`) | ✅ Own Notifs | ✅ Own Notifs | ✅ Own Notifs | ✅ Own Notifs |

---

## 2. Resource-Based Relationship Checks (Defense-in-Depth)

A user having a specific role is **never** sufficient on its own. The backend strictly resolves identity from `ClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier)` and performs relationship queries:

1. **Teacher Class Confirmation (BR-01):**
   - Check: `schedule.TeacherId == teacher.TeacherId`.
   - Protection: A teacher cannot confirm or decline classes belonging to another lecturer.
2. **First-Come, First-Served Slot Reservation (BR-04, BR-05, BR-06):**
   - Check: `teacher.Status == "Active"` and target offering must be assigned to this teacher with active semester.
   - Protection: Inactive teachers or teachers without an offering cannot claim slots.
3. **Course Workspace Access (BR-09):**
   - Check: `ICourseAccessService.VerifyAccessAsync(offeringId, userId, role)`.
   - Protection: Students and CRs cannot access workspaces or files for courses they are not enrolled in.
4. **Notice Publishing Boundaries (BR-08):**
   - Check: `INoticeService.CreateNoticeAsync(...)`.
   - If user is CR: Verified that `section.ClassRepresentativeUserId == crUserId` and CR is prohibited from posting course-wide or department-level notices.
5. **Assignment Submission & Deadlines (BR-11, BR-12, BR-13):**
   - Check: `student.StudentId` must have an active `CourseEnrollment` in the offering.
   - Deadline: If `DateTime.UtcNow > assignment.Deadline`, verified whether active `AssignmentExtension` exists for `(assignmentId, studentId)`.
6. **Audit Log Access:**
   - Check: Restricted strictly to `[Authorize(Roles = "Administrator")]`.
   - Retention policy (BR-15): System rejects any purge request where cutoff is within 365 days of current UTC time.
