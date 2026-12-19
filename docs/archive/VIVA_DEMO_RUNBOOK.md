# Campus Sync — Viva Demonstration Runbook & Technical Defense Guide

**Target Audience:** Development Team & Academic Defense Presenters  
**Platform Version:** Campus Sync v1.0.0 (Feature-Complete)  
**Target Duration:** 7–10 Minutes (~8 Minutes Planned)  
**Backend Runtime:** .NET 10.0 (`net10.0`) / ASP.NET Core MVC & Web API  
**Database:** Microsoft SQL Server (`CampusSyncDB`)  
**Frontend Architecture:** Vanilla HTML5, Modern CSS3, ES2022 JavaScript (No external framework overhead)  
**Verification Baseline:** 179 Automated Backend Tests Passing; 4 Canonical Identity Roles Verified  

---

## 1. Executive Summary & Verification Boundaries

Campus Sync is an academic coordination platform engineered to resolve classroom underutilization and schedule disruption in university departments (specifically modeled on Patuakhali Science and Technology University, PSTU CSE).

### Verification Baseline & Honesty Distinction
When demonstrating the system to examiners, present technical facts accurately:
- **Verified via Automated Tests & API Execution:**
  - 179 passing tests covering unit logic, integration endpoints, concurrency races, authorization checks, and database constraints.
  - Role-based redirection, dual-role resolution (CR + Student), and cookie session persistence.
  - Dynamic 9:00 PM confirmation cutoff, automatic slot release, conflict detection, and FCFS reservation execution strategy.
  - Course resource upload/download access gating, assignment deadlines, and forum thread persistence.
- **Verified via Browser Smoke Inspection:**
  - Login page guidance and form submission.
  - Dashboard layout rendering for Administrator, Teacher, Student, and Class Representative.
  - Bidirectional navigation links between CR and Student workspaces.
- **Unverified / Live Operational Prerequisite:**
  - Full end-to-end browser automation suites (Playwright/Selenium) were not run in the pipeline; browser actions are performed manually following the reproducible paths documented below.

---

## 2. Pre-Demonstration Checklist & System Preparation

Execute this checklist **15 minutes before** entering the viva room.

### 2.1 Environmental Readiness
1. **Verify .NET SDK:**
   ```powershell
   dotnet --list-sdks
   ```
   *Expected:* `.NET 10.0.xxx` (or `8.0.xxx`) is listed on PATH.
2. **Verify SQL Server Service:**
   ```powershell
   Get-Service MSSQLSERVER
   ```
   *Expected:* Status is `Running`. (If using LocalDB, run `sqllocaldb start MSSQLLocalDB`).
3. **Verify Database Connectivity:**
   Confirm `CampusSyncDB` is reachable using your configured connection string in `backend/CampusSync.Web/appsettings.json`.

### 2.2 Starting the Application
Launch the pre-configured startup script from the repository root:
```cmd
start-campus-sync.bat
```
*Alternative manual command:*
```powershell
dotnet run --project backend/CampusSync.Web/CampusSync.Web.csproj --framework net10.0 --urls "http://localhost:5200"
```
*Verification:*
- Open `http://localhost:5200/login.html` in your browser.
- Ensure the login interface renders with HTTP 200, clean typography, and zero browser console errors (`F12 -> Console`).

### 2.3 Demonstration Personas (No Secrets Stored Here)
Use the 4 canonical development accounts configured in the active database. Credentials remain in local configuration and `start-campus-sync.bat`:

| Persona | Role | Canonical Email | Target Landing Workspace |
| :--- | :--- | :--- | :--- |
| **Administrator** | `Administrator` | `tanvir@admin.pstu.ac.bd` | `admin/dashboard.html` |
| **Teacher** | `Teacher` | `muradul.bashir@pstu.ac.bd` | `teacher/dashboard.html` |
| **Student** | `Student` | `2302002@student.pstu.ac.bd` | `student/dashboard.html` |
| **Class Representative** | `ClassRepresentative` & `Student` | `2302014@student.pstu.ac.bd` | `cr/dashboard.html` |

