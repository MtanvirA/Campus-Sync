# PSTU CSE Demo Dataset Documentation
**Campus Sync Academic Identity & Seed Data**

---

## 1. Dataset Purpose
This document specifies the authentic academic dataset seeded into **Campus Sync** representing the Department of Computer Science and Engineering (CSE) at Patuakhali Science and Technology University (PSTU). It completely replaces all legacy mock/fictitious academic identities (such as demo names, placeholder teacher profiles, synthetic course catalogs, and fictitious student rosters) with realistic, source-derived academic records for demonstration and evaluation.

> [!IMPORTANT]
> This dataset establishes the baseline academic identity layer (Department, Semester, Teachers, Students, Courses, and Enrollments). **Class timetables, weekly routine slots, room schedules, schedule confirmation workflows, and classroom reservations have NOT been implemented yet** and are strictly scheduled for the subsequent demonstration routine phase.

---

## 2. Department & Institution
- **Institution:** Patuakhali Science and Technology University
- **Abbreviation:** PSTU
- **Faculty / Department:** Faculty of Computer Science and Engineering (CSE)
- **Short Name:** CSE
- **Department ID:** `1`
- **Department Code:** `CSE`

---

## 3. Active Academic Semester / Context
- **Level:** 2
- **Semester:** 2 (Semester-II)
- **Academic Context:** 4th Semester, B.Sc. Engineering in CSE
- **Cohort Session:** 2023–2024
- **Semester Code:** `L2S2-2026`
- **Sections:**
  - `Section A`: Roll numbers `2302002` through `2302039` (31 Students)
  - `Section B`: Roll numbers `2302041` through `2302076` (31 Students)
  - **Class Representatives:**
    - Section A: **KAZI TANVIR AHAMED** (Roll: `2302014`, Registration: `11792`, Email: `2302014@student.pstu.ac.bd`)
    - Section B: **SHAKHAR MONDOL** (Roll: `2302041`, Registration: `11819`, Email: `2302041@student.pstu.ac.bd`)

---

## 4. Active Courses (Level-2 Semester-II)
All 10 courses active in this demonstration dataset match the official PSTU B.Sc. Engineering (CSE) Level-2 Semester-II syllabus:

| # | Course Code | Course Title | Credit Hours | Type | Department |
|---|-------------|--------------|--------------|------|------------|
| 1 | **CCE 221** | Digital Logic Design | 3.0 | Theory | CSE |
| 2 | **CCE 222** | Digital Logic Design Sessional | 1.5 | Sessional | CSE |
| 3 | **CCE 223** | Database System | 3.0 | Theory | CSE |
| 4 | **CCE 224** | Database System Sessional | 1.5 | Sessional | CSE |
| 5 | **AES 221** | Government and Economics | 3.0 | Theory | CSE |
| 6 | **MAT 221** | Mathematics-IV | 3.0 | Theory | CSE |
| 7 | **CIT 220** | Web Programming Project | 1.5 | Sessional / Project | CSE |
| 8 | **CIT 221** | Information System Analysis and Design | 3.0 | Theory | CSE |
| 9 | **CIT 222** | Information System Analysis and Design Sessional | 1.5 | Sessional | CSE |
| 10 | **CIT 224** | Computer Programming Contest-II | 0.0 | Non-Credit / Contest | CSE |

*Total Active Courses:* **10** (7 Theory/Sessional credit courses + 1 Project + 1 Non-Credit Contest).

---

## 5. Faculty Members (26 CSE Teachers)
All 26 faculty members listed below are derived from the official PSTU CSE faculty records. Golam Md. Muradul Bashir has been assigned a distinct Teacher ID as requested.

