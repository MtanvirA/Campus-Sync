using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Models.Views;

namespace CampusSync.Web.Data;

public class CampusSyncDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    public CampusSyncDbContext(DbContextOptions<CampusSyncDbContext> options)
        : base(options)
    {
    }

    // 1. Identity & Academic Profiles
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Student> Students => Set<Student>();

    // 2. Academic Infrastructure
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Semester> Semesters => Set<Semester>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Room> Rooms => Set<Room>();

    // 3. Courses & Offerings
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseOffering> CourseOfferings => Set<CourseOffering>();
    public DbSet<CourseEnrollment> CourseEnrollments => Set<CourseEnrollment>();

    // 4. Scheduling & Dynamic Confirmation
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<ClassSchedule> ClassSchedules => Set<ClassSchedule>();
    public DbSet<ClassConfirmation> ClassConfirmations => Set<ClassConfirmation>();
    public DbSet<SlotReservation> SlotReservations => Set<SlotReservation>();

    // 5. Course Workspace
    public DbSet<CourseResource> CourseResources => Set<CourseResource>();
    public DbSet<Notice> Notices => Set<Notice>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<AssignmentExtension> AssignmentExtensions => Set<AssignmentExtension>();
    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();
    public DbSet<CourseDiscussion> CourseDiscussions => Set<CourseDiscussion>();

    // 6. Notifications & Audit Trail
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // 7. Keyless Database Views
    public DbSet<AvailableReleasedSlot> AvailableReleasedSlots => Set<AvailableReleasedSlot>();
    public DbSet<TeacherTomorrowScheduleItem> TeacherTomorrowSchedules => Set<TeacherTomorrowScheduleItem>();
    public DbSet<StudentTimetableItem> StudentTimetables => Set<StudentTimetableItem>();
    public DbSet<AdminDashboardKPIs> AdminDashboardKPIs => Set<AdminDashboardKPIs>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations from current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusSyncDbContext).Assembly);

        // Configure Keyless Views
        modelBuilder.Entity<AvailableReleasedSlot>(b =>
        {
            b.HasNoKey();
            b.ToView("vw_AvailableReleasedSlots");
        });

        modelBuilder.Entity<TeacherTomorrowScheduleItem>(b =>
        {
            b.HasNoKey();
            b.ToView("vw_TeacherTomorrowSchedule");
        });

        modelBuilder.Entity<StudentTimetableItem>(b =>
        {
            b.HasNoKey();
            b.ToView("vw_StudentTimetable");
            b.Property(e => e.Credits).HasPrecision(3, 2);
        });

        modelBuilder.Entity<AdminDashboardKPIs>(b =>
        {
            b.HasNoKey();
            b.ToView("vw_AdminDashboardKPIs");
        });
    }
}
