# Campus Sync — Entity Framework Core 8 Mapping Plan
**Phase 2B: Architectural Specification for ASP.NET Core MVC + EF Core Integration**  
**Department of Computer Science and Engineering, Patuakhali Science and Technology University (PSTU)**

---

## 1. Overview & Architectural Principles

This document specifies the forward-compatible mapping between the normalized Microsoft SQL Server database schema (`CampusSyncDB`) and the future **Entity Framework Core 8** object model in ASP.NET Core. 

### Key Architectural Guidelines
1. **ASP.NET Core Identity Integration**:
   - The `Users` table maps directly to `IdentityUser<int>` (Primary key: `int Id` mapped to column `UserId`).
   - Authentication, password hashing, and token generation will be handled by Identity, while `Users` acts as the domain representation.
2. **Explicit Foreign Key Properties**:
   - Every relationship includes both the foreign key scalar property (e.g., `public int DepartmentId { get; set; }`) and the reference navigation property (e.g., `public Department Department { get; set; } = null!;`).
3. **C# Enumerations**:
   - Status strings constrained by SQL Server CHECK constraints map directly to strongly-typed C# enums (stored as strings via EF Core `HasConversion<string>()`).
4. **Temporal & Chronological Precision**:
   - SQL Server `DATE` maps to `DateOnly` (.NET 8).
   - SQL Server `TIME(0)` maps to `TimeOnly` (.NET 8).
   - SQL Server `DATETIME2(3)` maps to `DateTime` with UTC values.
5. **No Blind Cascades**:
   - Cascade delete is isolated strictly to composition relationships (e.g., deleting a CourseOffering deletes its resources). Deleting a user or instructor triggers `DeleteBehavior.Restrict` or `DeleteBehavior.SetNull` to preserve academic schedules and historical audit logs.

---

## 2. Comprehensive Entity Mapping Catalog

### 2.1 Core Identity & Profiles

| SQL Table | C# Entity Class | Primary Key | Navigation Properties | Enums / Status Types | EF Core Special Configuration |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Users`** | `ApplicationUser` (inherits `IdentityUser<int>`) | `int UserId` | • `Teacher? TeacherProfile`<br>• `Student? StudentProfile`<br>• `ICollection<Notice> AuthoredNotices`<br>• `ICollection<Notification> Notifications`<br>• `ICollection<AuditLog> AuditLogs` | `UserRole` (`Admin`, `Teacher`, `Student`, `CR`) | `b.ToTable("Users");`<br>`b.Property(u => u.Role).HasConversion<string>();`<br>`b.HasIndex(u => u.Email).IsUnique();` |
| **`Teachers`** | `Teacher` | `int TeacherId` | • `ApplicationUser User`<br>• `Department Department`<br>• `ICollection<CourseOffering> PrimaryOfferings`<br>• `ICollection<ClassSchedule> RoutineSchedules`<br>• `ICollection<ClassConfirmation> Confirmations`<br>• `ICollection<SlotReservation> Reservations` | `TeacherStatus` (`Active`, `OnLeave`, `Retired`) | `b.HasOne(t => t.User).WithOne(u => u.TeacherProfile).HasForeignKey<Teacher>(t => t.UserId).OnDelete(DeleteBehavior.Cascade);` |
| **`Students`** | `Student` | `int StudentId` | • `ApplicationUser User`<br>• `Department Department`<br>• `Semester Semester`<br>• `Section Section`<br>• `ICollection<CourseEnrollment> Enrollments`<br>• `ICollection<AssignmentSubmission> Submissions`<br>• `ICollection<AssignmentExtension> Extensions` | `StudentStatus` (`Active`, `Inactive`, `Graduated`, `Suspended`) | `b.HasOne(s => s.User).WithOne(u => u.StudentProfile).HasForeignKey<Student>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);`<br>`b.HasIndex(s => s.StudentIdNumber).IsUnique();` |

---

### 2.2 Academic Organization & Infrastructure