> [!TIP]
> **Multi-Persona Browser Strategy:**  
> Use two browser profiles or an Incognito window to avoid logging in and out repeatedly:
> - **Window 1 (Normal):** Teacher workspace (`muradul.bashir@pstu.ac.bd`)
> - **Window 2 (Incognito):** Student / CR workspace (`2302002@student...` or `2302014@student...`)

### 2.4 Data Prerequisite Verification
Before presenting, verify that:
- [x] Routine schedules exist for CSE 10th Batch (Semester 4).
- [x] At least one unconfirmed slot exists for tomorrow to show pending confirmation, or a released slot exists to show reservation.
- [x] Course offerings have lecture resources and assignment records.

### 2.5 Strict Database Safety Rule
> [!CAUTION]
> **DO NOT Reset or Reseed the Database as a Pre-Demo Step!**  
> Never execute `RESET_DATABASE.sql` or `06_seed_data.sql` immediately prior to the viva. The database contains existing verified data. The seed script strictly rejects execution if tables contain records. If data replenishment is ever required, execute it in an isolated staging environment beforehand.

---

## 3. Seven-to-Ten Minute Demonstration Sequence

```mermaid
flowchart LR
    S1["Stage 1 (1.0m)<br/>Architecture & Problem"] --> S2["Stage 2 (1.0m)<br/>Admin Oversight"]
    S2 --> S3["Stage 3 (2.0m)<br/>Teacher Confirmation & FCFS"]
    S3 --> S4["Stage 4 (1.5m)<br/>Student Timetable & Sync"]
    S4 --> S5["Stage 5 (1.0m)<br/>CR Scope & Cross-Nav"]
    S5 --> S6["Stage 6 (1.5m)<br/>Technical Proof & Tests"]
```

| Stage | Focus Area | Persona / Actor | Duration |
| :--- | :--- | :--- | :--- |
| **Stage 1** | System Overview & Core Scheduling Innovation | Presenter | ~1.0 min |
| **Stage 2** | Administrator Workspace & Academic Oversight | Administrator | ~1.0 min |
| **Stage 3** | Teacher Workflow: Confirmation, Release & Reservation | Teacher | ~2.0 min |
| **Stage 4** | Student Timetable, Resources & Assignment Workflow | Student | ~1.5 min |
| **Stage 5** | Class Representative Scope & Dual-Role Navigation | Class Representative | ~1.0 min |
| **Stage 6** | Technical Architecture, Security & Test Evidence | Presenter | ~1.5 min |
| **Total** | | | **~8.0 min** |

---

### Stage 1: Introduction and Architecture (~1.0 Minute)

#### Presentation Talking Points
1. **The Academic Problem:**
   In universities like PSTU, class schedules are static. When a faculty member is sick, traveling, or attending meetings, classes are cancelled via informal Facebook or WhatsApp groups. Classrooms sit empty while other teachers desperately seek rooms for makeup lectures or lab tests.
2. **The Campus Sync Innovation:**
   Campus Sync establishes a dynamic coordination protocol:
   - Faculty must confirm or decline tomorrow's classes before **9:00 PM Bangladesh Standard Time (BST)**.
   - Unconfirmed or declined slots are automatically released into an **Open Slot Pool**.
   - Any eligible teacher can reserve released slots on a **First-Come, First-Served (FCFS)** basis with strict **double-booking and room conflict prevention**.
3. **Core Technologies:**
   - **Backend:** ASP.NET Core 10 Web API, Entity Framework Core 10, Microsoft SQL Server.
   - **Frontend:** Lightweight Vanilla HTML5/CSS3/JavaScript with native DOM updates and cookie-based Identity authentication.

---

### Stage 2: Administrator Workspace (~1.0 Minute)

