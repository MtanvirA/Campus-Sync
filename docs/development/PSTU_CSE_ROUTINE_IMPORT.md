# PSTU CSE Baseline Routine & Multi-Semester Academic Schedule Import

## 1. Source Routine Description
This document describes the authoritative academic baseline routine imported into **Campus Sync**, derived directly from the official **Patuakhali Science and Technology University (PSTU)** Faculty of Computer Science and Engineering Class Routine photograph for **B.Sc. Engineering (CSE)**.

- **University:** Patuakhali Science and Technology University (PSTU)
- **Faculty:** Faculty of Computer Science and Engineering
- **Department:** Computer Science and Engineering (CSE)
- **Academic Sessions Referenced:**
  - 2025–2026 (1st Semester / Level-1 Semester-I)
  - 2024–2025 (2nd Semester / Level-1 Semester-II)
  - 2023–2024 (4th Semester / Level-2 Semester-II — Active Cohort)
  - 2022–2023 (6th Semester / Level-3 Semester-II)
  - 2021–2022 (7th Semester / Level-4 Semester-I)
- **Routine Headers:** January–June 2026, July–December 2025, January–June 2025.

---

## 2. Explicit Semester Effective Dates
Each semester in the published routine operates under an explicit effective start date:
- **1st Semester Effective From:** `10.03.2026` (`2026-03-10`)
- **2nd Semester Effective From:** `29.01.2026` (`2026-01-29`)
- **4th Semester Effective From:** `23.06.2026` (`2026-06-23`) *(Active Student Cohort)*
- **6th Semester Effective From:** `10.08.2026` (`2026-08-10`)
- **7th Semester Effective From:** `18.07.2026` (`2026-07-18`)

---

## 3. Semester Mapping
The five imported academic semesters map to PSTU CSE degree levels as follows:
| Semester | Academic Level | Batch / Session | Academic Year | Status | Start Date | End Date |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **4th Semester** | Level-2, Semester-II | 2023–2024 | 2025 | **Active (62 Students)** | 2026-06-23 | 2026-12-31 |
| **1st Semester** | Level-1, Semester-I | 2025–2026 | 2026 | Reference Baseline | 2026-03-10 | 2026-06-30 |
| **2nd Semester** | Level-1, Semester-II | 2024–2025 | 2026 | Reference Baseline | 2026-01-29 | 2026-06-30 |
| **6th Semester** | Level-3, Semester-II | 2022–2023 | 2025 | Reference Baseline | 2026-08-10 | 2026-12-31 |
| **7th Semester** | Level-4, Semester-I | 2021–2022 | 2025 | Reference Baseline | 2026-07-18 | 2026-12-31 |

> [!NOTE]
> The active 4th-semester student cohort comprises the 62 real students from the 2023–2024 cohort results. Older semesters exist in the database to model comprehensive physical and instructor occupancy schedules for dynamic conflict detection.

---

## 4. Timetable Period Specifications
The timetable strictly follows the 7 official PSTU academic periods with exact SQL Server `TIME(0)` values:
| Period | Start Time | End Time | Duration |
| :--- | :--- | :--- | :--- |
| **Period 1** | `09:00:00` | `09:40:00` | 40 mins |
| **Period 2** | `09:45:00` | `10:25:00` | 40 mins |
| **Period 3** | `10:30:00` | `11:10:00` | 40 mins |
| **Period 4** | `11:15:00` | `11:55:00` | 40 mins |
| **Period 5** | `12:00:00` | `12:40:00` | 40 mins |
| **Period 6** | `14:15:00` | `14:55:00` | 40 mins |
| **Period 7** | `15:00:00` | `15:40:00` | 40 mins |

---

## 5. Official CSE Classroom Inventory (5 Classrooms)
All legacy/mock classrooms (`Room 105`, `Room 204`, etc.) have been completely eliminated. The official inventory is:
1. **301** (`Academic Building`, Capacity: 60)
2. **302** (`Academic Building`, Capacity: 60)
3. **303** (`Academic Building`, Capacity: 60)
4. **501** (`Academic Building`, Capacity: 60)
5. **Virtual Classroom** (`Virtual Campus`, Capacity: 100)

---