| Teacher ID | User ID | Name | Designation | Official Demo Email |
|------------|---------|------|-------------|---------------------|
| **1** | 2 | **Golam Md. Muradul Bashir** | Professor | `muradul.bashir@pstu.ac.bd` |
| **2** | 3 | Dr. Md. Samsuzzaman | Professor | `samsuzzaman@pstu.ac.bd` |
| **3** | 4 | Sarna Majumder | Associate Professor | `sarna.majumder@pstu.ac.bd` |
| **4** | 5 | Sajal Saha | Assistant Professor | `sajal.saha@pstu.ac.bd` |
| **5** | 6 | Manash Sarker | Assistant Professor | `manash.sarker@pstu.ac.bd` |
| **6** | 7 | Arpita Howlader | Assistant Professor | `arpita.howlader@pstu.ac.bd` |
| **7** | 8 | Mohammad Jamal Hossain | Professor | `jamal.hossain@pstu.ac.bd` |
| **8** | 9 | Dr. Md Abdul Masud | Professor | `abdul.masud@pstu.ac.bd` |
| **9** | 10 | Professor Chinmay Bepery | Professor | `chinmay.bepery@pstu.ac.bd` |
| **10** | 11 | Md Atikur Rahaman | Professor | `atikur.rahaman@pstu.ac.bd` |
| **11** | 12 | Md Mahbubur Rahman | Associate Professor | `mahbubur.rahman@pstu.ac.bd` |
| **12** | 13 | Moinul Islam Sayed | Assistant Professor | `moinul.sayed@pstu.ac.bd` |
| **13** | 14 | Dr. Farjana Sultana Mim | Lecturer | `farjana.mim@pstu.ac.bd` |
| **14** | 15 | Muhtasim | Lecturer | `muhtasim@pstu.ac.bd` |
| **15** | 16 | Dr. Md. Belal Hossain | Professor | `belal.hossain@pstu.ac.bd` |
| **16** | 17 | Dr. Muhammad Masudur Rahaman | Professor | `masudur.rahaman@pstu.ac.bd` |
| **17** | 18 | Mehetaj Parvine | Assistant Professor | `mehetaj.parvine@pstu.ac.bd` |
| **18** | 19 | Dr. Khokon Hossen | Professor | `khokon.hossen@pstu.ac.bd` |
| **19** | 20 | Prof. Dr. Olly Roy Chowdhury | Professor | `olly.chowdhury@pstu.ac.bd` |
| **20** | 21 | Humaira Takia | Associate Professor | `humaira.takia@pstu.ac.bd` |
| **21** | 22 | Dr. S.M. Taohidul Islam | Professor | `taohidul.islam@pstu.ac.bd` |
| **22** | 23 | Md. Naimur Rahman | Professor | `naimur.rahman@pstu.ac.bd` |
| **23** | 24 | Md. Monibor Rahman | Assistant Professor | `monibor.rahman@pstu.ac.bd` |
| **24** | 25 | Muhammad Masud Rana | Assistant Professor | `masud.rana@pstu.ac.bd` |
| **25** | 26 | Ashique-E-Elahi Sadi | Assistant Professor | `ashique.sadi@pstu.ac.bd` |
| **26** | 27 | Abdullah Al Jaid Jim | Lecturer | `abdullah.jim@pstu.ac.bd` |

---

## 6. Murad Sir: Assigned Teacher ID
- **Full Name:** Golam Md. Muradul Bashir
- **Teacher ID:** `1`
- **User ID:** `2`
- **Employee ID:** `T-001`
- **Designation:** Professor
- **Department:** Faculty of Computer Science and Engineering (ID: `1`)
- **Email:** `muradul.bashir@pstu.ac.bd`
- **System Availability:** Fully selectable in Admin Teacher Management, Course Offering allocations, Teacher Selector dropdowns, Schedule pages, and Course Workspaces.

---

## 7. Administrator Account: Tanvir
- **Name:** Tanvir
- **User ID:** `1`
- **Role:** `Administrator`
- **Email:** `tanvir@admin.pstu.ac.bd`
- **Department:** CSE (ID: `1`)
- **Status:** Seeded into database and verified across Identity tables and frontend authentication.

---

## 8. Student Cohort (62 Active Students, 2023–2024 Session)
The 62 students below represent the 2023–2024 cohort progressing to Level-2 Semester-II (4th Semester). Derived from the official PSTU 3rd-Semester Examination results (January–June 2025). Older roll cohorts (`220xxx`) were strictly excluded. Students with "Conditional Passed" status remain fully enrolled members of the active semester cohort.

