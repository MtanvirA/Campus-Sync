# Campus Sync — Reporting Metric Calculations & Formulas

This document provides formal definitions, database source tables, filtering criteria, and calculation logic for all lightweight analytical metrics exposed via `IReportingService` and the `AdminController` endpoints (`/Admin/ReportSummary`, `/Admin/ReportScheduleUtilization`, `/Admin/ReportRoomUtilization`, `/Admin/ReportConfirmationRate`, `/Admin/ReportReleasedSlots`, `/Admin/ReportCourseEnrollments`).

---

## 1. Schedule Utilization Rate

- **Metric Name:** `OverallScheduleUtilizationPercentage`
- **Meaning:** Measures the proportion of weekly physical room capacity actively scheduled for classes across all verified class offerings.
- **Source Tables:**
  - `dbo.Rooms` (Active physical classrooms and laboratories)
  - `dbo.TimeSlots` (Configured daily period slots, e.g. 5 slots/day)
  - `dbo.ClassSchedules` (Verified recurring weekly scheduled allocations)
- **Calculation Logic:**
  $$\text{Total Available Slot Capacity} = \text{Count of Active Rooms} \times \text{Count of Time Slots} \times \text{Teaching Days per Week (5)}$$
  $$\text{Scheduled Slots} = \text{Count of Verified Records in } \texttt{dbo.ClassSchedules}$$
  $$\text{Schedule Utilization Rate (\%)} = \left(\frac{\text{Scheduled Slots}}{\text{Total Available Slot Capacity}}\right) \times 100$$
- **Important Filters:**
  - `Rooms.IsAvailable = 1`
  - `ClassSchedules.IsVerified = 1`
  - Teaching days: Monday (1) through Friday (5).

---

## 2. Room & Laboratory Utilization

- **Metric Name:** `RoomUtilizationPercentage` (per room and aggregate)
- **Meaning:** Quantifies how many times per week each individual classroom or computing lab is engaged for teaching.
- **Source Tables:**
  - `dbo.Rooms`
  - `dbo.ClassSchedules`
- **Calculation Logic:**
  $$\text{Room Total Available Weekly Slots} = \text{Count of Time Slots} \times 5$$
  $$\text{Room Scheduled Slots} = \text{Count of } \texttt{ClassSchedules} \text{ where } \texttt{RoomId} = R.\texttt{RoomId}$$
  $$\text{Room Utilization (\%)} = \left(\frac{\text{Room Scheduled Slots}}{\text{Room Total Available Weekly Slots}}\right) \times 100$$
- **Important Filters:**
  - `ClassSchedules.IsVerified = 1`
  - Grouped by `RoomId`, `RoomNumber`, `Building`, and `Type` (`Classroom` vs `Laboratory`).

---

## 3. Teacher Confirmation Rate

- **Metric Name:** `ConfirmationRatePercentage`
- **Meaning:** Tracks teacher compliance with the pre-class dynamic schedule confirmation requirement (BR-01) across all scheduled classes requiring confirmation for a specified date or date range.
- **Source Tables:**
  - `dbo.ClassConfirmations`
  - `dbo.ClassSchedules`
- **Calculation Logic:**
  $$\text{Confirmation Rate (\%)} = \left(\frac{\text{Total Confirmed Classes}}{\text{Total Required Confirmations}}\right) \times 100$$
- **Category Breakdown:**
  - **Confirmed:** `ConfirmationStatus = 'Confirmed'`
  - **Declined (Self-Released):** `ConfirmationStatus = 'Declined'`
  - **AutoReleased (Expired at 9:00 PM cutoff):** `ConfirmationStatus = 'AutoReleased'`
  - **Pending:** `ConfirmationStatus = 'Pending'`
- **Important Filters:**
  - Filtered by `ClassDate` (or date range) and active semester.

---

## 4. Released Slot & Reallocation Efficiency

- **Metric Name:** `ReleasedSlotReallocationRate`
- **Meaning:** Evaluates how effectively unused, declined, or auto-released schedule slots are re-allocated to other teachers through the First-Come, First-Served reservation engine (BR-04, BR-07).
- **Source Tables:**
  - `dbo.ClassConfirmations` (`ConfirmationStatus IN ('Declined', 'AutoReleased')`)
  - `dbo.SlotReservations` (`ReservationStatus IN ('Pending', 'Reserved')`)
- **Calculation Logic:**
  $$\text{Total Released Slots} = \text{Count of Confirmations with Status 'Declined' or 'AutoReleased'}$$
  $$\text{Total Reserved Slots} = \text{Count of Active Reservations where } \texttt{OriginalScheduleId} = \texttt{ScheduleId} \text{ and } \texttt{ClassDate} = C.\texttt{ClassDate}$$
  $$\text{Reallocation Rate (\%)} = \left(\frac{\text{Total Reserved Slots}}{\text{Total Released Slots}}\right) \times 100$$
- **Important Filters:**
  - Filtered by `ClassDate` (or active semester range).

---

## 5. Course & Section Enrollment Density

- **Metric Name:** `AverageSectionEnrollment` / `EnrollmentCount`
- **Meaning:** Tracks student distribution across course sections to verify section capacity and enrollment balance.
- **Source Tables:**
  - `dbo.Courses`
  - `dbo.Sections`
  - `dbo.CourseOfferings`
  - `dbo.CourseEnrollments`
- **Calculation Logic:**
  $$\text{Enrolled Students} = \text{Count of Active Enrollments in } \texttt{dbo.CourseEnrollments}$$
  $$\text{Enrollment Density (\%)} = \left(\frac{\text{Enrolled Students}}{\text{Section Capacity}}\right) \times 100$$
- **Important Filters:**
  - `CourseEnrollments.Status = 'Active'`
  - `CourseOfferings.IsActive = 1`
  - `CourseOfferings.SemesterId = ActiveSemester.SemesterId`

---

## 6. System Summary & Audit Activity

- **Metric Name:** System Health Overview
- **Meaning:** High-level overview of core entities, total historical audit volume, and audit retention compliance status.
- **Source Tables:**
  - `dbo.AspNetUsers`, `dbo.Students`, `dbo.Teachers`, `dbo.Courses`, `dbo.Sections`, `dbo.Rooms`, `dbo.AuditLogs`.
- **Calculation Logic:**
  $$\text{Total Audit Events} = \text{Count of records in } \texttt{dbo.AuditLogs}$$
  $$\text{Oldest Audit Event} = \min(\texttt{AuditLogs.Timestamp})$$
  $$\text{Retention Compliance (BR-15)} = \text{True if all records from current academic year are intact.}$$
