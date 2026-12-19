# Campus Sync — End-to-End Demo Scenarios & Test Instructions

This document provides clear, reproducible step-by-step walkthroughs for demonstrating the 11 key operational workflows in Campus Sync. All scenarios rely on the standard development seed data initialized via `CampusSyncDbSeeder.cs`.

---

## Standard Development Accounts & Credentials

| Role | Username / Email | Full Name | Default Password | Notes |
|---|---|---|---|---|
| **Administrator** | `admin@campussync.local` | System Administrator | `Admin@12345` | Global admin privileges |
| **Teacher 1** | `teacher1@campussync.local` | Dr. Tariqul Islam | `Teacher@12345` | Initials: `TI`, CSE Dept |
| **Teacher 2** | `teacher2@campussync.local` | Nadia Rahman | `Teacher@12345` | Initials: `NR`, CSE Dept |
| **Student 1** | `student1@campussync.local` | Tanvir Ahmed | `Student@12345` | Roll: `2002001`, Section A |
| **Student 2** | `student2@campussync.local` | Sadia Hossain | `Student@12345` | Roll: `2002002`, Section A |
| **CR** | `cr@campussync.local` | Rahim ClassRep | `Student@12345` | Roll: `2002010`, Section A CR |

---

## DEMO 1: Teacher Confirms Next-Day Class (BR-01)
1. **User:** Login as `teacher1@campussync.local`.
2. **Action:** Navigate to Teacher Dashboard (`/Teacher/Dashboard`).
3. **Execution:** Inspect the "Next Teaching Day Schedule" card. Select the pending scheduled class (e.g. `CSE-311` in `ROOM-401`).
4. **Operation:** Click **Confirm Class** with optional remarks *"All required lecture slides uploaded"*.
5. **Result:** Class status changes to **Confirmed**. Enrolled students receive confirmation notifications. An audit event is recorded.

---

## DEMO 2: Teacher Declines Class and Slot Becomes Available (BR-03, BR-04)
1. **User:** Login as `teacher1@campussync.local`.
2. **Action:** On the schedule screen, locate an upcoming scheduled class.
3. **Execution:** Click **Decline Class**, providing reason *"Departmental curriculum meeting"*.
4. **Result:** Confirmation status updates to `Declined`. The slot immediately transitions to available in the released slot pool. Enrolled students receive a class cancellation alert.

---

## DEMO 3: Unconfirmed Class Passes Deadline and Is Automatically Released (BR-01, BR-02)
1. **User:** Login as `admin@campussync.local`.
2. **Action:** Trigger the automated release engine via `POST /Admin/TriggerAutomaticRelease` (or wait for the 9:00 PM background schedule runner).
3. **Execution:** The engine evaluates all pending schedules for the upcoming teaching day where `CurrentTime > 9:00 PM BST`.
4. **Result:** All unconfirmed classes transition to `AutoReleased`. Notification broadcast sent to faculty indicating released slots are available for reservation.

---

## DEMO 4: Teacher Reserves Released Slot (BR-04, BR-07)
1. **User:** Login as `teacher2@campussync.local`.
2. **Action:** Navigate to **Released Slots** (`/Teacher/Reservations`).
3. **Execution:** Select the slot released by Teacher 1 in Demo 2/3. Select active course offering `CSE-313 (Section A)` and enter purpose *"Makeup lab session"*.
4. **Operation:** Click **Reserve Slot**.
5. **Result:** System locks the slot, creates a `SlotReservation` with status `Reserved`, and notifies both the teacher and enrolled students of the makeup session.

---

## DEMO 5: Reservation Rejected Because of Teacher Conflict (BR-05)
1. **User:** Login as `teacher2@campussync.local`.
2. **Action:** Attempt to reserve another released slot whose period directly overlaps with an existing class Dr. Nadia is already scheduled to teach.
3. **Result:** The system detects the interval overlap (`StartTime < slotEnd && EndTime > slotStart`), rejects the request, and displays *"Teacher has a scheduling conflict with another class during this time period."*

---

## DEMO 6: Reservation Rejected Because of Room Conflict (BR-06)
1. **User:** Attempt to reserve a custom room (`CustomRoomId`) for a released slot where that room is already booked for another routine schedule or reservation.
2. **Result:** `ConflictDetectionService.CheckRoomConflictAsync` identifies the conflict and returns error *"Room LAB-101 is already allocated during this time slot."*

---

## DEMO 7: Student Sees Course Resource (BR-09)
1. **User:** Login as `student1@campussync.local`.
2. **Action:** Navigate to Course Workspace for `CSE-311` (`/CourseWorkspace/1`).
3. **Execution:** Open the **Resources** tab.
4. **Result:** Student views lecture slides, lab manuals, and syllabus files uploaded by Dr. Tariqul Islam. Student can download resources securely.

---

## DEMO 8: CR Publishes Section Notice (BR-08)
1. **User:** Login as `cr@campussync.local`.
2. **Action:** Open the **CR Dashboard** (`/CR/Dashboard`) or Section Notices (`/CR/CreateNotice`).
3. **Execution:** Author notice with Title *"CR Announcement: Class Room Shift"* targeted to Section A.
4. **Result:** Notice is posted successfully. If the CR attempts to set notice scope to `Course` or `Department`, the request is rejected with a 403 Forbidden error.

---

## DEMO 9: Student Submits Assignment Before Deadline (BR-11, BR-13)
1. **User:** Login as `student1@campussync.local`.
2. **Action:** Navigate to `CSE-311 -> Assignments`.
3. **Execution:** Select "Assignment 1 — Relational Schema Design". Upload solution file and add comments.
4. **Result:** Submission is accepted with timestamp before deadline. Status displays as **Submitted**. Student can update/resubmit without duplicate rows.

---

## DEMO 10: Late Submission Is Rejected (BR-11)
1. **User:** Login as `student2@campussync.local`.
2. **Action:** Attempt to submit "Assignment 1" after the assignment deadline has elapsed without an extension.
3. **Result:** Request fails with *"Submission deadline has passed. Late submissions are not accepted unless an extension is granted."*

---

## DEMO 11: Teacher Grants Extension and Student Submits (BR-12)
1. **User:** Login as `teacher1@campussync.local`.
2. **Action:** Open Assignment Submissions overview. Locate `student2@campussync.local` (Sadia Hossain).
3. **Execution:** Click **Grant Extension**, select new deadline 48 hours in the future with reason *"Medical emergency documented"*.
4. **Operation:** Login as `student2@campussync.local` and submit the assignment.
5. **Result:** System recognizes the active extension record in `AssignmentExtensions` and accepts the submission successfully.