**Persona:** Administrator (`tanvir@admin.pstu.ac.bd`)  
**Landing Page:** `http://localhost:5200/admin/dashboard.html`

```
+-------------------------------------------------------------------------------+
| Administrator Dashboard                                                        |
| [Users: Active]   [Teachers: 12]   [Students: 48]   [Active Classes: Routine]  |
|                                                                               |
| Left Navigation:                                                              |
| -> Rooms & Labs (/admin/rooms.html)                                           |
| -> Department Notices (/admin/notices.html)                                   |
| -> System Audit Log (/admin/audit-log.html)                                   |
+-------------------------------------------------------------------------------+
```

#### Actionable Steps:

1. **Step 2.1 — Review Executive Dashboard & KPI Metrics**
   - **Role:** Administrator
   - **Path:** `/admin/dashboard.html`
   - **Action:** Point to the real-time KPI counter cards: Total Users, Active Faculty, Enrolled Students, and Scheduled Classes.
   - **Expected Result:** Clean metrics loaded directly from `AdminController.GetDashboardData()`.
   - **Significance:** Provides department heads and administrators with an instant snapshot of faculty workload and facility utilization.

2. **Step 2.2 — Inspect Room & Laboratory Infrastructure**
   - **Role:** Administrator
   - **Path:** `/admin/rooms.html`
   - **Action:** Show the room registry (e.g. Room 301, Computer Lab 1), displaying capacities and availability statuses.
   - **Expected Result:** Table of classrooms and laboratories under CSE department management.
   - **Significance:** Demonstrates administrative control over physical campus assets without risking data corruption during the viva.

3. **Step 2.3 — Review Immutable System Audit Log**
   - **Role:** Administrator
   - **Path:** `/admin/audit-log.html`
   - **Action:** Open the audit log table, show recent records capturing Actor, Action, Entity, Timestamp, and details.
   - **Expected Result:** Chronological, immutable event trail reflecting past actions.
   - **Significance:** Proves enforcement of BR-15, guaranteeing institutional accountability and a mandatory 365-day audit retention policy.

---

### Stage 3: Teacher Workflow (~2.0 Minutes)

**Persona:** Teacher (`muradul.bashir@pstu.ac.bd`)  
**Landing Page:** `http://localhost:5200/teacher/dashboard.html`

```
+-------------------------------------------------------------------------------+
| Faculty Workspace: Golam Md. Muradul Bashir                                   |
| [!] 9:00 PM Confirmation Cutoff Banner (BR-01) -- Countdown Active            |
|                                                                               |
| Actions:                                                                      |
| 1. Confirm / Decline Class (/teacher/confirmations.html)                      |
| 2. Released Slot Inventory & Makeup Reservation (/teacher/reservations.html)  |
+-------------------------------------------------------------------------------+
```

#### Actionable Steps:

1. **Step 3.1 — Inspect the 9:00 PM Cutoff Countdown Banner**
   - **Role:** Teacher
   - **Path:** `/teacher/dashboard.html`
   - **Action:** Highlight the dynamic deadline reminder banner at the top of the dashboard.
   - **Expected Result:** Banner displays: *"Tomorrow's classes must be confirmed by 9:00 PM today"* alongside a live countdown.
   - **Significance:** Implements BR-01, visually prompting faculty before their slots are automatically released to colleagues.

2. **Step 3.2 — Demonstrate Schedule Confirmation or Intentional Decline**
   - **Role:** Teacher
   - **Path:** `/teacher/confirmations.html`
   - **Action:** 
     - Show the scheduled classes for the upcoming teaching day.
     - Click **Confirm** on a pending lecture (adds optional remarks: *"Lecture on Normalization"*).
     - *OR* Click **Decline** on a lecture (e.g. *"Attending departmental committee meeting"*).
   - **Expected Result:** Status badge immediately switches to green `Confirmed` (or red `Released`). A confirmation record is stored in `ClassConfirmations`.
   - **Significance:** Proves BR-01 and BR-03; declining a class immediately releases the slot to the open inventory for makeup scheduling.