## 6. Official CSE Laboratory Inventory (5 Laboratories)
All fake lab names (`Software Lab 1`, `Network Lab`, etc.) have been removed. The official inventory is:
1. **CIT Lab** (`CSE Building`, Capacity: 40)
2. **ACL Lab** (`CSE Building`, Capacity: 40)
3. **Mobile Lab** (`CSE Building`, Capacity: 40)
4. **Networking Lab** (`CSE Building`, Capacity: 40)
5. **DLD Lab** (`CSE Building`, Capacity: 40)

---

## 7. Shared / External Academic Resources (2 Resources + 1 Group)
The source routine assigns classes to facilities outside the official CSE departmental inventory:
- **PME Lab** (`Petroleum Building`, Capacity: 40) — Type: `Shared / External Resource`
- **Library 1st Floor** (`Central Library`, Capacity: 60) — Type: `Shared / External Resource`

> [!IMPORTANT]
> These shared resources are explicitly marked as:
> *"Source routine resource; not part of the official CSE classroom/lab inventory."*
> They exist purely to guarantee faithful execution of the published routine and conflict detection.

### Special Source Label: CR-303/501
- **CR-303/501** (`Academic Building`, Capacity: 60) — Type: `Shared / External Resource`
  - Modeled as a distinct resource allocation group representing the dual/alternative room allocation between Room 303 and Room 501. Preserved without arbitrary reduction to only 303 or only 501.

---

## 8. Teacher Abbreviation Mapping & CSE Faculty Roster
Every teacher in the routine photograph has been resolved using the official PSTU CSE faculty roster:
| Abbreviation | Full Name | Designation | Teacher ID | Department |
| :--- | :--- | :--- | :--- | :--- |
| **MB** / GMB | **Golam Md. Muradul Bashir** | Professor | **1** *(Reused)* | CSE |
| **MSZ** | Dr. Md. Samsuzzaman | Professor | 2 | CSE |
| **SM** | Sarna Majumder | Associate Professor | 3 | CSE |
| **SS** | Sajal Saha | Assistant Professor | 4 | CSE |
| **MS** | Manash Sarker | Assistant Professor | 5 | CSE |
| **AH** | Arpita Howlader | Assistant Professor | 6 | CSE |
| **MJI** / MJH | Mohammad Jamal Hossain | Professor | 7 | CSE |
| **MAM** | Dr. Md Abdul Masud | Professor | 8 | CSE |
| **CB** | Professor Chinmay Bepery | Professor | 9 | CSE |
| **MAR** | Md Atikur Rahaman | Professor | 10 | CSE |
| **MMR** | Md Mahbubur Rahman | Associate Professor | 11 | CSE |
| **MIS** | Moinul Islam Sayed | Assistant Professor | 12 | CSE |
| **FSM** | Dr. Farjana Sultana Mim | Lecturer | 13 | CSE |
| **MTS** | Muhtasim | Lecturer | 14 | CSE |
| **MBH** | Dr. Md. Belal Hossain | Professor | 15 | CSE |
| **MSR** | Dr. Muhammad Masudur Rahaman | Professor | 16 | CSE |
| **MP** | Mehetaj Parvine | Assistant Professor | 17 | CSE |
| **DKH** | Dr. Khokon Hossen | Professor | 18 | CSE |
| **ORC** | Prof. Dr. Olly Roy Chowdhury | Professor | 19 | CSE |
| **HT** | Humaira Takia | Associate Professor | 20 | CSE |
| **SMI** / SMT | Dr. S.M. Taohidul Islam | Professor | 21 | CSE |
| **NR** | Md. Naimur Rahman | Professor | 22 | CSE |
| **MBR** | Md. Monibor Rahman | Assistant Professor | 23 | CSE |
| **MMRa** | Muhammad Masud Rana | Assistant Professor | 24 | CSE |
| **AES** | Ashique-E-Elahi Sadi | Assistant Professor | 25 | CSE |
| **AAJ** | Abdullah Al Jaid Jim | Lecturer | 26 | CSE |

---

