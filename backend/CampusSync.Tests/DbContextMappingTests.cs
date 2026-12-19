using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;

namespace CampusSync.Tests;

public class DbContextMappingTests
{
    private static readonly string ConnectionString = TestConfiguration.GetTestConnectionString();

    [Fact]
    public void DbContext_CanBeConstructed_AndModelIsValid()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<CampusSyncDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        // Act
        using var context = new CampusSyncDbContext(options);
        var entityTypes = context.Model.GetEntityTypes().Select(e => e.ClrType.Name).ToList();

        // Assert
        Assert.NotNull(context);
        Assert.Contains(nameof(ApplicationUser), entityTypes);
        Assert.Contains(nameof(ApplicationRole), entityTypes);
        Assert.Contains(nameof(Department), entityTypes);
        Assert.Contains(nameof(Semester), entityTypes);
        Assert.Contains(nameof(Section), entityTypes);
        Assert.Contains(nameof(Teacher), entityTypes);
        Assert.Contains(nameof(Student), entityTypes);
        Assert.Contains(nameof(Room), entityTypes);
        Assert.Contains(nameof(Course), entityTypes);
        Assert.Contains(nameof(CourseOffering), entityTypes);
        Assert.Contains(nameof(CourseEnrollment), entityTypes);
        Assert.Contains(nameof(TimeSlot), entityTypes);
        Assert.Contains(nameof(ClassSchedule), entityTypes);
        Assert.Contains(nameof(ClassConfirmation), entityTypes);
        Assert.Contains(nameof(SlotReservation), entityTypes);
        Assert.Contains(nameof(CourseResource), entityTypes);
        Assert.Contains(nameof(Notice), entityTypes);
        Assert.Contains(nameof(Assignment), entityTypes);
        Assert.Contains(nameof(AssignmentExtension), entityTypes);
        Assert.Contains(nameof(AssignmentSubmission), entityTypes);
        Assert.Contains(nameof(Notification), entityTypes);
        Assert.Contains(nameof(AuditLog), entityTypes);
    }

    [Fact]
    public async Task DbContext_CanConnect_AndQuerySeedData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<CampusSyncDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        using var context = new CampusSyncDbContext(options);

        // Act & Assert
        var canConnect = await context.Database.CanConnectAsync();
        Assert.True(canConnect, "Expected to successfully connect to CampusSyncDB on SQL Server.");

        var userCount = await context.Users.CountAsync();
        Assert.True(userCount >= 89, "Expected at least 89 users.");

        var teacherCount = await context.Teachers.CountAsync();
        Assert.True(teacherCount >= 26, "Expected at least 26 teachers.");

        var studentCount = await context.Students.CountAsync();
        Assert.True(studentCount >= 62, "Expected at least 62 students.");

        var pstuSem4CourseCount = await context.Courses.CountAsync(c => c.SemesterNumber == 4);
        Assert.Equal(10, pstuSem4CourseCount);

        var totalCourseCount = await context.Courses.CountAsync();
        Assert.True(totalCourseCount >= 47, "Expected at least 47 baseline courses.");

        var roomCount = await context.Rooms.CountAsync();
        Assert.True(roomCount >= 5, "Expected at least 5 rooms.");

        var scheduleCount = await context.ClassSchedules.CountAsync();
        Assert.True(scheduleCount >= 0, "Schedules will be created in the routine task.");
    }

    [Fact]
    public async Task KeylessViews_CanBeQueriedThroughEFCore()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<CampusSyncDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        using var context = new CampusSyncDbContext(options);

        // Act
        var availableSlots = await context.AvailableReleasedSlots.ToListAsync();
        var kpis = await context.AdminDashboardKPIs.ToListAsync();

        // Assert
        Assert.NotNull(availableSlots);
        Assert.NotNull(kpis);
        Assert.NotEmpty(kpis);
        Assert.True(kpis[0].TotalActiveUsers > 0);
    }
}