3. **Step 3.3 — View Released Slot Inventory & Make a Reservation**
   - **Role:** Teacher
   - **Path:** `/teacher/reservations.html`
   - **Action:** 
     - Navigate to **Find released slot** / **Reservations**.
     - View the table of open slots released by faculty declines or past cutoffs.
     - Click **Reserve** on an available slot.
     - In the modal/form, select an assigned course offering and specify the purpose (*"Makeup Lab Session"*).
     - Submit the reservation.
   - **Expected Result:** Reservation completes successfully; slot status changes to `Reserved` and disappears from other teachers' available pools.
   - **Significance:** Implements BR-04 and BR-07, providing first-come, first-served allocation bound strictly to courses taught by the reserving instructor.

4. **Step 3.4 — Explain Conflict Detection & 9:00 PM Recovery (Talking Point)**
   - **Action:** Explain how the system prevents overlapping reservations without needing to force a live collision.
   - **Talking Point:** *"If I attempted to book a slot that overlapped with my existing routine schedule or another approved class, `ConflictDetectionService` checks both `CheckTeacherConflictAsync` (BR-05) and `CheckRoomConflictAsync` (BR-06) within an EF Core execution strategy, preventing double-bookings before writing to the database."*
   - **Explaining the 9:00 PM Cutoff:** *"In production, the ASP.NET Core `ScheduleCutoffBackgroundService` runs continuously. If a teacher forgets to confirm by 21:00 BST, all remaining unconfirmed slots automatically become `AutoReleased` (BR-02). Furthermore, when the server boots up, it executes an immediate catch-up pass to recover any deadlines that elapsed while the service was offline."*

---

### Stage 4: Student Workflow (~1.5 Minutes)

**Persona:** Student (`2302002@student.pstu.ac.bd`)  
**Landing Page:** `http://localhost:5200/student/dashboard.html`

```
+-------------------------------------------------------------------------------+
| Student Workspace: SAJIB AHMED (CSE 10th Batch, Section A)                   |
| Today's Classes: Live Statuses (Confirmed / Released / Reserved Makeup)       |
|                                                                               |
| Left Navigation:                                                              |
| -> Timetable (/student/timetable.html)                                        |
| -> Course Materials (/student/resources.html)                                 |
| -> Assignments (/student/assignments.html)                                    |
| -> Notifications (/student/notifications.html)                                |
+-------------------------------------------------------------------------------+
```

#### Actionable Steps:

1. **Step 4.1 — View the Date-Aware Section Timetable**
   - **Role:** Student
   - **Path:** `/student/timetable.html`
   - **Action:** Review the weekly routine table scoped to CSE 10th Batch, Section A.
   - **Expected Result:** Each class slot displays real-time badges: `Confirmed` (green), `Released / Cancelled` (red/gray), or `Reserved Makeup` (blue badge).
   - **Significance:** Demonstrates BR-09 and cross-role synchronization; students never commute for cancelled classes and receive immediate notice of makeup rooms.

2. **Step 4.2 — Inspect Course Resources & Secure Download**
   - **Role:** Student
   - **Path:** `/student/resources.html` (or through `/student/courses.html`)
   - **Action:** Open a course offering (e.g. *CSE 3101 - Database Systems*) and click **Download** on a lecture slide/PDF.
   - **Expected Result:** The file is securely streamed from the server via `/Resource/Download?id=...`.
   - **Significance:** Validates that course resources are not exposed as insecure static web root files; the controller validates course enrollment (BR-09) before streaming via `PhysicalFileResult`.

