using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CampusSync.Web.Models.Entities;

namespace CampusSync.Web.Data.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("Users");
        builder.Property(u => u.Id).HasColumnName("UserId");
        builder.Property(u => u.Email).HasMaxLength(160).IsRequired();
        builder.Property(u => u.UserName).HasMaxLength(160).IsRequired();
        builder.Property(u => u.NormalizedUserName).HasMaxLength(160).IsRequired();
        builder.Property(u => u.NormalizedEmail).HasMaxLength(160).IsRequired();
        builder.Property(u => u.FullName).HasMaxLength(120).IsRequired();
        builder.Property(u => u.Initials).HasMaxLength(10);
        builder.Property(u => u.PhoneNumber).HasMaxLength(30);
        builder.Property(u => u.Role).HasMaxLength(20).IsRequired();
        builder.Property(u => u.IsActive).HasDefaultValue(true);
        builder.Property(u => u.CreatedAt).HasPrecision(3);
        builder.Property(u => u.UpdatedAt).HasPrecision(3);

        builder.HasOne(u => u.TeacherProfile)
            .WithOne(t => t.User)
            .HasForeignKey<Teacher>(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(u => u.StudentProfile)
            .WithOne(s => s.User)
            .HasForeignKey<Student>(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");
        builder.HasKey(d => d.DepartmentId);
        builder.Property(d => d.Code).HasMaxLength(20).IsRequired();
        builder.HasIndex(d => d.Code).IsUnique().HasDatabaseName("UQ_Departments_Code");
        builder.Property(d => d.Name).HasMaxLength(150).IsRequired();
        builder.Property(d => d.Faculty).HasMaxLength(150).IsRequired();
        builder.Property(d => d.IsActive).HasDefaultValue(true);
        builder.Property(d => d.CreatedAt).HasPrecision(3);

        builder.HasOne(d => d.HeadOfDepartment)
            .WithMany()
            .HasForeignKey(d => d.HeadOfDepartmentUserId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_Departments_HeadUser");
    }
}

public class SemesterConfiguration : IEntityTypeConfiguration<Semester>
{
    public void Configure(EntityTypeBuilder<Semester> builder)
    {
        builder.ToTable("Semesters");
        builder.HasKey(s => s.SemesterId);
        builder.Property(s => s.Batch).HasMaxLength(30).IsRequired();
        builder.Property(s => s.AcademicYear).HasMaxLength(20).IsRequired();
        builder.Property(s => s.Title).HasMaxLength(100).IsRequired();
        builder.Property(s => s.IsActive).HasDefaultValue(false);
        builder.Property(s => s.CreatedAt).HasPrecision(3);

        builder.HasIndex(s => new { s.Batch, s.SemesterNumber, s.AcademicYear })
            .IsUnique()
            .HasDatabaseName("UQ_Semesters_Batch_Semester");
    }
}

public class SectionConfiguration : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> builder)
    {
        builder.ToTable("Sections");
        builder.HasKey(s => s.SectionId);
        builder.Property(s => s.SectionName).HasMaxLength(10).IsRequired();
        builder.Property(s => s.IsActive).HasDefaultValue(true);
        builder.Property(s => s.CreatedAt).HasPrecision(3);

        builder.HasIndex(s => new { s.DepartmentId, s.SemesterId, s.SectionName })
            .IsUnique()
            .HasDatabaseName("UQ_Sections_Dept_Sem_Name");

        builder.HasOne(s => s.Department)
            .WithMany(d => d.Sections)
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Sections_Department");

        builder.HasOne(s => s.Semester)
            .WithMany(sem => sem.Sections)
            .HasForeignKey(s => s.SemesterId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Sections_Semester");

        builder.HasOne(s => s.ClassRepresentative)
            .WithMany()
            .HasForeignKey(s => s.ClassRepresentativeUserId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_Sections_ClassRepUser");
    }
}

public class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.ToTable("Teachers");
        builder.HasKey(t => t.TeacherId);
        builder.Property(t => t.Designation).HasMaxLength(60).IsRequired();
        builder.Property(t => t.LecturerInitials).HasMaxLength(20);
        builder.Property(t => t.OfficeRoom).HasMaxLength(60);
        builder.Property(t => t.Status).HasMaxLength(20).HasDefaultValue("Active");
        builder.Property(t => t.CreatedAt).HasPrecision(3);

        builder.HasOne(t => t.User)
            .WithOne(u => u.TeacherProfile)
            .HasForeignKey<Teacher>(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_Teachers_User");

        builder.HasOne(t => t.Department)
            .WithMany(d => d.Teachers)
            .HasForeignKey(t => t.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Teachers_Department");
    }
}

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.StudentId);
        builder.Property(s => s.StudentIdNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(s => s.StudentIdNumber).IsUnique().HasDatabaseName("UQ_Students_StudentIdNumber");
        builder.Property(s => s.EnrollmentSession).HasMaxLength(30).IsRequired();
        builder.Property(s => s.Status).HasMaxLength(20).HasDefaultValue("Active");
        builder.Property(s => s.CreatedAt).HasPrecision(3);

        builder.HasOne(s => s.User)
            .WithOne(u => u.StudentProfile)
            .HasForeignKey<Student>(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_Students_User");

        builder.HasOne(s => s.Department)
            .WithMany(d => d.Students)
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Students_Department");

        builder.HasOne(s => s.Semester)
            .WithMany()
            .HasForeignKey(s => s.SemesterId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Students_Semester");

        builder.HasOne(s => s.Section)
            .WithMany(sec => sec.Students)
            .HasForeignKey(s => s.SectionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Students_Section");
    }
}

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");
        builder.HasKey(r => r.RoomId);
        builder.Property(r => r.RoomNumber).HasMaxLength(50).IsRequired();
        builder.HasIndex(r => r.RoomNumber).IsUnique().HasDatabaseName("UQ_Rooms_RoomNumber");
        builder.Property(r => r.Building).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Type).HasMaxLength(30).IsRequired();
        builder.Property(r => r.IsAvailable).HasDefaultValue(true);
        builder.Property(r => r.CreatedAt).HasPrecision(3);
    }
}

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("Courses");
        builder.HasKey(c => c.CourseId);
        builder.Property(c => c.CourseCode).HasMaxLength(20).IsRequired();
        builder.HasIndex(c => c.CourseCode).IsUnique().HasDatabaseName("UQ_Courses_CourseCode");
        builder.Property(c => c.CourseTitle).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Credits).HasPrecision(3, 2).IsRequired();
        builder.Property(c => c.CourseType).HasMaxLength(30).IsRequired();
        builder.Property(c => c.IsActive).HasDefaultValue(true);
        builder.Property(c => c.CreatedAt).HasPrecision(3);

        builder.HasOne(c => c.Department)
            .WithMany(d => d.Courses)
            .HasForeignKey(c => c.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Courses_Department");
    }
}

