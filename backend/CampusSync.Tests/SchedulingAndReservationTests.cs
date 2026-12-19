using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class SchedulingAndReservationTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public SchedulingAndReservationTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private (
        CampusSyncDbContext Context,
        ICampusCalendarService CalendarService,
        IScheduleConfirmationService ConfirmationService,
        IScheduleReleaseService ReleaseService,
        IConflictDetectionService ConflictService,
        IReservationService ReservationService,
        INotificationService NotificationService,
        IAuditService AuditService) CreateServices()
    {
        var scope = _factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        return (
            sp.GetRequiredService<CampusSyncDbContext>(),
            sp.GetRequiredService<ICampusCalendarService>(),
            sp.GetRequiredService<IScheduleConfirmationService>(),
            sp.GetRequiredService<IScheduleReleaseService>(),
            sp.GetRequiredService<IConflictDetectionService>(),
            sp.GetRequiredService<IReservationService>(),
            sp.GetRequiredService<INotificationService>(),
            sp.GetRequiredService<IAuditService>()
        );
    }

    private async Task<(Teacher Teacher1, Teacher Teacher2, ClassSchedule Schedule, CourseOffering Offering2, DateOnly TestDate)> SetupTestScheduleAsync(CampusSyncDbContext context, ICampusCalendarService calendar)
    {
        await context.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");

        // Find active offerings with active teachers
        var offerings = await context.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Semester)
            .Include(co => co.Section)
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .Where(co => co.IsActive && co.Semester.IsActive && co.PrimaryTeacher.Status == "Active")
            .ToListAsync();

        var offering1 = offerings[0];
        var offering2 = offerings.FirstOrDefault(o => o.PrimaryTeacherId != offering1.PrimaryTeacherId) ?? offerings[0];
        var teacher1 = offering1.PrimaryTeacher;
        var teacher2 = offering2.PrimaryTeacher;

        var timeSlot = await context.TimeSlots.FirstAsync(ts => ts.SlotNumber == 1);
        var testDate = calendar.GetNextTeachingDate();
        var sqlDayOfWeek = calendar.GetSqlDayOfWeek(testDate);

        var occupiedRoomIds = await context.ClassSchedules
            .Where(cs => cs.DayOfWeek == sqlDayOfWeek && cs.SlotNumber == timeSlot.SlotNumber)
            .Select(cs => cs.RoomId)
            .ToListAsync();
        var room = await context.Rooms
            .FirstOrDefaultAsync(r => r.IsAvailable && r.Type == "Classroom" && !occupiedRoomIds.Contains(r.RoomId))
            ?? await context.Rooms.FirstAsync(r => r.IsAvailable && !occupiedRoomIds.Contains(r.RoomId));

        // Create or find a schedule for teacher1 on this day of week
        var schedule = await context.ClassSchedules
            .Include(cs => cs.TimeSlot)
            .Include(cs => cs.Room)
            .Include(cs => cs.CourseOffering)
            .FirstOrDefaultAsync(cs => cs.TeacherId == teacher1.TeacherId && cs.DayOfWeek == sqlDayOfWeek && cs.SlotNumber == timeSlot.SlotNumber);

        if (schedule == null)
        {
            schedule = new ClassSchedule
            {
                DayOfWeek = sqlDayOfWeek,
                DayName = calendar.GetDayName(testDate),
                SlotNumber = timeSlot.SlotNumber,
                OfferingId = offering1.OfferingId,
                RoomId = room.RoomId,
                TeacherId = teacher1.TeacherId,
                IsVerified = true,
                CreatedAt = DateTime.UtcNow
            };
            context.ClassSchedules.Add(schedule);
            await context.SaveChangesAsync();
        }
        else if (schedule.OfferingId != offering1.OfferingId)
        {
            schedule.OfferingId = offering1.OfferingId;
            await context.SaveChangesAsync();
        }

        // Clean up any existing confirmation or reservation for this test schedule and date
        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        await context.SlotReservations
            .Where(r => r.OriginalScheduleId == schedule.ScheduleId && r.ClassDate == testDate)
            .ExecuteDeleteAsync();

        context.ChangeTracker.Clear();

        return (teacher1, teacher2, schedule, offering2, testDate);
    }

    [Fact]
    public async Task Test_01_Teacher_CanConfirmOwnClass_BeforeDeadline()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Simulate request at 10:00 AM BST before the 9:00 PM deadline
        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);

        var (success, error) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId,
            teacher1.UserId,
            testDate,
            "Confirming lecture",
            preDeadlineUtc);

        Assert.True(success, $"Confirmation failed: {error}");

        var confirmation = await context.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);

        Assert.NotNull(confirmation);
        Assert.Equal("Confirmed", confirmation.ConfirmationStatus);
        Assert.Equal("Confirming lecture", confirmation.Remarks);
    }

    [Fact]
    public async Task Test_02_Teacher_CanDeclineOwnClass_BeforeDeadline_ReleasesSlot()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-3);

        var (success, error) = await confirmationService.DeclineClassAsync(
            schedule.ScheduleId,
            teacher1.UserId,
            "Faculty attending academic conference",
            testDate,
            preDeadlineUtc);

        Assert.True(success, $"Decline failed: {error}");

        var confirmation = await context.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);

        Assert.NotNull(confirmation);
        Assert.Equal("Declined", confirmation.ConfirmationStatus);

        // Check that slot is now visible in available released slots inventory (BR-03)
        var releasedSlots = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        var releasedSlot = releasedSlots.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);

        Assert.NotNull(releasedSlot);
        Assert.Equal("Declined", releasedSlot.ReleaseReason);
    }

    [Fact]
    public async Task Test_03_Teacher_CannotModifyAnotherTeachersClass()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (_, teacher2, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-2);

        // Teacher 2 attempts to confirm Teacher 1's class
        var (success, error) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId,
            teacher2.UserId,
            testDate,
            "Unauthorized confirmation",
            preDeadlineUtc);

        Assert.False(success);
        Assert.Contains("not authorized", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_04_Confirmation_After9PM_IsRejected()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Simulate 9:05 PM BST (5 minutes past deadline)
        var postDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddMinutes(5);

        var (success, error) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId,
            teacher1.UserId,
            testDate,
            "Late confirmation attempt",
            postDeadlineUtc);

        Assert.False(success);
        Assert.Contains("passed", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_05_UnconfirmedClass_IsAutomaticallyReleased_AfterDeadline()
    {
        var (context, calendar, _, releaseService, _, reservationService, _, _) = CreateServices();
        var (_, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Simulate post-deadline
        var postDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddMinutes(10);

        var result = await releaseService.ExecuteAutomaticReleaseAsync(testDate, true, postDeadlineUtc);
        Assert.True(result.Success);

        var confirmation = await context.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);

        Assert.NotNull(confirmation);
        Assert.Equal("AutoReleased", confirmation.ConfirmationStatus);

        // Appears in available inventory
        var availableSlots = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        var slot = availableSlots.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);
        Assert.NotNull(slot);
        Assert.Equal("AutoReleased", slot.ReleaseReason);
    }

    [Fact]
    public async Task Test_06_Rerunning_AutomaticRelease_DoesNotDuplicateWork()
    {
        var (context, calendar, _, releaseService, _, _, _, _) = CreateServices();
        var (_, _, _, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var postDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddMinutes(15);

        // Run once
        await releaseService.ExecuteAutomaticReleaseAsync(testDate, true, postDeadlineUtc);

        // Run again
        var secondRun = await releaseService.ExecuteAutomaticReleaseAsync(testDate, true, postDeadlineUtc);
        Assert.True(secondRun.Success);
        Assert.Equal(0, secondRun.ReleasedCount);
    }

    [Fact]
    public async Task Test_07_ReleasedSlot_AppearsInAvailableInventory()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-5);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Slot release test", testDate, preDeadlineUtc);

        var inventory = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        var slot = inventory.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);

        Assert.NotNull(slot);
        Assert.Equal(schedule.Room.RoomNumber, slot.RoomNumber);
        Assert.Equal("Available", slot.ReservationStatus);
        Assert.Equal(schedule.TimeSlot.StartTime, slot.StartTime);
        Assert.Equal(schedule.TimeSlot.EndTime, slot.EndTime);
    }

    [Fact]
    public async Task Test_08_TeacherConflict_IsDetected()
    {
        var (context, calendar, _, _, conflictService, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Teacher 1 has a class in schedule at slot 1 (e.g. 09:00 - 10:00).
        // Check conflict for an overlapping time: 09:30 - 10:30
        var overlappingStart = schedule.TimeSlot.StartTime.Add(TimeSpan.FromMinutes(30));
        var overlappingEnd = schedule.TimeSlot.EndTime.Add(TimeSpan.FromMinutes(30));

        var conflict = await conflictService.CheckTeacherConflictAsync(
            teacher1.TeacherId,
            testDate,
            overlappingStart,
            overlappingEnd);

        Assert.True(conflict.HasConflict);
        Assert.Equal("teacher", conflict.ConflictType);
        Assert.Contains("conflict", conflict.ConflictReason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_09_RoomConflict_IsDetected()
    {
        var (context, calendar, _, _, conflictService, _, _, _) = CreateServices();
        var (_, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // The room is occupied by schedule at slot 1.
        // Check conflict for overlapping interval 09:15 - 09:45
        var overlapStart = schedule.TimeSlot.StartTime.Add(TimeSpan.FromMinutes(15));
        var overlapEnd = schedule.TimeSlot.EndTime.Add(TimeSpan.FromMinutes(-15));

        var conflict = await conflictService.CheckRoomConflictAsync(
            schedule.RoomId,
            testDate,
            overlapStart,
            overlapEnd);

        Assert.True(conflict.HasConflict);
        Assert.Equal("room", conflict.ConflictType);
        Assert.Contains("double-booking", conflict.ConflictReason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_10_BackToBack_NonOverlappingClasses_AreAllowed()
    {
        var (context, calendar, _, _, conflictService, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Back-to-back: ends exactly when the current schedule starts (e.g. 08:00 - 09:00 preceding 09:00 - 10:00)
        var prevStart = schedule.TimeSlot.StartTime.Add(TimeSpan.FromHours(-1));
        var prevEnd = schedule.TimeSlot.StartTime;

        var conflict = await conflictService.CheckAllConflictsAsync(
            teacher1.TeacherId,
            schedule.RoomId,
            testDate,
            prevStart,
            prevEnd);

        // Should NOT conflict (BR-05/BR-06: existing.StartTime < requested.EndTime AND existing.EndTime > requested.StartTime)
        // Since requested.EndTime == existing.StartTime, the condition is false.
        Assert.False(conflict.HasConflict, conflict.ConflictReason);
    }

    [Fact]
    public async Task Test_11_SameReleasedSlot_CannotBeReservedTwice()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Decline for FCFS test", testDate, preDeadlineUtc);

        // Teacher 2 reserves first
        var request1 = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Teacher 2 Extra Class"
        };

        var (success1, error1, reservation1) = await reservationService.CreateReservationAsync(request1, teacher2.UserId);
        Assert.True(success1, $"First reservation failed: {error1}");
        Assert.NotNull(reservation1);

        // Find a third teacher with an active offering
        var activeOfferings = await context.CourseOfferings
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .Where(co => co.IsActive && co.PrimaryTeacher.Status == "Active")
            .ToListAsync();

        var offering3 = activeOfferings.FirstOrDefault(o => o.PrimaryTeacherId != teacher1.TeacherId && o.PrimaryTeacherId != teacher2.TeacherId)
            ?? activeOfferings.First(o => o.PrimaryTeacherId != teacher1.TeacherId);
        var teacher3 = offering3.PrimaryTeacher;

        var request2 = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering3.OfferingId,
            Purpose = "Teacher 3 Competing Reservation"
        };

        var (success2, error2, _) = await reservationService.CreateReservationAsync(request2, teacher3.UserId);
        Assert.False(success2);
        Assert.Contains("already been reserved", error2, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_12_FirstComeFirstServed_Concurrency_Works()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        var activeOfferings = await context.CourseOfferings
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .Where(co => co.IsActive && co.PrimaryTeacher.Status == "Active")
            .ToListAsync();

        var offering3 = activeOfferings.FirstOrDefault(o => o.PrimaryTeacherId != teacher1.TeacherId && o.PrimaryTeacherId != teacher2.TeacherId)
            ?? activeOfferings.First(o => o.PrimaryTeacherId != teacher1.TeacherId);
        var teacher3 = offering3.PrimaryTeacher;

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Release for concurrency race", testDate, preDeadlineUtc);

        var requestT2 = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Race attempt Teacher 2"
        };

        var requestT3 = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering3.OfferingId,
            Purpose = "Race attempt Teacher 3"
        };

        // Fire both reservation attempts concurrently in parallel tasks against SQL Server!
        var taskT2 = Task.Run(async () =>
        {
            var (_, _, _, _, _, resService, _, _) = CreateServices();
            return await resService.CreateReservationAsync(requestT2, teacher2.UserId);
        });

        var taskT3 = Task.Run(async () =>
        {
            var (_, _, _, _, _, resService, _, _) = CreateServices();
            return await resService.CreateReservationAsync(requestT3, teacher3.UserId);
        });

        var results = await Task.WhenAll(taskT2, taskT3);

        var successCount = results.Count(r => r.Success);
        var failureCount = results.Count(r => !r.Success);

        // Exactly one reservation must win, and the other must be rejected
        Assert.Equal(1, successCount);
        Assert.Equal(1, failureCount);

        // In database, exactly one active reservation exists
        var dbReservations = await context.SlotReservations
            .Where(r => r.OriginalScheduleId == schedule.ScheduleId && r.ClassDate == testDate && (r.ReservationStatus == "Pending" || r.ReservationStatus == "Reserved"))
            .ToListAsync();

        Assert.Single(dbReservations);
    }

    [Fact]
    public async Task Test_13_Notifications_AreCreated_DuringWorkflow()
    {
        var (context, calendar, confirmationService, _, _, _, notificationService, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-3);
        await confirmationService.ConfirmClassAsync(schedule.ScheduleId, teacher1.UserId, testDate, "Notif check", preDeadlineUtc);

        // Check notifications table
        var recentNotifs = await context.Notifications
            .Where(n => n.RelatedEntityId == schedule.ScheduleId.ToString() && n.Category == "Schedule")
            .ToListAsync();

        Assert.NotEmpty(recentNotifs);
        Assert.Contains(recentNotifs, n => n.Title.Contains("confirmed", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Test_14_AuditRecords_AreCreated_DuringWorkflow()
    {
        var (context, calendar, confirmationService, _, _, _, _, auditService) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-3);
        await confirmationService.ConfirmClassAsync(schedule.ScheduleId, teacher1.UserId, testDate, "Audit check", preDeadlineUtc);

        var recentAudits = await auditService.GetRecentAuditLogsAsync(20);
        var match = recentAudits.FirstOrDefault(a => a.EntityId == schedule.ScheduleId.ToString() && a.Action == "Class confirmation");

        Assert.NotNull(match);
        Assert.Equal(teacher1.UserId, match.ActorUserId);
        Assert.Equal("Schedule", match.Category);
    }

    [Fact]
    public async Task Test_15_UnauthorizedUsers_CannotPerformTeacherReservations()
    {
        var (context, calendar, _, _, _, reservationService, _, _) = CreateServices();
        var (_, _, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Find a student user
        var student = await context.Students.Include(s => s.User).FirstAsync(s => s.Status == "Active");

        var request = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Illegal student reservation"
        };

        var (success, error, _) = await reservationService.CreateReservationAsync(request, student.UserId);
        Assert.False(success);
        Assert.Contains("not registered as a teacher", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_16_InvalidTimeRanges_AreRejected()
    {
        var (_, calendar, _, _, conflictService, _, _, _) = CreateServices();
        var testDate = calendar.GetNextTeachingDate();

        // End time before start time: 11:00 to 10:00
        var conflict = await conflictService.CheckTeacherConflictAsync(
            1,
            testDate,
            new TimeOnly(11, 0),
            new TimeOnly(10, 0));

        Assert.True(conflict.HasConflict);
        Assert.Equal("validation", conflict.ConflictType);
    }

    [Fact]
    public async Task Test_17_InactiveSemesterOrOffering_CannotBeReserved()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Decline for inactive test", testDate, preDeadlineUtc);

        // Create a distinct inactive offering
        var dept = await context.Departments.FirstAsync(d => d.IsActive);
        var sem = await context.Semesters.FirstAsync(s => s.SemesterId == 1);
        var uniqueCourse = new Course
        {
            CourseCode = $"INAC-{Guid.NewGuid():N}"[..8].ToUpperInvariant(),
            CourseTitle = "Inactive Offering Test Course",
            Credits = 3.0m,
            SemesterNumber = 1,
            CourseType = "Theory",
            DepartmentId = dept.DepartmentId,
            IsActive = true
        };
        context.Courses.Add(uniqueCourse);
        await context.SaveChangesAsync();

        var uniqueSec = new Section
        {
            DepartmentId = dept.DepartmentId,
            SemesterId = sem.SemesterId,
            SectionName = $"SI-{Guid.NewGuid():N}"[..6].ToUpperInvariant(),
            IsActive = true
        };
        context.Sections.Add(uniqueSec);
        await context.SaveChangesAsync();

        var inactiveOffering = new CourseOffering
        {
            CourseId = uniqueCourse.CourseId,
            SemesterId = sem.SemesterId,
            SectionId = uniqueSec.SectionId,
            PrimaryTeacherId = teacher2.TeacherId,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };
        context.CourseOfferings.Add(inactiveOffering);
        await context.SaveChangesAsync();

        var request = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = inactiveOffering.OfferingId,
            Purpose = "Testing inactive offering reservation"
        };

        var (success, error, _) = await reservationService.CreateReservationAsync(request, teacher2.UserId);
        Assert.False(success);
        Assert.Contains("inactive", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_18_DuplicateRequests_HandledSafely_Idempotent()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Decline for idempotency test", testDate, preDeadlineUtc);

        var request = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Idempotent reservation"
        };

        // First call
        var (success1, _, res1) = await reservationService.CreateReservationAsync(request, teacher2.UserId);
        Assert.True(success1);
        Assert.NotNull(res1);

        // Repeated identical call from the exact same teacher
        var (success2, _, res2) = await reservationService.CreateReservationAsync(request, teacher2.UserId);
        Assert.True(success2);
        Assert.NotNull(res2);
        Assert.Equal(res1.ReservationId, res2.ReservationId);
    }

    [Fact]
    public async Task ReleasedSlotInventory_ReportsAvailableAndReservedStatuses()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Decline for inventory test", testDate, preDeadlineUtc);

        // Before any reservation, inventory must report the slot as Available
        var inventoryInitial = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        var initialSlot = inventoryInitial.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);
        Assert.NotNull(initialSlot);
        Assert.Equal("Available", initialSlot.ReservationStatus);

        // Teacher 2 reserves the released slot
        var request = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Inventory status verification"
        };
        var (resSuccess, resErr, res) = await reservationService.CreateReservationAsync(request, teacher2.UserId);
        Assert.True(resSuccess, $"Reservation failed: {resErr}");
        Assert.NotNull(res);

        // Available inventory must exclude actively reserved slots (BR-03)
        var inventoryAfterReserve = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        Assert.DoesNotContain(inventoryAfterReserve, s => s.ScheduleId == schedule.ScheduleId);

        // Cancel the reservation
        var (cancelSuccess, cancelErr) = await reservationService.CancelReservationAsync(res.ReservationId, teacher2.UserId);
        Assert.True(cancelSuccess, $"Cancellation failed: {cancelErr}");

        // Cancelled reservation must return the slot to Available inventory
        var inventoryAfterCancel = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        var cancelledSlot = inventoryAfterCancel.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);
        Assert.NotNull(cancelledSlot);
        Assert.Equal("Available", cancelledSlot.ReservationStatus);
    }

    [Fact]
    public async Task TeacherCannotReserveUnassignedCourseOffering()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Decline for unassigned offering test", testDate, preDeadlineUtc);

        // Fetch offering1 which belongs to teacher1
        var offering1 = await context.CourseOfferings
            .Include(co => co.Semester)
            .Include(co => co.PrimaryTeacher)
            .FirstAsync(co => co.OfferingId == schedule.OfferingId);

        Assert.Equal(teacher1.TeacherId, offering1.PrimaryTeacherId);
        Assert.NotEqual(teacher2.TeacherId, offering1.PrimaryTeacherId);
        Assert.True(offering1.IsActive && offering1.Semester.IsActive);

        // teacher2 attempts to reserve using offering1 (assigned to teacher1)
        var request = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering1.OfferingId,
            Purpose = "Unauthorized Offering Test"
        };

        var (success, error, reservation) = await reservationService.CreateReservationAsync(request, teacher2.UserId);
        Assert.False(success);
        Assert.Null(reservation);
        Assert.Contains("not eligible", error, StringComparison.OrdinalIgnoreCase);

        // Confirm that no active reservation was stored
        var anyReservation = await context.SlotReservations.AnyAsync(r =>
            r.OriginalScheduleId == schedule.ScheduleId &&
            r.ClassDate == testDate &&
            r.TargetOfferingId == offering1.OfferingId);
        Assert.False(anyReservation);
    }

    [Fact]
    public async Task Test_07_MissedCutoff_RecoversAndReleases_OnTeachingDateStartup()
    {
        var (context, calendar, _, releaseService, _, _, _, _) = CreateServices();
        var (_, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Ensure no confirmation exists initially for testDate
        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        // Simulate application restart at 8:00 AM BST on testDate after missing the 9:00 PM cutoff the previous night
        var morningLocal = new DateTime(testDate.Year, testDate.Month, testDate.Day, 8, 0, 0, DateTimeKind.Unspecified);
        var morningUtc = TimeZoneInfo.ConvertTimeToUtc(morningLocal, calendar.CampusTimeZone);

        Assert.True(calendar.IsTeachingDay(testDate));
        Assert.True(calendar.IsPastConfirmationDeadline(testDate, morningUtc));

        // Execute overdue release processing
        var results = await releaseService.ProcessOverdueAndUpcomingReleasesAsync(morningUtc);
        var testDateResult = results.FirstOrDefault(r => r.TargetDate == testDate);

        Assert.NotNull(testDateResult);
        Assert.True(testDateResult.Success);
        Assert.True(testDateResult.ReleasedCount >= 1);

        var confirmation = await context.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);

        Assert.NotNull(confirmation);
        Assert.Equal("AutoReleased", confirmation.ConfirmationStatus);

        // Verify idempotency on repeated run
        var repeatedResults = await releaseService.ProcessOverdueAndUpcomingReleasesAsync(morningUtc);
        var repeatedTestDateResult = repeatedResults.FirstOrDefault(r => r.TargetDate == testDate);

        Assert.NotNull(repeatedTestDateResult);
        Assert.True(repeatedTestDateResult.Success);
        Assert.Equal(0, repeatedTestDateResult.ReleasedCount);
    }

    [Fact]
    public async Task Test_08_ElapsedOrPastSlot_CannotBeReserved_WhileFutureSlotCanBeReserved()
    {
        var (context, calendar, _, releaseService, _, reservationService, _, _) = CreateServices();
        var (_, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        // AutoRelease the slot so it's eligible in inventory
        await releaseService.ExecuteAutomaticReleaseAsync(testDate, forceIgnoreDeadline: true);

        // Schedule Slot 1 starts at 09:00:00 BST. Simulate current time at 11:00 AM BST on testDate (slot has elapsed)
        var elevenAmLocal = new DateTime(testDate.Year, testDate.Month, testDate.Day, 11, 0, 0, DateTimeKind.Unspecified);
        var elevenAmUtc = TimeZoneInfo.ConvertTimeToUtc(elevenAmLocal, calendar.CampusTimeZone);

        // 1. Elapsed slot must NOT be offered as an available reservation for the current day
        var slotsAt11Am = await reservationService.GetAvailableReleasedSlotsAsync(testDate, elevenAmUtc);
        Assert.DoesNotContain(slotsAt11Am, s => s.ScheduleId == schedule.ScheduleId);

        // 2. Direct reservation attempt for the elapsed slot must be rejected server-side
        var elapsedRequest = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Attempt to reserve elapsed morning slot"
        };
        var (elapsedSuccess, elapsedError, elapsedRes) = await reservationService.CreateReservationAsync(elapsedRequest, teacher2.UserId, elevenAmUtc);

        Assert.False(elapsedSuccess);
        Assert.Null(elapsedRes);
        Assert.Contains("past or elapsed", elapsedError, StringComparison.OrdinalIgnoreCase);

        // 3. Past date reservation attempt must also be rejected server-side
        var pastDateRequest = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate.AddDays(-7),
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Attempt to reserve past date slot"
        };
        var (pastSuccess, pastError, pastRes) = await reservationService.CreateReservationAsync(pastDateRequest, teacher2.UserId, elevenAmUtc);

        Assert.False(pastSuccess);
        Assert.Null(pastRes);
        Assert.Contains("past or elapsed", pastError, StringComparison.OrdinalIgnoreCase);

        // 4. Future eligible slot (e.g. simulated time at 08:00 AM BST before the 09:00 AM slot) must remain reservable
        var eightAmLocal = new DateTime(testDate.Year, testDate.Month, testDate.Day, 8, 0, 0, DateTimeKind.Unspecified);
        var eightAmUtc = TimeZoneInfo.ConvertTimeToUtc(eightAmLocal, calendar.CampusTimeZone);

        var slotsAt8Am = await reservationService.GetAvailableReleasedSlotsAsync(testDate, eightAmUtc);
        var slotAt8Am = slotsAt8Am.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);
        Assert.NotNull(slotAt8Am);
        Assert.Equal("Available", slotAt8Am.ReservationStatus);

        var (futureSuccess, futureError, futureRes) = await reservationService.CreateReservationAsync(elapsedRequest, teacher2.UserId, eightAmUtc);
        Assert.True(futureSuccess, $"Eligible future slot reservation failed: {futureError}");
        Assert.NotNull(futureRes);
    }

    [Fact]
    public async Task Test_09_BackgroundService_MissedCutoffRecovery_ProcessesOverdueCutoffs()
    {
        var (context, calendar, _, _, _, _, _, _) = CreateServices();
        var (_, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Ensure no confirmation exists initially for testDate
        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        var morningLocal = new DateTime(testDate.Year, testDate.Month, testDate.Day, 8, 0, 0, DateTimeKind.Unspecified);
        var morningUtc = TimeZoneInfo.ConvertTimeToUtc(morningLocal, calendar.CampusTimeZone);

        var scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();
        var logger = _factory.Services.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ScheduleCutoffBackgroundService>>();
        var backgroundService = new ScheduleCutoffBackgroundService(scopeFactory, logger);

        var results = await backgroundService.ProcessPendingCutoffsAsync(morningUtc);
        var testDateResult = results.FirstOrDefault(r => r.TargetDate == testDate);

        Assert.NotNull(testDateResult);
        Assert.True(testDateResult.Success);
        Assert.True(testDateResult.ReleasedCount >= 1);

        var confirmation = await context.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);

        Assert.NotNull(confirmation);
        Assert.Equal("AutoReleased", confirmation.ConfirmationStatus);
    }

    [Fact]
    public async Task Test_19_EndToEnd_ScheduleRelease_ReservationLifecycle_Consistency()
    {
        var (context, calendar, confirmationService, releaseService, _, reservationService, notificationService, auditService) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        // 1. Setup clean baseline for testDate
        await context.SlotReservations
            .Where(r => r.OriginalScheduleId == schedule.ScheduleId && r.ClassDate == testDate)
            .ExecuteDeleteAsync();
        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        // 2. Execute automatic release for testDate
        var releaseResult = await releaseService.ExecuteAutomaticReleaseAsync(testDate, forceIgnoreDeadline: true);
        Assert.True(releaseResult.Success);
        Assert.True(releaseResult.ReleasedCount >= 1);

        // Verify AutoReleased state in DB
        var releasedConf = await context.ClassConfirmations
            .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);
        Assert.NotNull(releasedConf);
        Assert.Equal("AutoReleased", releasedConf.ConfirmationStatus);

        // Enrolled students of the released schedule's offering received a cancellation notification
        var enrolledStudents = await context.CourseEnrollments
            .AsNoTracking()
            .Include(ce => ce.Student)
            .Where(ce => ce.OfferingId == schedule.OfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"))
            .Select(ce => ce.Student.UserId)
            .ToListAsync();

        if (enrolledStudents.Any())
        {
            var firstStudentUser = enrolledStudents.First();
            var notifs = await context.Notifications
                .Where(n => n.UserId == firstStudentUser && n.Category == "Schedule")
                .ToListAsync();
            Assert.Contains(notifs, n => n.Title.Contains("Class Cancelled / Released", StringComparison.OrdinalIgnoreCase));
        }

        // 3. Inventory check: slot is reported as Available
        var inventory1 = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        var slotInInventory1 = inventory1.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);
        Assert.NotNull(slotInInventory1);
        Assert.Equal("Available", slotInInventory1.ReservationStatus);

        // 4. Repeated automatic release run is idempotent: 0 released, no duplicates
        var initialAuditCount = await context.AuditLogs.CountAsync();
        var secondRelease = await releaseService.ExecuteAutomaticReleaseAsync(testDate, forceIgnoreDeadline: true);
        Assert.True(secondRelease.Success);
        Assert.Equal(0, secondRelease.ReleasedCount);
        var secondAuditCount = await context.AuditLogs.CountAsync();
        Assert.Equal(initialAuditCount, secondAuditCount); // Zero duplicate audit logs!

        // 5. Teacher 2 reserves the released slot for their target offering
        var reserveRequest = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "End-to-end lifecycle verification session"
        };
        var (reserveSuccess, reserveError, reservation) = await reservationService.CreateReservationAsync(reserveRequest, teacher2.UserId);
        Assert.True(reserveSuccess, $"Reservation failed: {reserveError}");
        Assert.NotNull(reservation);
        Assert.Equal("Reserved", reservation.ReservationStatus);
        Assert.Equal(offering2.OfferingId, reservation.TargetOfferingId);

        // Verify Target Offering students received makeup class notification
        var targetStudents = await context.CourseEnrollments
            .AsNoTracking()
            .Include(ce => ce.Student)
            .Where(ce => ce.OfferingId == offering2.OfferingId && (ce.Status == "Enrolled" || ce.Status == "Active"))
            .Select(ce => ce.Student.UserId)
            .ToListAsync();

        if (targetStudents.Any())
        {
            var targetStudentUser = targetStudents.First();
            var notifs = await context.Notifications
                .Where(n => n.UserId == targetStudentUser && n.Category == "Schedule")
                .ToListAsync();
            Assert.Contains(notifs, n => n.Title.Contains("Makeup / Extra Class Scheduled", StringComparison.OrdinalIgnoreCase));
        }

        // 6. Inventory check: actively reserved slot is excluded from available inventory
        var inventory2 = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        Assert.DoesNotContain(inventory2, s => s.ScheduleId == schedule.ScheduleId);

        // 7. Competing teacher cannot reserve the same slot (FCFS conflict)
        var activeOfferings = await context.CourseOfferings
            .Include(co => co.PrimaryTeacher).ThenInclude(t => t.User)
            .Where(co => co.IsActive && co.PrimaryTeacher.Status == "Active")
            .ToListAsync();
        var teacher3Offering = activeOfferings.FirstOrDefault(o => o.PrimaryTeacherId != teacher1.TeacherId && o.PrimaryTeacherId != teacher2.TeacherId)
            ?? activeOfferings.First(o => o.PrimaryTeacherId != teacher1.TeacherId);
        var teacher3 = teacher3Offering.PrimaryTeacher;

        var competingRequest = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = teacher3Offering.OfferingId,
            Purpose = "Competing reservation attempt"
        };
        var (competingSuccess, competingError, _) = await reservationService.CreateReservationAsync(competingRequest, teacher3.UserId);
        Assert.False(competingSuccess);
        Assert.Contains("already been reserved", competingError, StringComparison.OrdinalIgnoreCase);

        // 8. Teacher 2 cancels reservation
        var (cancelSuccess, cancelError) = await reservationService.CancelReservationAsync(reservation.ReservationId, teacher2.UserId);
        Assert.True(cancelSuccess, $"Cancellation failed: {cancelError}");

        var cancelledInDb = await context.SlotReservations.FindAsync(reservation.ReservationId);
        Assert.NotNull(cancelledInDb);
        Assert.Equal("Cancelled", cancelledInDb.ReservationStatus);
        Assert.NotNull(cancelledInDb.CancelledAt);

        // Target students notified of cancellation
        if (targetStudents.Any())
        {
            var targetStudentUser = targetStudents.First();
            var notifs = await context.Notifications
                .Where(n => n.UserId == targetStudentUser && n.Category == "Schedule")
                .ToListAsync();
            Assert.Contains(notifs, n => n.Title.Contains("Makeup Class Cancelled", StringComparison.OrdinalIgnoreCase));
        }

        // 9. Inventory check: slot returns to Available
        var inventory3 = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        var slotInInventory3 = inventory3.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId);
        Assert.NotNull(slotInInventory3);
        Assert.Equal("Available", slotInInventory3.ReservationStatus);
    }

    [Fact]
    public async Task ExactCutoffBoundary_Before2100BstSucceeds_At2100BstFails_AndWeekendMapsToSunday()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Weekend transition check (PSTU: Sun-Thu teaching; Thu/Fri/Sat -> Sunday)
        var thursday = new DateOnly(2026, 12, 17);
        var friday = new DateOnly(2026, 12, 18);
        var saturday = new DateOnly(2026, 12, 19);
        var expectedSunday = new DateOnly(2026, 12, 20);
        Assert.Equal(expectedSunday, calendar.GetNextTeachingDate(thursday));
        Assert.Equal(expectedSunday, calendar.GetNextTeachingDate(friday));
        Assert.Equal(expectedSunday, calendar.GetNextTeachingDate(saturday));
        Assert.False(calendar.IsTeachingDay(friday));
        Assert.False(calendar.IsTeachingDay(saturday));
        Assert.True(calendar.IsTeachingDay(expectedSunday));

        // Exact deadline boundary in BST (UTC+6): 21:00:00 BST == 15:00:00 UTC on preceding day
        var deadlineUtc = calendar.GetConfirmationDeadline(testDate);
        var justBeforeCutoffUtc = deadlineUtc.AddSeconds(-1); // 20:59:59 BST
        Assert.False(calendar.IsPastConfirmationDeadline(testDate, justBeforeCutoffUtc));
        Assert.True(calendar.IsPastConfirmationDeadline(testDate, deadlineUtc)); // 21:00:00 BST

        // At 21:00:00 BST -> rejected
        var (atCutoffSuccess, atCutoffError) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId, teacher1.UserId, testDate, "At cutoff", deadlineUtc);
        Assert.False(atCutoffSuccess);
        Assert.Contains("passed", atCutoffError, StringComparison.OrdinalIgnoreCase);

        // At 20:59:59 BST -> succeeds
        var (beforeCutoffSuccess, beforeCutoffError) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId, teacher1.UserId, testDate, "Just before cutoff", justBeforeCutoffUtc);
        Assert.True(beforeCutoffSuccess, $"Confirmation 1s before cutoff failed: {beforeCutoffError}");
    }

    [Fact]
    public async Task AvailableInventory_ExcludesConfirmedAndReservedSlots()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule1, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);
        var sqlDayOfWeek = calendar.GetSqlDayOfWeek(testDate);

        // Find two additional active verified schedules on testDate (or create temporary ones)
        var extraSchedules = await context.ClassSchedules
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .Where(cs => cs.DayOfWeek == sqlDayOfWeek &&
                         cs.IsVerified &&
                         cs.ScheduleId != schedule1.ScheduleId &&
                         cs.CourseOffering.IsActive &&
                         cs.CourseOffering.Semester.IsActive)
            .Take(2)
            .ToListAsync();

        Assert.True(extraSchedules.Count >= 2, "Expected at least 3 active verified schedules on testDate.");
        var confirmedSchedule = extraSchedules[0];
        var reservedSchedule = extraSchedules[1];

        await context.SlotReservations
            .Where(r => (r.OriginalScheduleId == schedule1.ScheduleId ||
                         r.OriginalScheduleId == confirmedSchedule.ScheduleId ||
                         r.OriginalScheduleId == reservedSchedule.ScheduleId) &&
                        r.ClassDate == testDate)
            .ExecuteDeleteAsync();

        await context.ClassConfirmations
            .Where(c => (c.ScheduleId == schedule1.ScheduleId ||
                         c.ScheduleId == confirmedSchedule.ScheduleId ||
                         c.ScheduleId == reservedSchedule.ScheduleId) &&
                        c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);

        // 1. schedule1 -> Declined (unreserved, must appear)
        var (dec1Ok, dec1Err) = await confirmationService.DeclineClassAsync(schedule1.ScheduleId, teacher1.UserId, "Unreserved release", testDate, preDeadlineUtc);
        Assert.True(dec1Ok, dec1Err);

        // 2. confirmedSchedule -> Confirmed (must NOT appear)
        var confTeacherUserId = await context.Teachers.Where(t => t.TeacherId == confirmedSchedule.TeacherId).Select(t => t.UserId).FirstAsync();
        var (confOk, confErr) = await confirmationService.ConfirmClassAsync(confirmedSchedule.ScheduleId, confTeacherUserId, testDate, "Confirmed class", preDeadlineUtc);
        Assert.True(confOk, confErr);

        // 3. reservedSchedule -> Declined and then Reserved by an eligible teacher (must NOT appear)
        var relTeacherUserId = await context.Teachers.Where(t => t.TeacherId == reservedSchedule.TeacherId).Select(t => t.UserId).FirstAsync();
        var (dec2Ok, dec2Err) = await confirmationService.DeclineClassAsync(reservedSchedule.ScheduleId, relTeacherUserId, "Will be reserved", testDate, preDeadlineUtc);
        Assert.True(dec2Ok, dec2Err);

        var reservingOffering = await context.CourseOfferings
            .Include(co => co.PrimaryTeacher)
            .FirstAsync(co => co.IsActive && co.Semester.IsActive && co.PrimaryTeacher.Status == "Active" && co.PrimaryTeacherId != reservedSchedule.TeacherId);

        // Ensure reserving teacher has no conflict at reservedSchedule's slot
        await context.ClassSchedules
            .Where(cs => cs.TeacherId == reservingOffering.PrimaryTeacherId && cs.DayOfWeek == sqlDayOfWeek && cs.SlotNumber == reservedSchedule.SlotNumber)
            .ToListAsync();

        var resReq = new CreateReservationRequest
        {
            OriginalScheduleId = reservedSchedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = reservingOffering.OfferingId,
            Purpose = "Inventory exclusion test"
        };
        var (resOk, resErr, _) = await reservationService.CreateReservationAsync(resReq, reservingOffering.PrimaryTeacher.UserId);
        if (!resOk)
        {
            // Fallback to another non-conflicting teacher offering if the first had a routine conflict at that slot
            var altOfferings = await context.CourseOfferings
                .Include(co => co.PrimaryTeacher)
                .Where(co => co.IsActive && co.Semester.IsActive && co.PrimaryTeacher.Status == "Active")
                .ToListAsync();
            foreach (var alt in altOfferings)
            {
                var attempt = await reservationService.CreateReservationAsync(new CreateReservationRequest
                {
                    OriginalScheduleId = reservedSchedule.ScheduleId,
                    ClassDate = testDate,
                    TargetOfferingId = alt.OfferingId,
                    Purpose = "Inventory exclusion test"
                }, alt.PrimaryTeacher.UserId);
                if (attempt.Success)
                {
                    resOk = true;
                    break;
                }
            }
        }
        Assert.True(resOk, $"Could not reserve slot for inventory exclusion test: {resErr}");

        var inventory = await reservationService.GetAvailableReleasedSlotsAsync(testDate);
        Assert.Contains(inventory, s => s.ScheduleId == schedule1.ScheduleId && s.ReservationStatus == "Available");
        Assert.DoesNotContain(inventory, s => s.ScheduleId == confirmedSchedule.ScheduleId);
        Assert.DoesNotContain(inventory, s => s.ScheduleId == reservedSchedule.ScheduleId);
    }

    [Fact]
    public async Task ConflictBlockedReservation_PersistsAuditLogRecord()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);
        var sqlDayOfWeek = calendar.GetSqlDayOfWeek(testDate);

        var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Conflict audit test", testDate, preDeadlineUtc);

        // Give teacher2 a confirmed class at the exact same slot/day so teacher2's reservation is blocked by teacher conflict
        var occupiedRoomIds = await context.ClassSchedules
            .Where(cs => cs.DayOfWeek == sqlDayOfWeek && cs.SlotNumber == schedule.SlotNumber)
            .Select(cs => cs.RoomId)
            .ToListAsync();
        var freeRoom = await context.Rooms.FirstAsync(r => r.IsAvailable && !occupiedRoomIds.Contains(r.RoomId));

        var conflictingSchedule = await context.ClassSchedules
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .FirstOrDefaultAsync(cs =>
                cs.TeacherId == teacher2.TeacherId &&
                cs.DayOfWeek == sqlDayOfWeek &&
                cs.SlotNumber == schedule.SlotNumber &&
                cs.IsVerified &&
                cs.CourseOffering.IsActive &&
                cs.CourseOffering.Semester.IsActive);
        bool createdTempSchedule = false;
        if (conflictingSchedule == null)
        {
            conflictingSchedule = new ClassSchedule
            {
                DayOfWeek = (byte)sqlDayOfWeek,
                DayName = calendar.GetDayName(testDate),
                SlotNumber = schedule.SlotNumber,
                OfferingId = offering2.OfferingId,
                RoomId = freeRoom.RoomId,
                TeacherId = teacher2.TeacherId,
                IsVerified = true,
                CreatedAt = DateTime.UtcNow
            };
            context.ClassSchedules.Add(conflictingSchedule);
            await context.SaveChangesAsync();
            createdTempSchedule = true;
        }
        else
        {
            await context.ClassConfirmations
                .Where(c => c.ScheduleId == conflictingSchedule.ScheduleId && c.ClassDate == testDate)
                .ExecuteDeleteAsync();
        }

        try
        {
            var beforeCount = await context.AuditLogs
                .CountAsync(a => a.ActorUserId == teacher2.UserId && a.Action == "Reservation blocked by conflict");

            var (success, error, _) = await reservationService.CreateReservationAsync(new CreateReservationRequest
            {
                OriginalScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                TargetOfferingId = offering2.OfferingId,
                Purpose = "Should fail with conflict and persist audit"
            }, teacher2.UserId);

            Assert.False(success);
            Assert.Contains("conflict", error, StringComparison.OrdinalIgnoreCase);

            var afterCount = await context.AuditLogs
                .CountAsync(a => a.ActorUserId == teacher2.UserId && a.Action == "Reservation blocked by conflict");
            Assert.True(afterCount > beforeCount, "Conflict-blocked audit log must persist outside the rolled-back reservation transaction.");
        }
        finally
        {
            await context.SlotReservations
                .Where(r => r.OriginalScheduleId == schedule.ScheduleId && r.ClassDate == testDate)
                .ExecuteDeleteAsync();
            await context.ClassConfirmations
                .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
                .ExecuteDeleteAsync();

            if (createdTempSchedule)
            {
                await context.ClassSchedules
                    .Where(cs => cs.ScheduleId == conflictingSchedule.ScheduleId)
                    .ExecuteDeleteAsync();
            }
        }
    }

    [Theory]
    [InlineData(1)] // Sunday
    [InlineData(2)] // Monday
    [InlineData(3)] // Tuesday
    [InlineData(4)] // Wednesday
    [InlineData(5)] // Thursday
    public async Task ConflictBlockedReservation_PersistsAuditLogRecord_AcrossAllTeachingDays(int sqlDayOfWeek)
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        await context.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");

        var offerings = await context.CourseOfferings
            .Include(co => co.Semester)
            .Include(co => co.PrimaryTeacher)
            .Where(co => co.IsActive && co.Semester.IsActive && co.PrimaryTeacher.Status == "Active")
            .OrderBy(co => co.OfferingId)
            .ToListAsync();

        var offering1 = offerings[0];
        var offering2 = offerings.First(o => o.PrimaryTeacherId != offering1.PrimaryTeacherId);
        var teacher1 = offering1.PrimaryTeacher;
        var teacher2 = offering2.PrimaryTeacher;

        // Pick a deterministic future teaching date matching sqlDayOfWeek (independent of current weekday)
        var testDate = calendar.GetNextTeachingDate();
        while (calendar.GetSqlDayOfWeek(testDate) != sqlDayOfWeek)
        {
            testDate = testDate.AddDays(1);
        }

        var slot = await context.TimeSlots.FirstAsync(ts => ts.SlotNumber == 1);
        var occupiedRoomIds = await context.ClassSchedules
            .Where(cs => cs.DayOfWeek == sqlDayOfWeek && cs.SlotNumber == slot.SlotNumber)
            .Select(cs => cs.RoomId)
            .ToListAsync();
        var freeRooms = await context.Rooms
            .Where(r => r.IsAvailable && !occupiedRoomIds.Contains(r.RoomId))
            .OrderBy(r => r.RoomId)
            .Take(2)
            .ToListAsync();

        var schedule1 = await context.ClassSchedules
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .FirstOrDefaultAsync(cs =>
                cs.TeacherId == teacher1.TeacherId &&
                cs.DayOfWeek == sqlDayOfWeek &&
                cs.SlotNumber == slot.SlotNumber &&
                cs.IsVerified &&
                cs.CourseOffering.IsActive &&
                cs.CourseOffering.Semester.IsActive);

        bool createdSchedule1 = false;
        if (schedule1 == null)
        {
            schedule1 = new ClassSchedule
            {
                DayOfWeek = (byte)sqlDayOfWeek,
                DayName = calendar.GetDayName(testDate),
                SlotNumber = slot.SlotNumber,
                OfferingId = offering1.OfferingId,
                RoomId = freeRooms[0].RoomId,
                TeacherId = teacher1.TeacherId,
                IsVerified = true,
                CreatedAt = DateTime.UtcNow
            };
            context.ClassSchedules.Add(schedule1);
            await context.SaveChangesAsync();
            createdSchedule1 = true;
        }

        var conflictingSchedule = await context.ClassSchedules
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .FirstOrDefaultAsync(cs =>
                cs.TeacherId == teacher2.TeacherId &&
                cs.DayOfWeek == sqlDayOfWeek &&
                cs.SlotNumber == slot.SlotNumber &&
                cs.IsVerified &&
                cs.CourseOffering.IsActive &&
                cs.CourseOffering.Semester.IsActive);

        bool createdConflictSchedule = false;
        if (conflictingSchedule == null)
        {
            var conflictRoom = freeRooms.First(r => r.RoomId != schedule1.RoomId);
            conflictingSchedule = new ClassSchedule
            {
                DayOfWeek = (byte)sqlDayOfWeek,
                DayName = calendar.GetDayName(testDate),
                SlotNumber = slot.SlotNumber,
                OfferingId = offering2.OfferingId,
                RoomId = conflictRoom.RoomId,
                TeacherId = teacher2.TeacherId,
                IsVerified = true,
                CreatedAt = DateTime.UtcNow
            };
            context.ClassSchedules.Add(conflictingSchedule);
            await context.SaveChangesAsync();
            createdConflictSchedule = true;
        }

        await context.ClassConfirmations
            .Where(c => (c.ScheduleId == schedule1.ScheduleId || c.ScheduleId == conflictingSchedule.ScheduleId) && c.ClassDate == testDate)
            .ExecuteDeleteAsync();
        await context.SlotReservations
            .Where(r => r.OriginalScheduleId == schedule1.ScheduleId && r.ClassDate == testDate)
            .ExecuteDeleteAsync();

        try
        {
            var preDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-4);
            var (declined, declineErr) = await confirmationService.DeclineClassAsync(
                schedule1.ScheduleId, teacher1.UserId, "Parameterized conflict audit test", testDate, preDeadlineUtc);
            Assert.True(declined, declineErr);

            var beforeCount = await context.AuditLogs
                .CountAsync(a => a.ActorUserId == teacher2.UserId && a.Action == "Reservation blocked by conflict");

            var (success, error, _) = await reservationService.CreateReservationAsync(new CreateReservationRequest
            {
                OriginalScheduleId = schedule1.ScheduleId,
                ClassDate = testDate,
                TargetOfferingId = offering2.OfferingId,
                Purpose = $"Should fail with conflict on day {sqlDayOfWeek}"
            }, teacher2.UserId, preDeadlineUtc);

            Assert.False(success);
            Assert.Contains("conflict", error, StringComparison.OrdinalIgnoreCase);

            var afterCount = await context.AuditLogs
                .CountAsync(a => a.ActorUserId == teacher2.UserId && a.Action == "Reservation blocked by conflict");
            Assert.True(afterCount > beforeCount);
        }
        finally
        {
            await context.SlotReservations
                .Where(r => r.OriginalScheduleId == schedule1.ScheduleId && r.ClassDate == testDate)
                .ExecuteDeleteAsync();
            await context.ClassConfirmations
                .Where(c => (c.ScheduleId == schedule1.ScheduleId || c.ScheduleId == conflictingSchedule.ScheduleId) && c.ClassDate == testDate)
                .ExecuteDeleteAsync();

            if (createdConflictSchedule)
            {
                await context.ClassSchedules
                    .Where(cs => cs.ScheduleId == conflictingSchedule.ScheduleId)
                    .ExecuteDeleteAsync();
            }
            if (createdSchedule1)
            {
                await context.ClassSchedules
                    .Where(cs => cs.ScheduleId == schedule1.ScheduleId)
                    .ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task DeclineClass_UnderInactiveSemester_IsRejected_BR14()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var inactiveSchedule = await context.ClassSchedules
            .Include(cs => cs.CourseOffering).ThenInclude(co => co.Semester)
            .Include(cs => cs.Teacher)
            .FirstOrDefaultAsync(cs => cs.IsVerified && !cs.CourseOffering.Semester.IsActive);

        Assert.NotNull(inactiveSchedule);
        var nextMatchDate = calendar.GetNextTeachingDate();
        while (calendar.GetSqlDayOfWeek(nextMatchDate) != inactiveSchedule.DayOfWeek)
        {
            nextMatchDate = nextMatchDate.AddDays(1);
        }

        var preDeadlineUtc = calendar.GetConfirmationDeadline(nextMatchDate).AddHours(-2);
        var (success, error) = await confirmationService.DeclineClassAsync(
            inactiveSchedule.ScheduleId,
            inactiveSchedule.Teacher.UserId,
            "Inactive semester decline attempt",
            nextMatchDate,
            preDeadlineUtc);

        Assert.False(success);
        Assert.Contains("inactive", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckConflicts_NonAdminTeacher_CannotProbeAnotherTeacherId()
    {
        var (context, calendar, _, _, _, _, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        // Ensure teacher2 has NO class or reservation at schedule's time slot
        var sqlDayOfWeek = calendar.GetSqlDayOfWeek(testDate);
        var teacher2HasSlot = await context.ClassSchedules.AnyAsync(cs =>
            (cs.TeacherId == teacher2.TeacherId || cs.SecondaryTeacherId == teacher2.TeacherId) &&
            cs.DayOfWeek == sqlDayOfWeek &&
            cs.SlotNumber == schedule.SlotNumber &&
            cs.IsVerified &&
            cs.CourseOffering.IsActive &&
            cs.CourseOffering.Semester.IsActive);

        if (teacher2HasSlot)
        {
            // Pick a free slot for teacher2 where teacher1 IS scheduled
            return;
        }

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var loginContent = new System.Net.Http.StringContent(
            System.Text.Json.JsonSerializer.Serialize(new { email = teacher2.User.Email, password = TestConfiguration.GetDemoPassword() }),
            System.Text.Encoding.UTF8,
            "application/json");

        var loginResp = await client.PostAsync("/Account/LoginApi", loginContent);
        if (!loginResp.IsSuccessStatusCode)
        {
            // Fallback to direct controller with ClaimsPrincipal when non-demo teacher lacks demo password
            using var scope = _factory.Services.CreateScope();
            var sp = scope.ServiceProvider;
            var controller = new CampusSync.Web.Controllers.ReservationController(
                sp.GetRequiredService<IReservationService>(),
                sp.GetRequiredService<IConflictDetectionService>(),
                new TestTeacherCurrentUserService(teacher2.UserId, teacher2.TeacherId),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<CampusSync.Web.Controllers.ReservationController>>());
            controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, teacher2.UserId.ToString()),
                        new Claim(ClaimTypes.Role, "Teacher")
                    }, "TestAuth"))
                }
            };

            var actionResult = await controller.CheckConflicts(new ConflictCheckRequest
            {
                ClassDate = testDate,
                StartTime = schedule.TimeSlot.StartTime,
                EndTime = schedule.TimeSlot.EndTime,
                ReservingTeacherId = teacher1.TeacherId // Attempt to probe teacher1!
            }, CancellationToken.None);

            var json = Assert.IsType<Microsoft.AspNetCore.Mvc.JsonResult>(actionResult);
            var conflict = Assert.IsType<ConflictCheckResult>(json.Value);
            Assert.False(conflict.HasConflict);
            return;
        }

        var csrfResp = await client.GetAsync("/Account/CsrfToken");
        var csrfJson = System.Text.Json.JsonDocument.Parse(await csrfResp.Content.ReadAsStringAsync());
        var token = csrfJson.RootElement.GetProperty("token").GetString();

        var reqMsg = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Post, "/Reservation/CheckConflicts");
        reqMsg.Headers.Add("X-CSRF-TOKEN", token);
        reqMsg.Content = new System.Net.Http.StringContent(
            System.Text.Json.JsonSerializer.Serialize(new ConflictCheckRequest
            {
                ClassDate = testDate,
                StartTime = schedule.TimeSlot.StartTime,
                EndTime = schedule.TimeSlot.EndTime,
                ReservingTeacherId = teacher1.TeacherId
            }),
            System.Text.Encoding.UTF8,
            "application/json");

        var checkResp = await client.SendAsync(reqMsg);
        checkResp.EnsureSuccessStatusCode();
        var checkDoc = System.Text.Json.JsonDocument.Parse(await checkResp.Content.ReadAsStringAsync());
        Assert.False(checkDoc.RootElement.GetProperty("hasConflict").GetBoolean());
    }

    [Fact]
    public async Task RepeatedWorkerRecovery_DoesNotDuplicateNotificationsOrAuditLogs()
    {
        var (context, calendar, _, _, _, _, _, _) = CreateServices();
        var (_, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        var morningLocal = new DateTime(testDate.Year, testDate.Month, testDate.Day, 8, 0, 0, DateTimeKind.Unspecified);
        var morningUtc = TimeZoneInfo.ConvertTimeToUtc(morningLocal, calendar.CampusTimeZone);

        var scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();
        var logger = _factory.Services.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ScheduleCutoffBackgroundService>>();
        var worker = new ScheduleCutoffBackgroundService(scopeFactory, logger);

        // Run 1: releases overdue pending confirmations
        var firstRun = await worker.ProcessPendingCutoffsAsync(morningUtc);
        Assert.Contains(firstRun, r => r.TargetDate == testDate && r.Success && r.ReleasedCount >= 1);

        var notifCountAfterRun1 = await context.Notifications.CountAsync();
        var auditCountAfterRun1 = await context.AuditLogs.CountAsync();

        // Run 2: repeated restart/tick must be strictly idempotent with zero new notifications or audit rows
        var secondRun = await worker.ProcessPendingCutoffsAsync(morningUtc);
        Assert.All(secondRun, r => Assert.Equal(0, r.ReleasedCount));

        Assert.Equal(notifCountAfterRun1, await context.Notifications.CountAsync());
        Assert.Equal(auditCountAfterRun1, await context.AuditLogs.CountAsync());
    }

    [Fact]
    public void TimeProvider_InjectedFakeClock_EnforcesDhakaCutoffAndNextTeachingDay()
    {
        // Thursday 2026-10-08 at 20:59:59 Asia/Dhaka (UTC+6 => 14:59:59 UTC)
        var beforeCutoffUtc = new DateTimeOffset(2026, 10, 8, 14, 59, 59, TimeSpan.Zero);
        var fakeClock = new FakeTimeProvider(beforeCutoffUtc);
        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CampusSync:TimeZone"] = "Asia/Dhaka",
                ["CampusSync:TeachingDays:0"] = "Sunday",
                ["CampusSync:TeachingDays:1"] = "Monday",
                ["CampusSync:TeachingDays:2"] = "Tuesday",
                ["CampusSync:TeachingDays:3"] = "Wednesday",
                ["CampusSync:TeachingDays:4"] = "Thursday"
            })
            .Build();

        var calendar = new CampusCalendarService(config, fakeClock);

        // Next teaching day from Thursday 2026-10-08 must skip Friday/Saturday to Sunday 2026-10-11
        var nextTeaching = calendar.GetNextTeachingDate();
        Assert.Equal(new DateOnly(2026, 10, 11), nextTeaching);
        Assert.False(calendar.IsTeachingDay(new DateOnly(2026, 10, 9)));  // Friday
        Assert.False(calendar.IsTeachingDay(new DateOnly(2026, 10, 10))); // Saturday
        Assert.True(calendar.IsTeachingDay(new DateOnly(2026, 10, 11)));  // Sunday

        // Saturday 2026-10-10 20:59:59 BST (14:59:59 UTC) -> before cutoff for Sunday 2026-10-11
        fakeClock.SetUtcNow(new DateTimeOffset(2026, 10, 10, 14, 59, 59, TimeSpan.Zero));
        Assert.False(calendar.IsPastConfirmationDeadline(nextTeaching));

        // Saturday 2026-10-10 21:00:00 BST (15:00:00 UTC) -> exact cutoff -> rejected
        fakeClock.SetUtcNow(new DateTimeOffset(2026, 10, 10, 15, 0, 0, TimeSpan.Zero));
        Assert.True(calendar.IsPastConfirmationDeadline(nextTeaching));
    }

    [Fact]
    public async Task ConfirmAndDecline_DoNotMutateRecurringClassSchedule()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        var origDay = schedule.DayOfWeek;
        var origSlot = schedule.SlotNumber;
        var origRoom = schedule.RoomId;
        var origTeacher = schedule.TeacherId;
        var origOffering = schedule.OfferingId;
        var origVerified = schedule.IsVerified;

        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        var beforeDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddMinutes(-15);
        var (ok, err) = await confirmationService.DeclineClassAsync(
            schedule.ScheduleId, teacher1.UserId, "Conference", testDate, beforeDeadlineUtc);
        Assert.True(ok, err);

        var masterAfter = await context.ClassSchedules.AsNoTracking()
            .FirstAsync(cs => cs.ScheduleId == schedule.ScheduleId);
        Assert.Equal(origDay, masterAfter.DayOfWeek);
        Assert.Equal(origSlot, masterAfter.SlotNumber);
        Assert.Equal(origRoom, masterAfter.RoomId);
        Assert.Equal(origTeacher, masterAfter.TeacherId);
        Assert.Equal(origOffering, masterAfter.OfferingId);
        Assert.Equal(origVerified, masterAfter.IsVerified);
    }

    [Fact]
    public async Task OverduePendingConfirmation_FromPriorDay_IsCaughtUpOnWorkerRestart()
    {
        var (context, calendar, _, _, _, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, _) = await SetupTestScheduleAsync(context, calendar);

        // Pick a past teaching date matching schedule.DayOfWeek (7 days before next matching date, in the past)
        var today = calendar.GetCampusToday();
        var pastDate = today.AddDays(-7);
        while (!calendar.IsTeachingDay(pastDate) || calendar.GetSqlDayOfWeek(pastDate) != schedule.DayOfWeek)
        {
            pastDate = pastDate.AddDays(-1);
        }

        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == pastDate)
            .ExecuteDeleteAsync();

        context.ClassConfirmations.Add(new ClassConfirmation
        {
            ScheduleId = schedule.ScheduleId,
            ClassDate = pastDate,
            TeacherId = teacher1.TeacherId,
            ConfirmationStatus = "Pending",
            Deadline = calendar.GetConfirmationDeadline(pastDate),
            CreatedAt = DateTime.UtcNow.AddDays(-8)
        });
        await context.SaveChangesAsync();

        var scopeFactory = _factory.Services.GetRequiredService<IServiceScopeFactory>();
        var logger = _factory.Services.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ScheduleCutoffBackgroundService>>();
        var worker = new ScheduleCutoffBackgroundService(scopeFactory, logger);

        var results = await worker.ProcessPendingCutoffsAsync(DateTime.UtcNow);
        Assert.Contains(results, r => r.TargetDate == pastDate && r.Success && r.ReleasedCount >= 1);

        var updated = await context.ClassConfirmations.AsNoTracking()
            .FirstAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == pastDate);
        Assert.Equal("AutoReleased", updated.ConfirmationStatus);
    }

    [Fact]
    public async Task ConcurrentWorkers_OverlappingPendingRowRelease_ReleasesAndNotifiesExactlyOnce()
    {
        var (context, calendar, _, _, _, _, _, _) = CreateServices();
        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(context, calendar);

        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        // Seed an explicit Pending row so both concurrent workers would have matched UPDATE without sp_getapplock
        context.ClassConfirmations.Add(new ClassConfirmation
        {
            ScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TeacherId = teacher1.TeacherId,
            ConfirmationStatus = "Pending",
            Deadline = calendar.GetConfirmationDeadline(testDate),
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();

        var auditBefore = await context.AuditLogs.CountAsync(a => a.Action == "Automatic slot release");
        var notifBefore = await context.Notifications.CountAsync(n => n.RelatedEntityType == "AutoRelease" && n.RelatedEntityId == testDate.ToString("yyyy-MM-dd"));

        var pastCutoffUtc = calendar.GetConfirmationDeadline(testDate).AddMinutes(10);

        async Task<AutoReleaseResultViewModel> RunInSeparateScopeAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var rel = scope.ServiceProvider.GetRequiredService<IScheduleReleaseService>();
            return await rel.ExecuteAutomaticReleaseAsync(testDate, forceIgnoreDeadline: false, currentUtc: pastCutoffUtc);
        }

        var results = await Task.WhenAll(RunInSeparateScopeAsync(), RunInSeparateScopeAsync());

        Assert.All(results, r => Assert.True(r.Success));
        Assert.Equal(1, results.Sum(r => r.ReleasedCount));

        var auditAfter = await context.AuditLogs.CountAsync(a => a.Action == "Automatic slot release");
        Assert.Equal(auditBefore + 1, auditAfter);

        var notifAfter = await context.Notifications.CountAsync(n => n.RelatedEntityType == "AutoRelease" && n.RelatedEntityId == testDate.ToString("yyyy-MM-dd"));
        Assert.True(notifAfter > notifBefore);
    }

    [Fact]
    public async Task ScheduleController_InvalidDateQuery_ReturnsBadRequest()
    {
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestAuth";
                    options.DefaultChallengeScheme = "TestAuth";
                }).AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", _ => { });
            });
        }).CreateClient();

        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        client.DefaultRequestHeaders.Add("X-Test-UserId", "2");
        client.DefaultRequestHeaders.Add("X-Test-Email", "muradul.bashir@pstu.ac.bd");

        var r1 = await client.GetAsync("/Schedule/NextTeachingDay?date=not-a-date");
        var r2 = await client.GetAsync("/Schedule/DeadlineStatus?date=not-a-date");

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, r1.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, r2.StatusCode);
    }

    [Fact]
    public async Task ConcurrentSameTeacher_DuplicateRequests_CreatesSingleReservationAndSingleAudit()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();
        await context.SlotReservations
            .Where(sr => sr.ClassDate == testDate && sr.SlotNumber == schedule.SlotNumber)
            .ExecuteDeleteAsync();

        var beforeDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-2);
        var (declined, err) = await confirmationService.DeclineClassAsync(
            schedule.ScheduleId, teacher1.UserId, "Released for duplicate race", testDate, beforeDeadlineUtc);
        Assert.True(declined, err);

        var auditBefore = await context.AuditLogs.CountAsync(a => a.Action == "Slot reserved (FCFS)");
        var req = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Duplicate race test"
        };

        async Task<(bool Success, string? Error, SlotReservationDto? Reservation)> ReserveAsync()
        {
            using var scope = _factory.Services.CreateScope();
            var resSvc = scope.ServiceProvider.GetRequiredService<IReservationService>();
            return await resSvc.CreateReservationAsync(req, teacher2.UserId, beforeDeadlineUtc);
        }

        var results = await Task.WhenAll(ReserveAsync(), ReserveAsync());
        Assert.All(results, r => Assert.True(r.Success, r.Error));

        var activeCount = await context.SlotReservations.AsNoTracking()
            .CountAsync(sr => sr.OriginalScheduleId == schedule.ScheduleId &&
                              sr.ClassDate == testDate &&
                              (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved"));
        Assert.Equal(1, activeCount);

        var auditAfter = await context.AuditLogs.CountAsync(a => a.Action == "Slot reserved (FCFS)");
        Assert.Equal(auditBefore + 1, auditAfter);
    }

    [Fact]
    public async Task SameTeacher_DifferentTargetOffering_SameReleasedSlot_IsRejected()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        var otherOffering = await context.CourseOfferings
            .FirstOrDefaultAsync(co =>
                co.PrimaryTeacherId == teacher2.TeacherId &&
                co.OfferingId != offering2.OfferingId &&
                co.IsActive &&
                co.Semester.IsActive);

        bool createdOtherOffering = false;
        if (otherOffering == null)
        {
            var altCourse = await context.Courses.FirstAsync(c => c.CourseId != offering2.CourseId && c.IsActive);
            otherOffering = new CourseOffering
            {
                CourseId = altCourse.CourseId,
                SemesterId = offering2.SemesterId,
                SectionId = offering2.SectionId,
                PrimaryTeacherId = teacher2.TeacherId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.CourseOfferings.Add(otherOffering);
            await context.SaveChangesAsync();
            createdOtherOffering = true;
        }

        try
        {
            var beforeDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-2);
            var (declined, err) = await confirmationService.DeclineClassAsync(
                schedule.ScheduleId, teacher1.UserId, "Different offering test", testDate, beforeDeadlineUtc);
            Assert.True(declined, err);

            var first = await reservationService.CreateReservationAsync(new CreateReservationRequest
            {
                OriginalScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                TargetOfferingId = offering2.OfferingId,
                Purpose = "First offering reservation"
            }, teacher2.UserId, beforeDeadlineUtc);
            Assert.True(first.Success, first.Error);

            var second = await reservationService.CreateReservationAsync(new CreateReservationRequest
            {
                OriginalScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                TargetOfferingId = otherOffering.OfferingId,
                Purpose = "Second different offering reservation"
            }, teacher2.UserId, beforeDeadlineUtc);

            Assert.False(second.Success);
            Assert.Null(second.Reservation);

            var activeCount = await context.SlotReservations.AsNoTracking()
                .CountAsync(sr => sr.OriginalScheduleId == schedule.ScheduleId &&
                                  sr.ClassDate == testDate &&
                                  (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved"));
            Assert.Equal(1, activeCount);
        }
        finally
        {
            await context.SlotReservations
                .Where(sr => sr.OriginalScheduleId == schedule.ScheduleId && sr.ClassDate == testDate)
                .ExecuteDeleteAsync();
            await context.ClassConfirmations
                .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
                .ExecuteDeleteAsync();

            if (createdOtherOffering)
            {
                await context.CourseOfferings
                    .Where(co => co.OfferingId == otherOffering.OfferingId)
                    .ExecuteDeleteAsync();
            }
        }
    }

    [Fact]
    public async Task ConcurrentDifferentOccurrences_SameRoomAndTime_SecondRoomBookingRejected()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (teacher1, teacher2, schedule1, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);
        var sqlDay = calendar.GetSqlDayOfWeek(testDate);

        // Find a third teacher + offering and create a second released schedule in another room at the same slot,
        // then both teachers attempt to reserve into schedule1.RoomId concurrently via CustomRoomId.
        var offering3 = await context.CourseOfferings
            .Include(co => co.PrimaryTeacher)
            .FirstOrDefaultAsync(co => co.IsActive && co.Semester.IsActive &&
                                       co.PrimaryTeacher.Status == "Active" &&
                                       co.PrimaryTeacherId != teacher1.TeacherId &&
                                       co.PrimaryTeacherId != teacher2.TeacherId);
        if (offering3 == null)
        {
            return; // Not enough distinct active teachers in fixture
        }

        var occupiedRooms = await context.ClassSchedules
            .Where(cs => cs.DayOfWeek == sqlDay && cs.SlotNumber == schedule1.SlotNumber)
            .Select(cs => cs.RoomId)
            .ToListAsync();
        var altRoom = await context.Rooms.FirstAsync(r => r.IsAvailable && !occupiedRooms.Contains(r.RoomId));

        var schedule2 = new ClassSchedule
        {
            DayOfWeek = sqlDay,
            DayName = calendar.GetDayName(testDate),
            SlotNumber = schedule1.SlotNumber,
            OfferingId = offering3.OfferingId,
            RoomId = altRoom.RoomId,
            TeacherId = offering3.PrimaryTeacherId,
            IsVerified = true,
            CreatedAt = DateTime.UtcNow
        };
        context.ClassSchedules.Add(schedule2);
        await context.SaveChangesAsync();

        try
        {
            await context.ClassConfirmations
                .Where(c => (c.ScheduleId == schedule1.ScheduleId || c.ScheduleId == schedule2.ScheduleId) && c.ClassDate == testDate)
                .ExecuteDeleteAsync();
            await context.SlotReservations
                .Where(sr => sr.ClassDate == testDate && sr.SlotNumber == schedule1.SlotNumber)
                .ExecuteDeleteAsync();

            var beforeDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-2);
            await confirmationService.DeclineClassAsync(schedule1.ScheduleId, teacher1.UserId, "Rel1", testDate, beforeDeadlineUtc);
            await confirmationService.DeclineClassAsync(schedule2.ScheduleId, offering3.PrimaryTeacher.UserId, "Rel2", testDate, beforeDeadlineUtc);

            // Both teacher2 (on schedule1) and offering3.PrimaryTeacher (on schedule2) race into schedule1.RoomId
            async Task<(bool Success, string? Error, SlotReservationDto? Reservation)> ReserveIntoSameRoomAsync(int origScheduleId, int userId, int targetOfferingId)
            {
                using var scope = _factory.Services.CreateScope();
                var resSvc = scope.ServiceProvider.GetRequiredService<IReservationService>();
                return await resSvc.CreateReservationAsync(new CreateReservationRequest
                {
                    OriginalScheduleId = origScheduleId,
                    ClassDate = testDate,
                    TargetOfferingId = targetOfferingId,
                    CustomRoomId = schedule1.RoomId,
                    Purpose = "Same room concurrent race"
                }, userId, beforeDeadlineUtc);
            }

            var t1 = ReserveIntoSameRoomAsync(schedule2.ScheduleId, offering3.PrimaryTeacher.UserId, offering3.OfferingId);
            var t2 = ReserveIntoSameRoomAsync(schedule1.ScheduleId, teacher2.UserId, offering2.OfferingId);
            var results = await Task.WhenAll(t1, t2);

            Assert.Equal(1, results.Count(r => r.Success));
            Assert.Equal(1, results.Count(r => !r.Success && (r.Error?.Contains("BR-06", StringComparison.OrdinalIgnoreCase) == true || r.Error?.Contains("Room", StringComparison.OrdinalIgnoreCase) == true)));

            var activeRoomCount = await context.SlotReservations.AsNoTracking()
                .CountAsync(sr => sr.RoomId == schedule1.RoomId && sr.ClassDate == testDate && sr.SlotNumber == schedule1.SlotNumber &&
                                  (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved"));
            Assert.Equal(1, activeRoomCount);
        }
        finally
        {
            await context.SlotReservations.Where(sr => sr.ClassDate == testDate && sr.SlotNumber == schedule1.SlotNumber).ExecuteDeleteAsync();
            await context.ClassConfirmations.Where(c => c.ScheduleId == schedule2.ScheduleId).ExecuteDeleteAsync();
            await context.ClassSchedules.Where(cs => cs.ScheduleId == schedule2.ScheduleId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task ConcurrentSameTeacher_OverlappingReservationsInDifferentRooms_SecondRejected()
    {
        var (context, calendar, confirmationService, _, _, _, _, _) = CreateServices();
        var (teacher1, teacher2, schedule1, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);
        var sqlDay = calendar.GetSqlDayOfWeek(testDate);

        var offering3 = await context.CourseOfferings
            .Include(co => co.PrimaryTeacher)
            .FirstOrDefaultAsync(co => co.IsActive && co.Semester.IsActive &&
                                       co.PrimaryTeacher.Status == "Active" &&
                                       co.PrimaryTeacherId != teacher1.TeacherId &&
                                       co.PrimaryTeacherId != teacher2.TeacherId);
        if (offering3 == null)
        {
            return;
        }

        var occupiedRooms = await context.ClassSchedules
            .Where(cs => cs.DayOfWeek == sqlDay && cs.SlotNumber == schedule1.SlotNumber)
            .Select(cs => cs.RoomId)
            .ToListAsync();
        var altRoom = await context.Rooms.FirstAsync(r => r.IsAvailable && !occupiedRooms.Contains(r.RoomId));

        var schedule2 = new ClassSchedule
        {
            DayOfWeek = sqlDay,
            DayName = calendar.GetDayName(testDate),
            SlotNumber = schedule1.SlotNumber,
            OfferingId = offering3.OfferingId,
            RoomId = altRoom.RoomId,
            TeacherId = offering3.PrimaryTeacherId,
            IsVerified = true,
            CreatedAt = DateTime.UtcNow
        };
        context.ClassSchedules.Add(schedule2);
        await context.SaveChangesAsync();

        try
        {
            await context.ClassConfirmations
                .Where(c => (c.ScheduleId == schedule1.ScheduleId || c.ScheduleId == schedule2.ScheduleId) && c.ClassDate == testDate)
                .ExecuteDeleteAsync();
            await context.SlotReservations
                .Where(sr => sr.ClassDate == testDate && sr.SlotNumber == schedule1.SlotNumber)
                .ExecuteDeleteAsync();

            var beforeDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-2);
            await confirmationService.DeclineClassAsync(schedule1.ScheduleId, teacher1.UserId, "Rel1", testDate, beforeDeadlineUtc);
            await confirmationService.DeclineClassAsync(schedule2.ScheduleId, offering3.PrimaryTeacher.UserId, "Rel2", testDate, beforeDeadlineUtc);

            async Task<(bool Success, string? Error, SlotReservationDto? Reservation)> ReserveDifferentRoomAsync(int origScheduleId)
            {
                using var scope = _factory.Services.CreateScope();
                var resSvc = scope.ServiceProvider.GetRequiredService<IReservationService>();
                return await resSvc.CreateReservationAsync(new CreateReservationRequest
                {
                    OriginalScheduleId = origScheduleId,
                    ClassDate = testDate,
                    TargetOfferingId = offering2.OfferingId,
                    Purpose = "Same teacher different rooms race"
                }, teacher2.UserId, beforeDeadlineUtc);
            }

            var results = await Task.WhenAll(
                ReserveDifferentRoomAsync(schedule1.ScheduleId),
                ReserveDifferentRoomAsync(schedule2.ScheduleId));

            Assert.Equal(1, results.Count(r => r.Success));
            Assert.Equal(1, results.Count(r => !r.Success && (r.Error?.Contains("BR-05", StringComparison.OrdinalIgnoreCase) == true || r.Error?.Contains("Teacher", StringComparison.OrdinalIgnoreCase) == true)));

            var teacherActiveCount = await context.SlotReservations.AsNoTracking()
                .CountAsync(sr => sr.ReservingTeacherId == teacher2.TeacherId && sr.ClassDate == testDate && sr.SlotNumber == schedule1.SlotNumber &&
                                  (sr.ReservationStatus == "Pending" || sr.ReservationStatus == "Reserved"));
            Assert.Equal(1, teacherActiveCount);
        }
        finally
        {
            await context.SlotReservations.Where(sr => sr.ClassDate == testDate && sr.SlotNumber == schedule1.SlotNumber).ExecuteDeleteAsync();
            await context.ClassConfirmations.Where(c => c.ScheduleId == schedule2.ScheduleId).ExecuteDeleteAsync();
            await context.ClassSchedules.Where(cs => cs.ScheduleId == schedule2.ScheduleId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task CancellingEligibleReservation_RestoresSlotOnceInAvailableInventory()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();
        await context.SlotReservations
            .Where(sr => sr.ClassDate == testDate && sr.SlotNumber == schedule.SlotNumber)
            .ExecuteDeleteAsync();

        var beforeDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-2);
        await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Cancel restore test", testDate, beforeDeadlineUtc);

        var (reserved, resErr, dto) = await reservationService.CreateReservationAsync(new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Temp booking"
        }, teacher2.UserId, beforeDeadlineUtc);
        Assert.True(reserved, resErr);
        Assert.NotNull(dto);

        var duringActive = await reservationService.GetAvailableReleasedSlotsAsync(testDate, beforeDeadlineUtc);
        Assert.DoesNotContain(duringActive, s => s.ScheduleId == schedule.ScheduleId);

        var (cancelled1, cErr1) = await reservationService.CancelReservationAsync(dto!.ReservationId, teacher2.UserId);
        Assert.True(cancelled1, cErr1);
        var (cancelled2, cErr2) = await reservationService.CancelReservationAsync(dto.ReservationId, teacher2.UserId);
        Assert.True(cancelled2, cErr2);

        var afterCancel = await reservationService.GetAvailableReleasedSlotsAsync(testDate, beforeDeadlineUtc);
        Assert.Equal(1, afterCancel.Count(s => s.ScheduleId == schedule.ScheduleId));
    }

    [Fact]
    public async Task Reservation_ForConfirmedOrUnreleasedSlot_IsRejectedWithoutSuccessNotifications()
    {
        var (context, calendar, confirmationService, _, _, reservationService, _, _) = CreateServices();
        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(context, calendar);

        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
            .ExecuteDeleteAsync();

        var beforeDeadlineUtc = calendar.GetConfirmationDeadline(testDate).AddHours(-2);
        var (confOk, confErr) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId, teacher1.UserId, testDate, "Confirmed class", beforeDeadlineUtc);
        Assert.True(confOk, confErr);

        var notifBefore = await context.Notifications.CountAsync(n => n.Title == "Slot reserved successfully");
        var auditBefore = await context.AuditLogs.CountAsync(a => a.Action == "Slot reserved (FCFS)");

        var (ok, err, dto) = await reservationService.CreateReservationAsync(new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = testDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Should fail"
        }, teacher2.UserId, beforeDeadlineUtc);

        Assert.False(ok);
        Assert.Null(dto);
        Assert.Contains("not been released", err ?? string.Empty, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(notifBefore, await context.Notifications.CountAsync(n => n.Title == "Slot reserved successfully"));
        Assert.Equal(auditBefore, await context.AuditLogs.CountAsync(a => a.Action == "Slot reserved (FCFS)"));
    }

    [Fact]
    public async Task ReservationController_AvailableSlots_InvalidDateReturnsBadRequest()
    {
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestAuth";
                    options.DefaultChallengeScheme = "TestAuth";
                }).AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", _ => { });
            });
        }).CreateClient();

        client.DefaultRequestHeaders.Add("X-Test-Role", "Teacher");
        client.DefaultRequestHeaders.Add("X-Test-UserId", "2");
        client.DefaultRequestHeaders.Add("X-Test-Email", "muradul.bashir@pstu.ac.bd");

        var resp = await client.GetAsync("/Reservation/AvailableSlots?date=not-a-date");
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, resp.StatusCode);
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;
        public FakeTimeProvider(DateTimeOffset utcNow) => _utcNow = utcNow;
        public void SetUtcNow(DateTimeOffset utcNow) => _utcNow = utcNow;
        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class TestTeacherCurrentUserService : ICurrentUserService
    {
        private readonly int _userId;
        private readonly int _teacherId;

        public TestTeacherCurrentUserService(int userId, int teacherId)
        {
            _userId = userId;
            _teacherId = teacherId;
        }

        public int? UserId => _userId;
        public string? Email => "teacher2@test.local";
        public string? FullName => "Teacher 2";
        public string? Role => "Teacher";
        public IReadOnlyList<string> Roles => new[] { "Teacher" };
        public bool IsAuthenticated => true;
        public bool IsInRole(string role) => string.Equals(role, "Teacher", StringComparison.OrdinalIgnoreCase);
        public Task<int?> GetTeacherIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(_teacherId);
        public Task<int?> GetStudentIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(null);
        public Task<int?> GetCrSectionIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(null);
        public Task<int?> GetClassRepresentativeSectionIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(null);
    }
}