3. **Step 4.3 — Inspect Assignment Deadlines & Extension Enforcement**
   - **Role:** Student
   - **Path:** `/student/assignments.html`
   - **Action:** Show an active assignment with its due date, submission status, and extension indicator.
   - **Expected Result:** Displays clear countdown and submission buttons.
   - **Significance:** Implements BR-11 and BR-12; late submissions are rejected by the server unless an authorized teacher extension is recorded in `AssignmentExtensions`.

4. **Step 4.4 — Check Notifications & Course Discussion**
   - **Role:** Student
   - **Path:** `/student/notifications.html`
   - **Action:** Click the notification bell in the top navigation bar.
   - **Expected Result:** Shows domain notifications generated automatically when classes were confirmed, released, or reserved (BR-10).
   - **Significance:** Demonstrates automated multi-channel student alerts triggered by schedule lifecycle transitions.

---

### Stage 5: Class Representative (CR) Workflow (~1.0 Minute)

**Persona:** Class Representative (`2302014@student.pstu.ac.bd`)  
**Landing Page:** `http://localhost:5200/cr/dashboard.html`

```
+-------------------------------------------------------------------------------+
| Class Representative Workspace: KAZI TANVIR AHAMED                            |
| Represented Section: CSE 10th Batch, Section A                                |
|                                                                               |
| Left Navigation:                                                              |
| -> Section Routine (/cr/schedule.html)                                        |
| -> Section Notices (/cr/notices.html)                                         |
| -> [NEW] Student Workspace Link (Sidebar Footer)                              |
+-------------------------------------------------------------------------------+
```

#### Actionable Steps:

1. **Step 5.1 — Demonstrate Correct Default Landing for Dual-Role Account**
   - **Role:** Class Representative
   - **Path:** Sign in via `login.html` as `2302014@student.pstu.ac.bd`.
   - **Action:** Observe the redirect destination.
   - **Expected Result:** The user lands on `/cr/dashboard.html`, NOT `/student/dashboard.html`.
   - **Significance:** Proves the server's `ResolvePrimaryRole()` policy: users with both `Student` and `ClassRepresentative` roles are correctly prioritized to their administrative CR workspace while retaining full student claims.

2. **Step 5.2 — Demonstrate Section-Scoped Notice Publishing Boundary**
   - **Role:** Class Representative
   - **Path:** `/cr/notices.html`
   - **Action:** Open the notice creation form and point out the target audience selector.
   - **Expected Result:** The scope is strictly locked to `Section A`.
   - **Significance:** Enforces BR-08; the backend API rejects any attempt by a CR to post cross-section or university-wide announcements.

3. **Step 5.3 — Demonstrate Bidirectional Cross-Navigation**
   - **Role:** Class Representative
   - **Path:** Click **Student workspace** in the sidebar footer (`../student/dashboard.html`).
   - **Action:** 
     - Seamlessly transition to the Student dashboard.
     - Point out the **CR workspace** pill that dynamically appears in the sidebar footer for CR users.
     - Click **CR workspace** to return to `cr/dashboard.html`.
   - **Expected Result:** Navigation between workspaces occurs instantly without re-authenticating or losing session state.
   - **Significance:** Demonstrates seamless usability for student leaders who must alternate between representative duties and personal coursework.

---

### Stage 6: Technical Evidence & Architectural Defense (~1.5 Minutes)

#### Actionable Steps:

1. **Step 6.1 — Code & Relational Schema Defense**
   - **Action:** Have `backend/CampusSync.Web/Controllers/AccountController.cs` or `ReservationService.cs` open in your code editor or slides.
   - **Talking Point:** *"Campus Sync relies on a fully normalized relational schema in Microsoft SQL Server. All schedule mutations execute inside EF Core execution strategies with ACID database transactions. Unique filtered constraints like `UQ_ClassConfirmations_Schedule_ClassDate` guarantee that duplicate confirmations cannot exist even under rapid parallel requests."*