| Student ID | User ID | Roll No (Student Facing ID) | Full Name | Registration No | Section | Email |
|------------|---------|-----------------------------|-----------|-----------------|---------|-------|
| 1 | 28 | **2302002** | SAJIB AHMED | 11780 | A | `2302002@student.pstu.ac.bd` |
| 2 | 29 | **2302004** | MD. MAHAFUZ AHMED | 11782 | A | `2302004@student.pstu.ac.bd` |
| 3 | 30 | **2302005** | ARONYO BARAL | 11783 | A | `2302005@student.pstu.ac.bd` |
| 4 | 31 | **2302006** | MD. REHAN ISLAM | 11784 | A | `2302006@student.pstu.ac.bd` |
| 5 | 32 | **2302007** | MD. SELIM HOSSAIN | 11785 | A | `2302007@student.pstu.ac.bd` |
| 6 | 33 | **2302008** | MD. LEON ISLAM | 11786 | A | `2302008@student.pstu.ac.bd` |
| 7 | 34 | **2302010** | SADNAN ISLAM SAMIN | 11788 | A | `2302010@student.pstu.ac.bd` |
| 8 | 35 | **2302011** | A.A. KAFE | 11789 | A | `2302011@student.pstu.ac.bd` |
| 9 | 36 | **2302013** | AFSANA AFRIN RUPA | 11791 | A | `2302013@student.pstu.ac.bd` |
| 10 | 37 | **2302014** | KAZI TANVIR AHAMED *(CR)* | 11792 | A | `2302014@student.pstu.ac.bd` |
| 11 | 38 | **2302015** | MD. ABDULLAH | 11793 | A | `2302015@student.pstu.ac.bd` |
| 12 | 39 | **2302016** | HIND BISWAS | 11794 | A | `2302016@student.pstu.ac.bd` |
| 13 | 40 | **2302017** | MD. ABRAR MAHIR | 11795 | A | `2302017@student.pstu.ac.bd` |
| 14 | 41 | **2302018** | MIRAJUL ALAM SANI | 11796 | A | `2302018@student.pstu.ac.bd` |
| 15 | 42 | **2302019** | FAOZIA ABIDA NIMMI | 11797 | A | `2302019@student.pstu.ac.bd` |
| 16 | 43 | **2302020** | MEHERUNNESSA LABONI | 11798 | A | `2302020@student.pstu.ac.bd` |
| 17 | 44 | **2302021** | ZIHAD HOSSEN JOY | 11799 | A | `2302021@student.pstu.ac.bd` |
| 18 | 45 | **2302022** | ARPITA DAS | 11800 | A | `2302022@student.pstu.ac.bd` |
| 19 | 46 | **2302023** | NYMATUL JANNAT NISHU | 11801 | A | `2302023@student.pstu.ac.bd` |
| 20 | 47 | **2302025** | M. TANVIR KABIR | 11803 | A | `2302025@student.pstu.ac.bd` |
| 21 | 48 | **2302026** | MD. HASIBUR RAHMAN | 11804 | A | `2302026@student.pstu.ac.bd` |
| 22 | 49 | **2302027** | PRIYANTO DEBNATH | 11805 | A | `2302027@student.pstu.ac.bd` |
| 23 | 50 | **2302029** | NAJMUL | 11807 | A | `2302029@student.pstu.ac.bd` |
| 24 | 51 | **2302031** | TANVIR AHMED | 11809 | A | `2302031@student.pstu.ac.bd` |
| 25 | 52 | **2302032** | SHUBRATO CHANDRA DASH | 11810 | A | `2302032@student.pstu.ac.bd` |
| 26 | 53 | **2302033** | MOST. MIM | 11811 | A | `2302033@student.pstu.ac.bd` |
| 27 | 54 | **2302034** | MD. TAWHID HASAN | 11812 | A | `2302034@student.pstu.ac.bd` |
| 28 | 55 | **2302035** | MD. SHAMIM | 11813 | A | `2302035@student.pstu.ac.bd` |
| 29 | 56 | **2302036** | MD. AMINUL ISLAM AKIB | 11814 | A | `2302036@student.pstu.ac.bd` |
| 30 | 57 | **2302038** | ROWNAK ISLAM NABIL | 11816 | A | `2302038@student.pstu.ac.bd` |
| 31 | 58 | **2302039** | JAYED AHMED SAIF | 11817 | A | `2302039@student.pstu.ac.bd` |
| 32 | 59 | **2302041** | SHAKHAR MONDOL *(CR)* | 11819 | B | `2302041@student.pstu.ac.bd` |
| 33 | 60 | **2302042** | PRODIP HORE | 11820 | B | `2302042@student.pstu.ac.bd` |
| 34 | 61 | **2302043** | TANZIL AHMED | 11821 | B | `2302043@student.pstu.ac.bd` |
| 35 | 62 | **2302045** | TONMOY DATTA TOPU | 11823 | B | `2302045@student.pstu.ac.bd` |
| 36 | 63 | **2302046** | TANMAY CHANDRA SHARMA | 11824 | B | `2302046@student.pstu.ac.bd` |
| 37 | 64 | **2302047** | SAJIB BOSU | 11825 | B | `2302047@student.pstu.ac.bd` |
| 38 | 65 | **2302048** | MONDIRA BISWAS | 11826 | B | `2302048@student.pstu.ac.bd` |
| 39 | 66 | **2302049** | TANVIR ISHRAK | 11827 | B | `2302049@student.pstu.ac.bd` |
| 40 | 67 | **2302050** | AHNAF TAHMID | 11828 | B | `2302050@student.pstu.ac.bd` |
| 41 | 68 | **2302051** | MD. TASNIMUL HASAN | 11829 | B | `2302051@student.pstu.ac.bd` |
| 42 | 69 | **2302052** | MD. SHAFIUL AZAM | 11830 | B | `2302052@student.pstu.ac.bd` |
| 43 | 70 | **2302053** | A. F. NAFI | 11831 | B | `2302053@student.pstu.ac.bd` |
| 44 | 71 | **2302054** | SM ARIFUZZAMAN | 11832 | B | `2302054@student.pstu.ac.bd` |
| 45 | 72 | **2302055** | AFSIA TASNIM | 11833 | B | `2302055@student.pstu.ac.bd` |
| 46 | 73 | **2302056** | MD SAKIBUL ISLAM SHOVON | 11834 | B | `2302056@student.pstu.ac.bd` |
| 47 | 74 | **2302057** | FATIN ILHAM | 11835 | B | `2302057@student.pstu.ac.bd` |
| 48 | 75 | **2302059** | ADITI GAIN | 11837 | B | `2302059@student.pstu.ac.bd` |
| 49 | 76 | **2302061** | MAHMUD FAISAL FAHAD | 11839 | B | `2302061@student.pstu.ac.bd` |
| 50 | 77 | **2302062** | MD. MAMUN | 11840 | B | `2302062@student.pstu.ac.bd` |
| 51 | 78 | **2302064** | SHAHRIAR HOSSAIN | 11842 | B | `2302064@student.pstu.ac.bd` |
| 52 | 79 | **2302065** | MD. MAHADI HASSAN | 11843 | B | `2302065@student.pstu.ac.bd` |
| 53 | 80 | **2302066** | MD. MUSTAKIN HOSSEN | 11844 | B | `2302066@student.pstu.ac.bd` |
| 54 | 81 | **2302067** | ASIF MD. IQBAL SOURAV | 11845 | B | `2302067@student.pstu.ac.bd` |
| 55 | 82 | **2302068** | MD. TANVIR ANJUM | 11846 | B | `2302068@student.pstu.ac.bd` |
| 56 | 83 | **2302069** | ASHIKUR RAHMAN | 11847 | B | `2302069@student.pstu.ac.bd` |
| 57 | 84 | **2302070** | MD. RAFY HOSSAIN | 11848 | B | `2302070@student.pstu.ac.bd` |
| 58 | 85 | **2302071** | TOHA TALUKDER | 11849 | B | `2302071@student.pstu.ac.bd` |
| 59 | 86 | **2302072** | MD. AZIZUR RAHAMAN | 11850 | B | `2302072@student.pstu.ac.bd` |
| 60 | 87 | **2302073** | AMRAN HOSSAIN | 12131 | B | `2302073@student.pstu.ac.bd` |
| 61 | 88 | **2302075** | YOUNUS AHMAD RONO | 12014 | B | `2302075@student.pstu.ac.bd` |
| 62 | 89 | **2302076** | TAHSIN BABU | 12136 | B | `2302076@student.pstu.ac.bd` |

