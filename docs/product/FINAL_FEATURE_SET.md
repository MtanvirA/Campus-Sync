# Campus Sync — Final Frozen Feature Set

**Milestone:** Phase 4G Final Acceptance Testing & Demonstration Readiness  
**Document Status:** Feature-Frozen  

---

## 1. Overview & Architectural Boundaries

Campus Sync is feature-frozen for final viva demonstration and acceptance testing. The system relies strictly on ASP.NET Core, EF Core 10, SQL Server, and a lightweight Vanilla HTML5/CSS/JavaScript client architecture with no external frontend frameworks.

---

## 2. Feature Set by User Role

### A. Administrator Features
1. **Authentication & Authorization**:
   - Secure login via ASP.NET Core Identity with role verification and anti-forgery protection.
   - Centralized logout terminating session cookies cleanly.
2. **Executive Dashboard**:
   - Real-time KPI summary cards (Total Users, Active Faculty, Enrolled Students, Total Classes Scheduled).
   - System quick-action shortcuts and platform health indicators.
3. **Academic Directory Management**:
   - **User Management**: View, filter, activate/deactivate user accounts across all roles.
   - **Teacher Management**: Maintain faculty registry, department affiliations, designation, and contact details.
   - **Student Management**: Maintain student roster, enrollment IDs, active semesters, and academic status.
4. **Curriculum & Structural Hierarchy**:
   - **Department Management**: Academic department configuration.
   - **Semester Management**: Active/inactive semester cycles; enforce BR-14 (active semester scope).
   - **Course Management**: Course code, credit hours, contact hours, and syllabus metadata.
   - **Section Management**: Cohort and section definitions tied to semesters.
5. **Operational Assignments**:
   - **Teacher Assignment**: Assign instructors to specific course offerings.
   - **Student Enrollment**: Manage course and section registrations.
   - **CR Management**: Designate authoritative Class Representatives for specific sections (BR-08).
6. **Campus Resource Infrastructure**:
   - **Room / Lab Management**: Classrooms, computer laboratories, room capacity, and availability toggles.
   - **Master Schedule Management**: Official semester class schedule creation, modification, and verification (BR-07).
   - **Reservation Oversight**: Administrative visibility into teacher makeup/extra class room reservations.
7. **Department Communications & Audit**:
   - **Department Notices**: Broadcast official faculty and student announcements.
   - **System Audit Log**: Searchable, immutable event trail capturing Actor, Action, Entity, Timestamp, and audit details (BR-15).

---

### B. Teacher Features
1. **Dashboard & Daily Overview**:
   - Summary of today's classes and next teaching day schedule.
   - 9:00 PM confirmation cutoff countdown banner with real-time status cues.
   - Quick counters for pending confirmations and unread notifications.
2. **Schedule & Dynamic Confirmation Engine**:
   - **Schedule View**: Weekly and daily schedule views with status indicators.
   - **Class Confirmation**: Confirm next-day scheduled classes prior to the 9:00 PM cutoff (BR-01).
   - **Class Decline & Release**: Decline classes to release slot into the open inventory (BR-01, BR-03).
   - **Automatic Cutoff Visibility**: Visual recognition of slots auto-released past the 9:00 PM cutoff (BR-02).
3. **Room Reservation Engine**:
   - **Released Slot Inventory**: Real-time listing of available released slots across departments.
   - **Step-by-Step Wizard**: Reserve rooms for makeup or extra classes on a First-Come, First-Served basis (BR-04).
   - **Conflict Detection Engine**: Automated server-side validation preventing teacher double-booking (BR-05) and room occupancy clashes (BR-06).
4. **Course Workspace**:
   - **My Courses**: Enrolled section directory for assigned courses.
   - **Course Resources**: Upload and manage lecture notes, slides, and syllabus documents scoped to assigned sections.
   - **Assignments**: Create assignments, set submission deadlines, view student submissions, download files, and grant deadline extensions (BR-11, BR-12).
5. **Teacher Notifications & Profile**:
   - Domain-triggered notifications for reservations, schedule changes, and department notices (BR-10).
   - View profile, teaching workload, and assigned sections.

---

### C. Student Features
1. **Student Dashboard**:
   - Real-time overview of today's classes, room assignments, and instructor names.
   - Pending assignment due dates and latest section notices.
2. **Timetable / Schedule**:
   - Filterable, day-by-day timetable scoped strictly to the student's enrolled section (BR-09).
   - Live color-coded status badges: `Confirmed`, `Released`, `Cancelled`, `Reserved`.
3. **Course Workspace**:
   - Browse enrolled courses, view syllabus details, and access instructor contact cards.
   - Download course materials and lecture resources uploaded by course teachers.
4. **Section Notices**:
   - View official announcements from Administrators and section-specific updates published by their Class Representative (BR-08).
5. **Assignments & Submissions**:
   - View active, upcoming, and past assignments with due date indicators.
   - Submit assignment files prior to the deadline.
   - View submission confirmation status and active teacher-granted extensions (BR-11, BR-12).
6. **Notifications & Profile**:
   - Alerts for confirmed classes, cancellations, newly posted assignments, extensions, and notices.
   - View academic profile, student ID, enrolled department, and section.

---

### D. Class Representative (CR) Features
1. **CR Dashboard**:
   - Section snapshot: Represented cohort, current semester, and classmate count.
   - Today's schedule for the represented section.
2. **Section Schedule**:
   - Authoritative view of the section's class routine with live confirmation statuses.
3. **Section Notice Publisher**:
   - Publish notices strictly scoped to their own section (BR-08).
   - Server-side enforcement preventing CRs from publishing cross-section or department-wide announcements.
4. **Notifications & Profile**:
   - Receive schedule and course notifications.
   - View official CR appointment credentials and section assignment.

---

## 3. Explicitly Excluded / Non-Goals
- Full offline Progressive Web App (PWA) service worker caching (real-time server authority is required for conflict-free scheduling).
- Ad-hoc social chat / messaging between students (communication is handled via authoritative notices).
- External third-party payment gateways (fees and tuition are out of scope for class scheduling).
- Client-side mock state fallbacks in production (backend database is the single source of truth).