public class CourseOfferingConfiguration : IEntityTypeConfiguration<CourseOffering>
{
    public void Configure(EntityTypeBuilder<CourseOffering> builder)
    {
        builder.ToTable("CourseOfferings");
        builder.HasKey(co => co.OfferingId);
        builder.Property(co => co.MaxStudents).HasDefaultValue(60);
        builder.Property(co => co.IsActive).HasDefaultValue(true);
        builder.Property(co => co.CreatedAt).HasPrecision(3);

        builder.HasIndex(co => new { co.CourseId, co.SemesterId, co.SectionId })
            .IsUnique()
            .HasDatabaseName("UQ_CourseOfferings_Course_Sem_Sec");

        builder.HasOne(co => co.Course)
            .WithMany(c => c.CourseOfferings)
            .HasForeignKey(co => co.CourseId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CourseOfferings_Course");

        builder.HasOne(co => co.Semester)
            .WithMany(s => s.CourseOfferings)
            .HasForeignKey(co => co.SemesterId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CourseOfferings_Semester");

        builder.HasOne(co => co.Section)
            .WithMany(sec => sec.CourseOfferings)
            .HasForeignKey(co => co.SectionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CourseOfferings_Section");

        builder.HasOne(co => co.PrimaryTeacher)
            .WithMany(t => t.PrimaryOfferings)
            .HasForeignKey(co => co.PrimaryTeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CourseOfferings_PrimaryTeacher");
    }
}

public class CourseEnrollmentConfiguration : IEntityTypeConfiguration<CourseEnrollment>
{
    public void Configure(EntityTypeBuilder<CourseEnrollment> builder)
    {
        builder.ToTable("CourseEnrollments");
        builder.HasKey(ce => ce.EnrollmentId);
        builder.Property(ce => ce.Status).HasMaxLength(20).HasDefaultValue("Enrolled");
        builder.Property(ce => ce.EnrolledAt).HasPrecision(3);

        builder.HasIndex(ce => new { ce.StudentId, ce.OfferingId })
            .IsUnique()
            .HasDatabaseName("UQ_CourseEnrollments_Student_Offering");

        builder.HasOne(ce => ce.Student)
            .WithMany(s => s.Enrollments)
            .HasForeignKey(ce => ce.StudentId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_CourseEnrollments_Student");

        builder.HasOne(ce => ce.CourseOffering)
            .WithMany(co => co.Enrollments)
            .HasForeignKey(ce => ce.OfferingId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CourseEnrollments_Offering");
    }
}

public class TimeSlotConfiguration : IEntityTypeConfiguration<TimeSlot>
{
    public void Configure(EntityTypeBuilder<TimeSlot> builder)
    {
        builder.ToTable("TimeSlots");
        builder.HasKey(ts => ts.SlotNumber);
        builder.Property(ts => ts.SlotNumber).ValueGeneratedNever();
        builder.Property(ts => ts.Label).HasMaxLength(20).IsRequired();
    }
}

public class ClassScheduleConfiguration : IEntityTypeConfiguration<ClassSchedule>
{
    public void Configure(EntityTypeBuilder<ClassSchedule> builder)
    {
        builder.ToTable("ClassSchedules");
        builder.HasKey(cs => cs.ScheduleId);
        builder.Property(cs => cs.DayName).HasMaxLength(15).IsRequired();
        builder.Property(cs => cs.IsVerified).HasDefaultValue(true);
        builder.Property(cs => cs.Notes).HasMaxLength(255);
        builder.Property(cs => cs.ClassGroup).HasMaxLength(10);
        builder.Property(cs => cs.SourceRoomLabel).HasMaxLength(50);
        builder.Property(cs => cs.SourceTeacherAbbreviation).HasMaxLength(50);
        builder.Property(cs => cs.CreatedAt).HasPrecision(3);

        builder.HasIndex(cs => new { cs.DayOfWeek, cs.SlotNumber, cs.RoomId })
            .IsUnique()
            .HasDatabaseName("UQ_ClassSchedules_Day_Slot_Room");

        builder.HasIndex(cs => new { cs.DayOfWeek, cs.SlotNumber, cs.TeacherId })
            .HasDatabaseName("IX_ClassSchedules_Day_Slot_Teacher");

        builder.HasOne(cs => cs.TimeSlot)
            .WithMany(ts => ts.ClassSchedules)
            .HasForeignKey(cs => cs.SlotNumber)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ClassSchedules_TimeSlot");

        builder.HasOne(cs => cs.CourseOffering)
            .WithMany(co => co.ClassSchedules)
            .HasForeignKey(cs => cs.OfferingId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ClassSchedules_Offering");

        builder.HasOne(cs => cs.Room)
            .WithMany(r => r.ClassSchedules)
            .HasForeignKey(cs => cs.RoomId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ClassSchedules_Room");

        builder.HasOne(cs => cs.SecondaryTeacher)
            .WithMany()
            .HasForeignKey(cs => cs.SecondaryTeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ClassSchedules_SecondaryTeacher");

        builder.HasOne(cs => cs.Teacher)
            .WithMany(t => t.ClassSchedules)
            .HasForeignKey(cs => cs.TeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ClassSchedules_Teacher");
    }
}

public class ClassConfirmationConfiguration : IEntityTypeConfiguration<ClassConfirmation>
{
    public void Configure(EntityTypeBuilder<ClassConfirmation> builder)
    {
        builder.ToTable("ClassConfirmations");
        builder.HasKey(cc => cc.ConfirmationId);
        builder.Property(cc => cc.ConfirmationStatus).HasMaxLength(20).IsRequired();
        builder.Property(cc => cc.Deadline).HasPrecision(3);
        builder.Property(cc => cc.ConfirmedAt).HasPrecision(3);
        builder.Property(cc => cc.Remarks).HasMaxLength(255);
        builder.Property(cc => cc.CreatedAt).HasPrecision(3);

        builder.HasIndex(cc => new { cc.ScheduleId, cc.ClassDate })
            .IsUnique()
            .HasDatabaseName("UQ_ClassConfirmations_Schedule_ClassDate");

        builder.HasOne(cc => cc.ClassSchedule)
            .WithMany(cs => cs.Confirmations)
            .HasForeignKey(cc => cc.ScheduleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ClassConfirmations_Schedule");

        builder.HasOne(cc => cc.Teacher)
            .WithMany(t => t.ClassConfirmations)
            .HasForeignKey(cc => cc.TeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_ClassConfirmations_Teacher");
    }
}

public class SlotReservationConfiguration : IEntityTypeConfiguration<SlotReservation>
{
    public void Configure(EntityTypeBuilder<SlotReservation> builder)
    {
        builder.ToTable("SlotReservations");
        builder.HasKey(sr => sr.ReservationId);
        builder.Property(sr => sr.Purpose).HasMaxLength(200).IsRequired();
        builder.Property(sr => sr.ReservationStatus).HasMaxLength(20).HasDefaultValue("Reserved");
        builder.Property(sr => sr.ReservedAt).HasPrecision(3);
        builder.Property(sr => sr.CancelledAt).HasPrecision(3);

        builder.HasOne(sr => sr.OriginalSchedule)
            .WithMany(cs => cs.AssociatedReservations)
            .HasForeignKey(sr => sr.OriginalScheduleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SlotReservations_OriginalSchedule");

        builder.HasOne(sr => sr.TimeSlot)
            .WithMany(ts => ts.SlotReservations)
            .HasForeignKey(sr => sr.SlotNumber)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SlotReservations_TimeSlot");

        builder.HasOne(sr => sr.Room)
            .WithMany(r => r.SlotReservations)
            .HasForeignKey(sr => sr.RoomId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SlotReservations_Room");

        builder.HasOne(sr => sr.ReservingTeacher)
            .WithMany(t => t.SlotReservations)
            .HasForeignKey(sr => sr.ReservingTeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SlotReservations_Teacher");

        builder.HasOne(sr => sr.TargetOffering)
            .WithMany(co => co.TargetedReservations)
            .HasForeignKey(sr => sr.TargetOfferingId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SlotReservations_TargetOffering");
    }
}

public class CourseResourceConfiguration : IEntityTypeConfiguration<CourseResource>
{
    public void Configure(EntityTypeBuilder<CourseResource> builder)
    {
        builder.ToTable("CourseResources");
        builder.HasKey(cr => cr.ResourceId);
        builder.Property(cr => cr.Title).HasMaxLength(150).IsRequired();
        builder.Property(cr => cr.Description).HasMaxLength(500);
        builder.Property(cr => cr.FileType).HasMaxLength(20).HasDefaultValue("PDF");
        builder.Property(cr => cr.FileSize).HasMaxLength(30).HasDefaultValue("1.5 MB");
        builder.Property(cr => cr.StoragePath).HasMaxLength(500).IsRequired();
        builder.Property(cr => cr.UploadedAt).HasPrecision(3);

        builder.HasOne(cr => cr.CourseOffering)
            .WithMany(co => co.Resources)
            .HasForeignKey(cr => cr.OfferingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_CourseResources_Offering");

        builder.HasOne(cr => cr.UploadedByUser)
            .WithMany(u => u.UploadedResources)
            .HasForeignKey(cr => cr.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CourseResources_Uploader");
    }
}

public class NoticeConfiguration : IEntityTypeConfiguration<Notice>
{
    public void Configure(EntityTypeBuilder<Notice> builder)
    {
        builder.ToTable("Notices");
        builder.HasKey(n => n.NoticeId);
        builder.Property(n => n.Title).HasMaxLength(150).IsRequired();
        builder.Property(n => n.Body).IsRequired();
        builder.Property(n => n.AudienceScope).HasMaxLength(30).IsRequired();
        builder.Property(n => n.AuthorRole).HasMaxLength(20).IsRequired();
        builder.Property(n => n.PublishedAt).HasPrecision(3);
        builder.Property(n => n.IsActive).HasDefaultValue(true);

        builder.HasOne(n => n.Department)
            .WithMany(d => d.Notices)
            .HasForeignKey(n => n.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Notices_Department");

        builder.HasOne(n => n.Semester)
            .WithMany(sem => sem.Notices)
            .HasForeignKey(n => n.SemesterId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Notices_Semester");

        builder.HasOne(n => n.Section)
            .WithMany(sec => sec.Notices)
            .HasForeignKey(n => n.SectionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Notices_Section");

        builder.HasOne(n => n.AuthorUser)
            .WithMany(u => u.AuthoredNotices)
            .HasForeignKey(n => n.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Notices_AuthorUser");
    }
}

public class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("Assignments");
        builder.HasKey(a => a.AssignmentId);
        builder.Property(a => a.Title).HasMaxLength(150).IsRequired();
        builder.Property(a => a.MaxMarks).HasPrecision(5, 2).HasDefaultValue(20.00m);
        builder.Property(a => a.Deadline).HasPrecision(3);
        builder.Property(a => a.CreatedAt).HasPrecision(3);

        builder.HasOne(a => a.CourseOffering)
            .WithMany(co => co.Assignments)
            .HasForeignKey(a => a.OfferingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_Assignments_Offering");

        builder.HasOne(a => a.Teacher)
            .WithMany(t => t.CreatedAssignments)
            .HasForeignKey(a => a.TeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_Assignments_Teacher");
    }
}

public class AssignmentExtensionConfiguration : IEntityTypeConfiguration<AssignmentExtension>
{
    public void Configure(EntityTypeBuilder<AssignmentExtension> builder)
    {
        builder.ToTable("AssignmentExtensions");
        builder.HasKey(ae => ae.ExtensionId);
        builder.Property(ae => ae.ExtendedDeadline).HasPrecision(3);
        builder.Property(ae => ae.Reason).HasMaxLength(255).IsRequired();
        builder.Property(ae => ae.GrantedAt).HasPrecision(3);

        builder.HasIndex(ae => new { ae.AssignmentId, ae.StudentId })
            .IsUnique()
            .HasDatabaseName("UQ_AssignmentExtensions_Assignment_Student");

        builder.HasOne(ae => ae.Assignment)
            .WithMany(a => a.Extensions)
            .HasForeignKey(ae => ae.AssignmentId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_AssignmentExtensions_Assignment");

        builder.HasOne(ae => ae.Student)
            .WithMany(s => s.Extensions)
            .HasForeignKey(ae => ae.StudentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_AssignmentExtensions_Student");

        builder.HasOne(ae => ae.GrantedByTeacher)
            .WithMany(t => t.GrantedExtensions)
            .HasForeignKey(ae => ae.GrantedByTeacherId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_AssignmentExtensions_Teacher");
    }
}

public class AssignmentSubmissionConfiguration : IEntityTypeConfiguration<AssignmentSubmission>
{
    public void Configure(EntityTypeBuilder<AssignmentSubmission> builder)
    {
        builder.ToTable("AssignmentSubmissions");
        builder.HasKey(asub => asub.SubmissionId);
        builder.Property(asub => asub.SubmittedAt).HasPrecision(3);
        builder.Property(asub => asub.AttachmentPath).HasMaxLength(500);
        builder.Property(asub => asub.MarksAwarded).HasPrecision(5, 2);
        builder.Property(asub => asub.Status).HasMaxLength(30).HasDefaultValue("Submitted");

        builder.HasIndex(asub => new { asub.AssignmentId, asub.StudentId })
            .IsUnique()
            .HasDatabaseName("UQ_AssignmentSubmissions_Assignment_Student");

        builder.HasOne(asub => asub.Assignment)
            .WithMany(a => a.Submissions)
            .HasForeignKey(asub => asub.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_AssignmentSubmissions_Assignment");

        builder.HasOne(asub => asub.Student)
            .WithMany(s => s.Submissions)
            .HasForeignKey(asub => asub.StudentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_AssignmentSubmissions_Student");

        builder.HasOne(asub => asub.Extension)
            .WithMany(ext => ext.Submissions)
            .HasForeignKey(asub => asub.ExtensionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_AssignmentSubmissions_Extension");
    }
}

public class CourseDiscussionConfiguration : IEntityTypeConfiguration<CourseDiscussion>
{
    public void Configure(EntityTypeBuilder<CourseDiscussion> builder)
    {
        builder.ToTable("CourseDiscussions");
        builder.HasKey(cd => cd.DiscussionId);
        builder.Property(cd => cd.Title).HasMaxLength(150);
        builder.Property(cd => cd.Content).HasMaxLength(3000).IsRequired();
        builder.Property(cd => cd.AuthorRole).HasMaxLength(50).IsRequired();
        builder.Property(cd => cd.CreatedAt).HasPrecision(3);
        builder.Property(cd => cd.UpdatedAt).HasPrecision(3);
        builder.Property(cd => cd.IsHidden).HasDefaultValue(false);
        builder.Property(cd => cd.HiddenReason).HasMaxLength(500);
        builder.Property(cd => cd.HiddenAt).HasPrecision(3);

        builder.HasOne(cd => cd.CourseOffering)
            .WithMany()
            .HasForeignKey(cd => cd.OfferingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_CourseDiscussions_Offering");

        builder.HasOne(cd => cd.ParentDiscussion)
            .WithMany(cd => cd.Replies)
            .HasForeignKey(cd => cd.ParentDiscussionId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_CourseDiscussions_Parent");

        builder.HasOne(cd => cd.AuthorUser)
            .WithMany()
            .HasForeignKey(cd => cd.AuthorUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_CourseDiscussions_AuthorUser");

        builder.HasOne(cd => cd.HiddenByUser)
            .WithMany()
            .HasForeignKey(cd => cd.HiddenByUserId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_CourseDiscussions_HiddenByUser");
    }
}

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(n => n.NotificationId);
        builder.Property(n => n.Title).HasMaxLength(150).IsRequired();
        builder.Property(n => n.Message).IsRequired();
        builder.Property(n => n.Type).HasMaxLength(20).HasDefaultValue("info");
        builder.Property(n => n.Category).HasMaxLength(50).HasDefaultValue("Schedule");
        builder.Property(n => n.RelatedEntityType).HasMaxLength(50);
        builder.Property(n => n.RelatedEntityId).HasMaxLength(50);
        builder.Property(n => n.CreatedAt).HasPrecision(3);
        builder.Property(n => n.ReadAt).HasPrecision(3);

        builder.HasOne(n => n.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("FK_Notifications_User");
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(al => al.AuditLogId);
        builder.Property(al => al.ActorName).HasMaxLength(120).IsRequired();
        builder.Property(al => al.ActorRole).HasMaxLength(30).IsRequired();
        builder.Property(al => al.Action).HasMaxLength(100).IsRequired();
        builder.Property(al => al.Category).HasMaxLength(50).IsRequired();
        builder.Property(al => al.EntityType).HasMaxLength(50).IsRequired();
        builder.Property(al => al.EntityId).HasMaxLength(100);
        builder.Property(al => al.Target).HasMaxLength(255);
        builder.Property(al => al.Timestamp).HasPrecision(3);

        builder.HasOne(al => al.ActorUser)
            .WithMany(u => u.AuditLogs)
            .HasForeignKey(al => al.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_AuditLogs_ActorUser");
    }
}