2. **Step 6.2 — Server-Side Security & IDOR Defense**
   - **Action:** Explain claims resolution.
   - **Talking Point:** *"Every endpoint resolves the current user identity server-side via `ICurrentUserService` and `User.Claims`. For example, when a teacher confirms a class or reserves a room, the user ID is extracted from the cryptographic authentication cookie, completely preventing Insecure Direct Object Reference (IDOR) attacks."*

3. **Step 6.3 — Automated Test Suite Evidence**
   - **Action:** Reference the test results.
   - **Talking Point:** *"The test suite contains 179 passing automated tests in `CampusSync.Tests`. This includes multi-threaded concurrency tests for First-Come, First-Served race conditions (BR-04), deadline enforcement (BR-01, BR-11), CR permission boundaries (BR-08), and 365-day audit retention (BR-15)."*

---

## 4. Pre-Demo Checklist and Safe Recovery Plan

### Pre-Demo Sanity Verification
| Check | Command / Verification | Pass Criterion |
| :--- | :--- | :--- |
| **.NET SDK** | `dotnet --version` | Outputs `10.0.xxx` or `8.0.xxx` |
| **SQL Server** | `sc query MSSQLSERVER` | `STATE : 4 RUNNING` |
| **Web Server** | `Invoke-WebRequest http://localhost:5200/login.html` | Status code `200 OK` |
| **JS Syntax** | `node --check frontend/js/auth.js` | Exits with code 0 (no syntax errors) |
| **Test Suite** | `dotnet test backend/CampusSync.Tests/` | 179 tests pass |

---

### Safe Live-Demo Recovery Runbook

```mermaid
flowchart TD
    Issue["Demonstration Issue Encountered"] --> Check{Issue Type}
    Check -->|Login Fails / Cookie Lost| RecAuth["Recovery A: Clear Session & Relogin"]
    Check -->|Slot Unavailable / 409| RecSlot["Recovery B: Select Alternative Slot or Highlight Conflict Engine"]
    Check -->|Resource Download 404| RecFile["Recovery C: Explain Non-Existent Demo File / Use Seeded Item"]
    Check -->|Port 5200 In Use| RecPort["Recovery D: Kill Lingering Dotnet Process"]
```

#### Recovery A: Authentication Failure or Session Desynchronization
- **Symptom:** Browser remains on `login.html` or displays "Invalid credentials".
- **Root Cause:** Expired session cookie or stale `sessionStorage` in the browser tab.
- **Recovery Procedure:**
  1. Open Developer Tools (`F12 -> Application -> Storage`).
  2. Click **Clear site data** (clears cookies and session storage).
  3. Hard refresh the page (`Ctrl + F5`).
  4. Re-enter the canonical credentials from `start-campus-sync.bat`.

#### Recovery B: Selected Reservation Slot Already Taken (HTTP 409 Conflict)
- **Symptom:** Submitting a reservation displays: *"This released slot has already been reserved by another teacher (First-Come, First-Served)"*.
- **Root Cause:** The slot was previously reserved in a prior demo run.
- **Recovery Procedure:**
  1. **Do not panic; turn this into a demonstration feature!**
  2. Tell the examiners: *"This error is the exact expected behavior of Business Rule BR-04! The backend detected that the slot is already committed, protecting against double-booking."*
  3. Select another released slot from the inventory table or decline a different class to produce a fresh slot.

#### Recovery C: Physical File Not Found During Download (HTTP 404)
- **Symptom:** Clicking download on a resource returns a 404 message.
- **Root Cause:** A test record in the database references a sample attachment path whose physical file does not exist in `App_Data/Resources`.
- **Recovery Procedure:**
  1. Explain the security architecture: *"The backend validates user access and checks for the physical file on the server. If a sample file was not placed on disk in this development environment, the service safely returns a 404 without leaking server path information."*
  2. Switch to an existing seeded syllabus/resource that contains a valid physical file.