## 9. External Teacher Handling
Non-CSE teachers are assigned to `DepartmentId = 2` (`EXT`: External Academic Departments) rather than polluting the CSE faculty table:
| Abbreviation | Full Name | Academic Title / Role | Teacher ID | User ID |
| :--- | :--- | :--- | :--- | :--- |
| **BDZ** | **Prof. Dr. Badiuzzaman** | Professor (External) | 27 | 90 |
| **ABK** | **Professor Abul Basher Khan** | Professor (External) | **28** | **91** |
| **DNI** | **Professor Dr. Md. Nizam Uddin** | Professor (External) | 29 | 92 |
| **MSI** | **Professor Dr. Md. Shahidul Islam** | Professor (External) | 30 | 93 |
| **PEA** | **PEA [UNRESOLVED SOURCE ABBREVIATION]** | External Instructor | 31 | 94 |

> [!IMPORTANT]
> **ABK is strictly verified as Professor Abul Basher Khan.** Previous speculative expansions (e.g. Abdul Khair Khan) are completely excluded.

---

## 10. Course Normalization Rules
Applied according to the official PSTU CSE syllabus:
1. **`FFF-321`** normalized to **`EEE-321`** (*Digital Electronics and Pulse Techniques*, 3.0 credits).
2. **`FFF-322`** normalized to **`EEE-322`** (*Digital Electronics and Pulse Techniques Sessional*, 0.75 credits).
3. Visual **`SMZ`** normalized to **`MSZ`** (*Dr. Md. Samsuzzaman*).
4. Low-resolution CHE-111 co-teacher **`PEA`** preserved as **`PEA [UNRESOLVED SOURCE ABBREVIATION]`** without guessing.

---

## 11. Imported Routine Structure
A total of **127 non-empty class periods** were imported across all five semesters:
- **Sunday:** 24 classes
- **Monday:** 27 classes
- **Tuesday:** 19 classes
- **Wednesday:** 27 classes
- **Thursday:** 30 classes

### Semester Breakdown:
- **1st Semester (Library 1st floor):** 26 classes
- **2nd Semester (CR-301):** 23 classes
- **4th Semester (PME Lab):** 27 classes
- **6th Semester (CR-303/501):** 30 classes
- **7th Semester (CR-302):** 21 classes

### Group Semantics:
Academic practical groups (`GA`, `GB`, `GC`) are preserved as `ClassGroup = 'Group A'`, `'Group B'`, `'Group C'`. They are distinct class divisions within the same course offering and semester, without creating artificial separate courses or semesters.

---

## 12. Known Ambiguities & Source Lineage
1. **CR-303/501:** Physical allocation between Room 303 and 501 was published jointly in the source image. Preserved under `SourceRoomLabel = 'CR-303/501'` and linked to Room ID 13.
2. **PEA [UNRESOLVED SOURCE ABBREVIATION]:** Appears as co-instructor for `CHE-111` on Thursday P6. Preserved as unresolved external instructor for manual academic review.

---

## 13. Reset and Reseed Instructions
The seed script is fully idempotent:
```bash
# Execute SQL Server authoritative seed
sqlcmd -S localhost -d CampusSyncDB -E -C -i database/06_seed_data.sql

# Execute automated validation audit
sqlcmd -S localhost -d CampusSyncDB -E -C -i database/10_pstu_cse_validation.sql

# Execute database integrity diagnostics
sqlcmd -S localhost -d CampusSyncDB -E -C -i database/09_integrity_checks.sql
```

---

## 14. Validation Results Summary
- **Official Classrooms:** 5 / 5 (PASS)
- **Official CSE Labs:** 5 / 5 (PASS)
- **Shared / External Resources:** 2 / 2 (PASS)
- **Room Allocation Groups:** 1 / 1 (PASS)
- **Total Resources:** 13 / 13 (PASS)
- **Total Semesters:** 5 / 5 (PASS)
- **Total Courses:** 47 / 47 (PASS)
- **4th-Semester Active Cohort:** 62 / 62 Students (PASS)
- **Baseline Schedules:** 127 / 127 (PASS)
- **Murad Sir Teacher ID:** 1 (Reused, PASS)
- **ABK Expansion:** Professor Abul Basher Khan (PASS)
- **Duplicate Records:** 0 (PASS)
- **Orphan / Broken Foreign Keys:** 0 (PASS)
- **Database Integrity Diagnostics:** 24 / 24 Checks Passed (PASS)