---

## 9. Demo Account Credentials Convention
In accordance with local development security practices, all seeded accounts use the standardized development password hash:

- **Password (Development / Demo):** `CampusSync2026!#`
- **Key Demo Accounts:**
  - **Administrator:** `tanvir@admin.pstu.ac.bd`
  - **Teacher (Murad Sir):** `muradul.bashir@pstu.ac.bd`
  - **Student (Section A):** `2302002@student.pstu.ac.bd`
  - **Class Representative (Section A CR):** `2302014@student.pstu.ac.bd`
  - **Class Representative (Section B CR):** `2302041@student.pstu.ac.bd`
- **Documentation Reference:** Banner documented in `start-campus-sync.bat` and `frontend/js/mock-data.js`.

---

## 10. Data Source Notes: Source-Derived vs Application-Generated

### Source-Derived Data (Official PSTU Records)
1. **Teacher Profiles:** The 26 faculty member names and designations match the official PSTU Faculty of Computer Science and Engineering roster.
2. **Active Curriculum:** The 10 Level-2 Semester-II courses match the official PSTU B.Sc. Engineering (CSE) curriculum.
3. **Student Identity Roster:** The 62 student roll numbers, names, and university registration numbers are directly extracted from the official PSTU B.Sc. Engg. (CSE) 3rd Semester Final Examination Results (Session 2023–2024).

