# Campus Sync — Viva Demonstration Script & Presentation Flow

**Prepared For:** Final Academic Viva / System Demonstration  
**Platform Version:** Campus Sync v1.0.0 (Feature-Complete)  
**Total Demonstration Time:** ~8 to 12 minutes  

---

## 1. Demonstration Setup & Prerequisites

1. Launch application:
   ```bash
   dotnet run --project backend/CampusSync.Web/CampusSync.Web.csproj
   ```
2. Open browser at: `http://localhost:5000/login.html`.
3. Have 2 browser windows or an Incognito window ready for seamless multi-persona role switching.

---

## 2. Step-by-Step Viva Presentation Walkthrough

### Part 1: Problem Statement & Teacher Confirmation Engine (~3 mins)
* **Goal**: Demonstrate how teachers interact with next-day scheduling and the signature 9:00 PM cutoff rule (BR-01, BR-02).
1. **Login as Teacher**:
   - Persona: Dr. Ayesha Siddiqua (`dr.ayesha@pstu.ac.bd`).
   - Observe Teacher Dashboard: Today's schedule summary, active semester badge, and the **9:00 PM Confirmation Cutoff Banner**.
2. **Review Class Routine**:
   - Navigate to **Schedule** / **Confirmations** (`/teacher/confirmations.html`).
   - Show the next teaching day's classes with current status (`Pending`).
3. **Execute Class Confirmation (BR-01)**:
   - Click **Confirm** on the first scheduled lecture (e.g. *CSE 3101 - Database Systems*).
   - Enter optional remarks: `"On-campus regular lecture"`.
   - Observe immediate UI state shift to green `Confirmed` status badge with live timestamp.
4. **Execute Class Decline & Slot Release (BR-01, BR-03)**:
   - Click **Decline** on a second scheduled class.
   - Enter reason: `"Faculty attending academic council meeting"`.
   - Observe status transition to red `Released`.
   - *Key Viva Point to State*: *"Declining this slot automatically updates the inventory, opening this room and time window to any faculty member in need of a makeup class."*

---

### Part 2: Released Slot Inventory & Conflict Detection Engine (~3 mins)
* **Goal**: Showcase first-come-first-served room reservation (BR-04) and automated double-booking prevention (BR-05, BR-06).
5. **Open Released Slots**:
   - Navigate to **Reservations** (`/teacher/reservations.html`).
   - Show the open inventory table displaying the slot just released.
6. **Book a Makeup Class**:
   - Click **Reserve** on an available slot.
   - Complete the 4-step wizard: select target course (*CSE 3102 Lab*), date, and purpose (*"Makeup Lab Session"*).
   - Submit reservation. Observe immediate reservation success banner and schedule update.
7. **Demonstrate Conflict Detection**:
   - Attempt to book another slot that directly overlaps with Dr. Ayesha's existing confirmed lecture.
   - Observe server-side rejection: `"Reservation unavailable: this slot conflicts with your existing schedule (BR-05)."`
   - *Key Viva Point to State*: *"The validation engine verifies both room occupancy and faculty availability concurrently within an atomic EF Core transaction."*

---

### Part 3: Student & Class Representative Experience (~3 mins)
* **Goal**: Prove cross-role synchronization (BR-08, BR-09, BR-10) and section data isolation.
8. **Switch to Student**:
   - Logout and login as Nafis Ahmed (`nafis.ahmed@pstu.ac.bd`, Section A).
   - Show Student Dashboard: Today's timetable immediately displays Dr. Ayesha's confirmed class in green, the released slot as cancelled/freed, and the reserved makeup session.
9. **Show Course Workspace & Assignments**:
   - Navigate to **Courses** -> *CSE 3101*.
   - View course syllabus, teacher contact card, and downloaded lecture slides.
   - Navigate to **Assignments** -> Show deadline countdown and submission interface.
10. **Switch to Class Representative (CR)**:
    - Logout and login as Md. Rafiul CR (`cr.rafiul@pstu.ac.bd`, Section A).
    - Navigate to **Section Notices** (`/cr/notices.html`).
    - Publish a section-scoped announcement: *"Bring laptop with SQL Server installed for Thursday's lab"*.
    - *Key Viva Point to State*: *"Under BR-08, the CR can only target their own cohort (Section A). The backend strictly rejects any attempt to broadcast to other sections or department-wide."*
11. **Verify Isolation on Student Persona**:
    - Re-login as Nafis Ahmed (Section A) -> Notice is visible with notification bell badge incremented.
    - (Optional check) Login as Sadia Rahman (Section B) -> Notice is strictly hidden.

---

### Part 4: Administrator Oversight & Audit Trail (~2 mins)
* **Goal**: Show administrative control, master scheduling authority (BR-07), and immutable audit logging (BR-15).
12. **Login as Administrator**:
    - Persona: System Administrator (`admin@pstu.ac.bd`).
    - Inspect Administrator Dashboard: Live KPI cards (Users, Faculty, Students, Scheduled Classes).
13. **Inspect Audit Log**:
    - Navigate to **Audit Log** (`/admin/audit-log.html`).
    - Show the chronological event trail documenting every action performed during the demo:
      - Teacher class confirmation with Dr. Ayesha's User ID.
      - Class decline and slot release event.
      - Slot reservation and room allocation.
      - CR section notice publication.
    - *Key Viva Point to State*: *"All domain mutations write to an immutable SQL Server audit table with actor ID, entity ID, timestamp, and action description for full accountability."*

---

## 3. Contingency & Viva FAQ Quick-Answers

- **Q: What happens if a teacher forgets to confirm by 9:00 PM?**  
  *A: The ASP.NET Core `ScheduleCutoffBackgroundService` runs at 21:00 BST. Any class remaining in `Pending` status is automatically updated to `AutoReleased`, releasing the room into the open inventory and notifying enrolled students.*
- **Q: How is concurrency handled when two teachers click Reserve simultaneously?**  
  *A: Reservations execute within an EF Core execution strategy using SQL Server isolation with unique room/time constraints. Exactly one transaction commits; the second receives an HTTP 409 Conflict error with a user-friendly explanation.*
- **Q: Why was Vanilla HTML/CSS/JS chosen over React or Angular?**  
  *A: Zero external framework bundle overhead, lightning-fast initial load times, native browser standards, high long-term maintainability, and seamless alignment with ASP.NET Core MVC server-side security.*
