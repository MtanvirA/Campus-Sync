# PSTU CSE Facilities & Resources Documentation
**Campus Sync Physical Infrastructure: Classrooms & Computer Laboratories**

---

## 1. Department & University Context
- **Institution:** Patuakhali Science and Technology University (PSTU)
- **Department:** Faculty of Computer Science and Engineering (CSE)
- **Dataset Context:** Level-2 Semester-II Academic Master Facilities

---

## 2. Master Facility Inventory

### 2.1 Classrooms (5 Active Facilities)
The 5 classrooms below serve theory lectures, tutorials, and remote interactive sessions:

| Room / Resource Name | Classification | Building / Location | Capacity | Status |
|----------------------|----------------|---------------------|----------|--------|
| **301** | Classroom | Academic Building | 60 | Active |
| **302** | Classroom | Academic Building | 60 | Active |
| **303** | Classroom | Academic Building | 60 | Active |
| **501** | Classroom | Academic Building | 60 | Active |
| **Virtual Classroom** | Classroom (Virtual) | Virtual Campus | 100 | Active |

### 2.2 Computer Laboratories (5 Active Facilities)
The 5 dedicated laboratory facilities below serve programming, sessional, and hardware experiments:

| Lab / Resource Name | Classification | Building / Location | Capacity | Status |
|---------------------|----------------|---------------------|----------|--------|
| **CIT Lab** | Laboratory | CSE Building | 40 | Active |
| **ACL Lab** | Laboratory | CSE Building | 40 | Active |
| **Mobile Lab** | Laboratory | CSE Building | 40 | Active |
| **Networking Lab** | Laboratory | CSE Building | 40 | Active |
| **DLD Lab** | Laboratory | CSE Building | 40 | Active |

**Total Instructional Resources:** **10** (5 Classrooms + 5 Laboratories)

---

## 3. Database Resource Model & Architecture
Campus Sync utilizes a unified, normalized table structure for all instructional facilities:

- **Entity / Table:** `Rooms`
  - `RoomId`: Primary Key (`INT IDENTITY(1,1)`)
  - `RoomNumber`: Resource identifier / name (e.g., `301`, `CIT Lab`, `Virtual Classroom`). Enforced unique via `UQ_Rooms_RoomNumber`.
  - `Building`: Physical location or campus wing (e.g., `Academic Building`, `CSE Building`, `Virtual Campus`).
  - `Type`: Domain classification. Constrained to `CHECK (Type IN ('Classroom', 'Laboratory', 'Study Space', 'Auditorium'))`.
    - Classrooms (including Virtual Classroom) map to `Classroom`.
    - Computer Laboratories map to `Laboratory`.
  - `Capacity`: Maximum allowable seating/workstations. Constrained to `CHECK (Capacity > 0)`.
  - `IsAvailable`: Platform scheduling availability flag (`BIT NOT NULL DEFAULT 1`).
  - `CreatedAt`: Timestamp (`DATETIME2(3)`).
- **Navigation & Foreign Keys:**
  - `ClassSchedules.RoomId` -> `Rooms.RoomId` (`FK_ClassSchedules_Room`)
  - `SlotReservations.RoomId` -> `Rooms.RoomId` (`FK_SlotReservations_Room`)

---

## 4. Seed Mechanism & Idempotency
- **Authoritative SQL Source:** `database/06_seed_data.sql`
- **Execution:**
  - Clean reset and reseed of `Rooms` table with `IDENTITY_INSERT Rooms ON/OFF`.
  - Identity sequence correctly reseeded to 10.
- **Service Layer Casing Support:**
  - `AcademicManagementService.CreateRoomAsync` and `UpdateRoomAsync` preserve exact display casing (e.g., `Virtual Classroom`, `CIT Lab`) while executing case-insensitive uniqueness validation.

---

## 5. Old Mock Data Cleanup & Routine Isolation
- **Legacy Fictitious Rooms Removed:**
  - Legacy room records (`Room 105`, `Room 204`, `PME Lab`, `CR-301`, `CR-302`, `CR-303/501`, `Library 1st Floor`, `Software Lab 1`, `Network Lab`) were completely removed from both backend SQL seed data and frontend master datasets.
- **Routine Referential Safety:**
  - Foreign key dependency audit confirmed zero active routine (`ClassSchedules`) or reservation (`SlotReservations`) records bound to old rooms in `CampusSyncDB`.
  - In accordance with task constraints, **no new timetable, weekly routines, or classroom schedules have been generated yet**. The routine seed is scheduled for the subsequent task.

---

## 6. Verification & Validation Audit
Automated verification via `database/10_pstu_cse_validation.sql` and `database/09_integrity_checks.sql`:

- **Classrooms Count:** 5 (301, 302, 303, 501, Virtual Classroom) — **PASS**
- **Laboratories Count:** 5 (CIT Lab, ACL Lab, Mobile Lab, Networking Lab, DLD Lab) — **PASS**
- **Total Facilities:** 10 — **PASS**
- **Duplicate Room Names:** 0 — **PASS**
- **Stale Mock Rooms Absent:** 0 — **PASS**
- **Broken Foreign Keys:** 0 — **PASS**
- **Orphan Resources:** 0 — **PASS**
- **Integrity Diagnostics:** 24 / 24 system checks passed with 0 violations.