#### Recovery D: Web Server Crash or Port 5200 Collision
- **Symptom:** `dotnet run` fails with `System.IO.IOException: Failed to bind to address http://localhost:5200: address already in use`.
- **Recovery Procedure:**
  1. Open PowerShell and terminate lingering .NET processes:
     ```powershell
     Get-Process -Name CampusSync.Web, dotnet -ErrorAction SilentlyContinue | Stop-Process -Force
     ```
  2. Re-run `start-campus-sync.bat`.

---

## 5. Likely Viva Questions & Technically Accurate Answers

### Q1: Why is Campus Sync different from a conventional Learning Management System like Moodle, Google Classroom, or Canvas?
> **Answer:**  
> Traditional LMS platforms manage static course content: assignments, grades, and discussion forums. They are completely unaware of physical campus logistics, room occupancy, teacher availability, or real-time daily routine changes.  
> Campus Sync is a **Dynamic Class Coordination & Resource Allocation Platform**. It couples academic course workspaces directly with physical room allocation, daily confirmation deadlines (9:00 PM cutoff), automated slot release, and zero-conflict makeup scheduling. It turns cancelled class hours into productive, bookable campus assets.

### Q2: How does the 9:00 PM confirmation cutoff and automatic release work?
> **Answer:**  
> Under BR-01, teachers must confirm their scheduled classes for the next teaching day before 21:00 Bangladesh Standard Time (UTC+6). The `ScheduleCutoffBackgroundService` runs as a hosted background service monitoring deadlines every 60 seconds.  
> When the deadline passes, `ScheduleReleaseService` executes within an EF Core execution strategy. Any schedule in `Pending` status is transitioned to `AutoReleased` in the `ClassConfirmations` table, and automated notifications (BR-10) are queued for enrolled students.

### Q3: What happens if the server was powered off or offline at 9:00 PM? How does recovery work?
> **Answer:**  
> The system has built-in **missed-cutoff recovery**. When `ScheduleCutoffBackgroundService.ExecuteAsync()` initializes on application startup, it immediately calls `ProcessPendingCutoffsAsync()` before starting its periodic timer.  
> It inspects today's date and the next teaching date. If the cutoff time has already passed and unconfirmed slots remain, it releases them immediately upon boot. The cutoff process is completely idempotent—rerunning it does not duplicate release records or corrupt inventory.

### Q4: How do First-Come, First-Served reservation and conflict prevention work under high concurrency?
> **Answer:**  
> In `ReservationService.CreateReservationAsync()`, the reservation workflow executes inside an explicit database transaction within an EF Core execution strategy.  
> 1. It checks whether an active reservation already exists for `(OriginalScheduleId, ClassDate)`. If another teacher secured it first, the transaction aborts and returns an HTTP 409 conflict.  
> 2. `ConflictDetectionService` performs interval overlap checks: `CheckTeacherConflictAsync` ensures the teacher has no overlapping classes or reservations, while `CheckRoomConflictAsync` ensures the room is vacant.  
> 3. Database constraints ensure atomicity at the SQL Server engine level.

### Q5: How is role authorization enforced on the backend? Can a student fake a CR request?
> **Answer:**  
> Authorization is enforced strictly on the server:
> 1. Controller actions are decorated with ASP.NET Core `[Authorize(Roles = "...")]` attributes.
> 2. The user identity and assigned roles are extracted directly from the cryptographic authentication cookie (`User.Claims`). Client-supplied IDs in request bodies are ignored when determining actor identity.
> 3. In `CRController`, `_currentUserService.UserId` is cross-referenced with `dbo.Sections.ClassRepresentativeUserId`. If a regular student attempts to call `POST /CR/CreateNotice`, the service rejects the request with HTTP 403 Forbidden because they are not designated as the authoritative CR for that section.