| SQL Table | C# Entity Class | Primary Key | Navigation Properties | Enums / Status Types | EF Core Special Configuration |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Departments`** | `Department` | `int DepartmentId` | • `ApplicationUser? HeadOfDepartment`<br>• `ICollection<Section> Sections`<br>• `ICollection<Course> Courses`<br>• `ICollection<Teacher> Teachers`<br>• `ICollection<Student> Students` | — | `b.HasIndex(d => d.Code).IsUnique();`<br>`b.HasOne(d => d.HeadOfDepartment).WithMany().HasForeignKey(d => d.HeadOfDepartmentUserId).OnDelete(DeleteBehavior.SetNull);` |
| **`Semesters`** | `Semester` | `int SemesterId` | • `ICollection<Section> Sections`<br>• `ICollection<CourseOffering> CourseOfferings` | — | `b.Property(s => s.StartDate).HasConversion<DateOnly>();`<br>`b.Property(s => s.EndDate).HasConversion<DateOnly>();`<br>`b.HasIndex(s => new { s.Batch, s.SemesterNumber, s.AcademicYear }).IsUnique();` |
| **`Sections`** | `Section` | `int SectionId` | • `Department Department`<br>• `Semester Semester`<br>• `ApplicationUser? ClassRepresentative`<br>• `ICollection<Student> Students`<br>• `ICollection<CourseOffering> Offerings` | — | `b.HasIndex(s => new { s.DepartmentId, s.SemesterId, s.SectionName }).IsUnique();`<br>`b.HasOne(s => s.ClassRepresentative).WithMany().HasForeignKey(s => s.ClassRepresentativeUserId).OnDelete(DeleteBehavior.SetNull);` |
| **`Rooms`** | `Room` | `int RoomId` | • `ICollection<ClassSchedule> RoutineSchedules`<br>• `ICollection<SlotReservation> Reservations` | `RoomType` (`Classroom`, `Laboratory`, `StudySpace`, `Auditorium`) | `b.HasIndex(r => r.RoomNumber).IsUnique();`<br>`b.Property(r => r.Type).HasConversion<string>();` |

---

### 2.3 Curriculum & Enrollments

| SQL Table | C# Entity Class | Primary Key | Navigation Properties | Enums / Status Types | EF Core Special Configuration |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Courses`** | `Course` | `int CourseId` | • `Department Department`<br>• `ICollection<CourseOffering> Offerings` | `CourseType` (`Theory`, `Sessional`) | `b.HasIndex(c => c.CourseCode).IsUnique();`<br>`b.Property(c => c.CourseType).HasConversion<string>();`<br>`b.Property(c => c.Credits).HasPrecision(3, 2);` |
| **`CourseOfferings`** | `CourseOffering` | `int OfferingId` | • `Course Course`<br>• `Semester Semester`<br>• `Section Section`<br>• `Teacher PrimaryTeacher`<br>• `ICollection<CourseEnrollment> Enrollments`<br>• `ICollection<ClassSchedule> RoutineSchedules`<br>• `ICollection<CourseResource> Resources`<br>• `ICollection<Assignment> Assignments` | — | `b.HasIndex(co => new { co.CourseId, co.SemesterId, co.SectionId }).IsUnique();`<br>`b.HasOne(co => co.PrimaryTeacher).WithMany(t => t.PrimaryOfferings).HasForeignKey(co => co.PrimaryTeacherId).OnDelete(DeleteBehavior.Restrict);` |
| **`CourseEnrollments`** | `CourseEnrollment` | `int EnrollmentId` | • `Student Student`<br>• `CourseOffering Offering` | `EnrollmentStatus` (`Enrolled`, `Dropped`, `Completed`) | `b.HasIndex(ce => new { ce.StudentId, ce.OfferingId }).IsUnique();`<br>`b.Property(ce => ce.Status).HasConversion<string>();` |

---

### 2.4 Scheduling & Dynamic Confirmation Engine

| SQL Table | C# Entity Class | Primary Key | Navigation Properties | Enums / Status Types | EF Core Special Configuration |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`TimeSlots`** | `TimeSlot` | `byte SlotNumber` | • `ICollection<ClassSchedule> Schedules`<br>• `ICollection<SlotReservation> Reservations` | — | `b.HasKey(ts => ts.SlotNumber);`<br>`b.Property(ts => ts.StartTime).HasConversion<TimeOnly>();`<br>`b.Property(ts => ts.EndTime).HasConversion<TimeOnly>();` |
| **`ClassSchedules`** | `ClassSchedule` | `int ScheduleId` | • `TimeSlot TimeSlot`<br>• `CourseOffering Offering`<br>• `Room Room`<br>• `Teacher Teacher`<br>• `ICollection<ClassConfirmation> Confirmations`<br>• `ICollection<SlotReservation> AssociatedReservations` | — | `b.HasIndex(cs => new { cs.DayOfWeek, cs.SlotNumber, cs.RoomId }).IsUnique();`<br>`b.HasIndex(cs => new { cs.DayOfWeek, cs.SlotNumber, cs.TeacherId }).IsUnique();` |
| **`ClassConfirmations`**| `ClassConfirmation`| `int ConfirmationId` | • `ClassSchedule Schedule`<br>• `Teacher Teacher` | `ConfirmationStatus` (`Pending`, `Confirmed`, `Declined`, `AutoReleased`) | `b.Property(cc => cc.ClassDate).HasConversion<DateOnly>();`<br>`b.Property(cc => cc.ConfirmationStatus).HasConversion<string>();`<br>`b.HasIndex(cc => new { cc.ScheduleId, cc.ClassDate }).IsUnique();` |
| **`SlotReservations`** | `SlotReservation` | `int ReservationId` | • `ClassSchedule OriginalSchedule`<br>• `TimeSlot TimeSlot`<br>• `Room Room`<br>• `Teacher ReservingTeacher`<br>• `CourseOffering TargetOffering` | `ReservationStatus` (`Pending`, `Reserved`, `Cancelled`, `Completed`) | `b.Property(sr => sr.ClassDate).HasConversion<DateOnly>();`<br>`b.Property(sr => sr.ReservationStatus).HasConversion<string>();`<br>`b.HasIndex(sr => new { sr.RoomId, sr.ClassDate, sr.SlotNumber }).HasFilter("[ReservationStatus] IN ('Pending', 'Reserved')").IsUnique();` |