### Application-Generated Demo Data
1. **Teacher Demo Emails:** Derived using the standard institutional format (`<firstname>.<lastname>@pstu.ac.bd`).
2. **Student Demo Emails:** Derived using the institutional roll format (`<roll>@student.pstu.ac.bd`).
3. **Course Offerings & Teacher Allocations:**
   > [!NOTE]
   > *"Demo assignment for Campus Sync demonstration; not official PSTU teaching allocation."*
   > Course offerings for Sections A and B and initial teacher associations exist purely to enable system workflow validation and UI interactions.

---

## 11. Seed & Reset Instructions

To apply or reset this dataset on any environment running SQL Server:

1. **Verify Database Connection:**
   Ensure SQL Server is running locally and database `CampusSyncDB` exists.
2. **Execute Authoritative Seed Script:**
   ```powershell
   sqlcmd -S localhost -d CampusSyncDB -E -i database/06_seed_data.sql
   ```
3. **Run Integrity Check Audit:**
   ```powershell
   sqlcmd -S localhost -d CampusSyncDB -E -i database/09_integrity_checks.sql
   ```
4. **Run Automated Test Suite:**
   ```powershell
   dotnet test -f net10.0 backend/CampusSync.Tests
   ```

---

## 12. Verification & Audit Results
- **Teachers inserted:** 26 (All 26 CSE faculty members present)
- **Students inserted:** 62 (All 62 23xxxx cohort members present)
- **Active 4th-semester courses inserted:** 10
- **Total Course Offerings:** 20 (10 for Section A, 10 for Section B)
- **Total Course Enrollments:** 620 (all 62 students enrolled across 10 courses)
- **Murad Sir Teacher ID:** `1` (Unique, linked to User ID `2`)
- **Tanvir Administrator Account:** `tanvir@admin.pstu.ac.bd` (User ID `1`, Administrator role)
- **Integrity Checks:** 24 out of 24 automated checks passed with 0 violations.
- **Backend Test Suite:** 140 out of 140 tests passed.