### Q6: How are course resources stored and downloaded securely?
> **Answer:**  
> Files are stored outside the public `wwwroot` directory in an isolated `App_Data/Resources` directory.  
> When a user requests a file via `/Resource/Download?id=...`:
> 1. The controller validates that the user is authenticated.
> 2. `_courseAccessService.CanUserAccessOfferingAsync()` verifies that the user is an enrolled student, the assigned teacher, or an administrator for that specific course offering.
> 3. The service validates path containment using `Path.GetFullPath()` to prevent directory traversal attacks (`../`).
> 4. The file is streamed via `PhysicalFileResult` with appropriate MIME headers and range processing. Unenrolled users receive HTTP 403.

### Q7: How are assignment deadlines and individual student extensions enforced?
> **Answer:**  
> Under BR-11, `AssignmentSubmissionService` compares the submission timestamp against `Assignments.Deadline`. If the submission is late, the service checks `AssignmentExtensions` for an authorized extension granted by the course teacher (BR-12).  
> If an active extension exists and the current time is within `ExtendedDeadline`, the submission is accepted; otherwise, it is strictly rejected. Furthermore, under BR-13, resubmissions before the deadline update the existing record idempotently via the unique constraint `UQ_AssignmentSubmissions_Assignment_Student`.

### Q8: How does the course discussion forum persist threads and protect course boundaries?
> **Answer:**  
> Threads and replies are stored in normalized relational tables (`CourseDiscussions` and `DiscussionReplies`) linked to `CourseOfferings`.  
> Before any user can view or post to a discussion thread, `DiscussionService` validates enrollment via `_courseAccessService`. Students enrolled in Section A cannot read or write to Section B's discussion threads. All content is persisted in SQL Server and associated with the author's `UserId`.

### Q9: Why do SQL Server transactions and database constraints matter in this architecture?
> **Answer:**  
> In multi-user academic scheduling, relying solely on in-memory application checks leads to race conditions. SQL Server provides the ultimate guarantee of data integrity:
> - **Transactions with Execution Strategies:** Protect multi-table writes (such as creating a reservation, updating schedule state, logging an audit record, and generating notifications) so they either fully succeed or roll back cleanly.
> - **Unique Filtered Indexes:** Prevent two reservations from ever committing for the same room and time slot at the database engine level.
> - **Foreign Key Constraints with Cascade Rules:** Prevent orphaned academic records and enforce referential integrity.

### Q10: What do your automated tests prove, and what remains unverified?
> **Answer:**  
> Our test suite contains 179 passing automated tests in `CampusSync.Tests`.  
> - **What is proven:** Every business rule (BR-01 through BR-15) has unit and integration coverage. We have tested multi-threaded concurrency races, unauthorized role escalation, deadline cutoffs, idempotent auto-releases, and SQL Server constraint violations.
> - **What remains unverified:** We have not run automated headless browser test frameworks across every UI combination. Frontend behavior has been smoke-tested manually and verified via JavaScript syntax analysis. The live viva follows the verified manual path documented in this runbook.

---

## 6. Demonstration Verification & Timing Checklist

Print or keep this quick reference card on hand during the presentation:

```
[ ] 00:00 - 01:00  Stage 1: State the problem (empty rooms, cancelled classes) & the 9:00 PM innovation.
[ ] 01:00 - 02:00  Stage 2: Show Admin Dashboard KPIs & immutable Audit Log (BR-15).
[ ] 02:00 - 04:00  Stage 3: Show Teacher Cutoff Banner (BR-01), confirm/decline class, & reserve released slot (BR-04).
[ ] 04:00 - 05:30  Stage 4: Show Student Timetable sync (BR-09), secure resource download, & assignment deadlines.
[ ] 05:30 - 06:30  Stage 5: Show CR default landing, section notice boundary (BR-08), & dual-role navigation.
[ ] 06:30 - 08:00  Stage 6: Conclude with architecture defense, security design, & 179 passing tests.
[ ] 08:00 - 10:00  Q&A: Answer examiner questions using Section 5 answers.
```