---

### 2.5 Course Workspace & Learning Management

| SQL Table | C# Entity Class | Primary Key | Navigation Properties | Enums / Status Types | EF Core Special Configuration |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`CourseResources`** | `CourseResource` | `int ResourceId` | • `CourseOffering Offering`<br>• `ApplicationUser UploadedByUser` | — | `b.HasOne(cr => cr.Offering).WithMany(co => co.Resources).HasForeignKey(cr => cr.OfferingId).OnDelete(DeleteBehavior.Cascade);` |
| **`Notices`** | `Notice` | `int NoticeId` | • `Department? Department`<br>• `Semester? Semester`<br>• `Section? Section`<br>• `ApplicationUser AuthorUser` | `AudienceScope` (`All`, `Department`, `Semester`, `Section`) | `b.Property(n => n.AudienceScope).HasConversion<string>();` |
| **`Assignments`** | `Assignment` | `int AssignmentId` | • `CourseOffering Offering`<br>• `Teacher Teacher`<br>• `ICollection<AssignmentExtension> Extensions`<br>• `ICollection<AssignmentSubmission> Submissions` | — | `b.Property(a => a.MaxMarks).HasPrecision(5, 2);`<br>`b.HasOne(a => a.Offering).WithMany(co => co.Assignments).HasForeignKey(a => a.OfferingId).OnDelete(DeleteBehavior.Cascade);` |
| **`AssignmentExtensions`**| `AssignmentExtension`| `int ExtensionId` | • `Assignment Assignment`<br>• `Student Student`<br>• `Teacher GrantedByTeacher` | — | `b.HasIndex(ae => new { ae.AssignmentId, ae.StudentId }).IsUnique();` |
| **`AssignmentSubmissions`**| `AssignmentSubmission`| `int SubmissionId` | • `Assignment Assignment`<br>• `Student Student`<br>• `AssignmentExtension? Extension` | `SubmissionStatus` (`Submitted`, `Graded`, `Returned`) | `b.HasIndex(asub => new { asub.AssignmentId, asub.StudentId }).IsUnique();`<br>`b.Property(asub => asub.MarksAwarded).HasPrecision(5, 2);` |

---

### 2.6 Notifications & Audit Trail

| SQL Table | C# Entity Class | Primary Key | Navigation Properties | Enums / Status Types | EF Core Special Configuration |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`Notifications`** | `Notification` | `long NotificationId` | • `ApplicationUser RecipientUser` | `NotificationType` (`info`, `warning`, `success`, `danger`) | `b.Property(n => n.Type).HasConversion<string>();`<br>`b.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });` |
| **`AuditLogs`** | `AuditLog` | `long AuditLogId` | • `ApplicationUser? ActorUser` | `AuditCategory` (`Schedule`, `Reservation`, `Notice`, `Assignment`, `Resource`, `System`, `User/Admin`) | `b.HasOne(al => al.ActorUser).WithMany().HasForeignKey(al => al.ActorUserId).OnDelete(DeleteBehavior.SetNull);`<br>`b.HasIndex(al => al.Timestamp);` |

---

## 3. Database Views Mapping

EF Core 8 supports querying SQL Server views as keyless entity types:

```csharp
modelBuilder.Entity<AvailableReleasedSlot>(b =>
{
    b.HasNoKey();
    b.ToView("vw_AvailableReleasedSlots");
    b.Property(v => v.ClassDate).HasConversion<DateOnly>();
    b.Property(v => v.StartTime).HasConversion<TimeOnly>();
    b.Property(v => v.EndTime).HasConversion<TimeOnly>();
});

modelBuilder.Entity<TeacherTomorrowScheduleItem>(b =>
{
    b.HasNoKey();
    b.ToView("vw_TeacherTomorrowSchedule");
    b.Property(v => v.TomorrowDate).HasConversion<DateOnly>();
});

modelBuilder.Entity<StudentTimetableItem>(b =>
{
    b.HasNoKey();
    b.ToView("vw_StudentTimetable");
});

modelBuilder.Entity<AdminDashboardKPIs>(b =>
{
    b.HasNoKey();
    b.ToView("vw_AdminDashboardKPIs");
});
```

---

## 4. DbContext Summary
The Phase 3 backend will define `CampusSyncDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>` registering all 21 DbSets and keyless View sets with zero impedance mismatch.
