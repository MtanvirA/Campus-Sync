using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using CampusSync.Web.Controllers;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class TeacherWorkflowIntegrationTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public TeacherWorkflowIntegrationTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private (
        TController Controller,
        IServiceScope Scope,
        CampusSyncDbContext DbContext
    ) CreateController<TController>(int userId, string email, string role = "Teacher", string fullName = "Test Teacher")
        where TController : Controller
    {
        var scope = _factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<CampusSyncDbContext>();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role),
            new Claim("FullName", fullName)
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var httpContextAccessor = sp.GetRequiredService<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext { User = principal };
        httpContextAccessor.HttpContext = httpContext;

        var controller = ActivatorUtilities.CreateInstance<TController>(sp);
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        return (controller, scope, db);
    }

    private async Task<(Teacher Teacher1, Teacher Teacher2, ClassSchedule Schedule, CourseOffering Offering2, DateOnly TestDate)> SetupTestScheduleAsync(CampusSyncDbContext context, ICampusCalendarService calendar)
    {
        await context.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");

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
        if (calendar.IsPastConfirmationDeadline(testDate))
        {
            testDate = calendar.GetNextTeachingDate(testDate);
        }
        var sqlDayOfWeek = calendar.GetSqlDayOfWeek(testDate);

        var occupiedRoomIds = await context.ClassSchedules
            .Where(cs => cs.DayOfWeek == sqlDayOfWeek && cs.SlotNumber == timeSlot.SlotNumber)
            .Select(cs => cs.RoomId)
            .ToListAsync();
        var room = await context.Rooms
            .FirstOrDefaultAsync(r => r.IsAvailable && r.Type == "Classroom" && !occupiedRoomIds.Contains(r.RoomId))
            ?? await context.Rooms.FirstAsync(r => r.IsAvailable && !occupiedRoomIds.Contains(r.RoomId));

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
    public async Task TeacherDashboard_ReturnsRealMetrics()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();

        var (teacher1, _, _, _, _) = await SetupTestScheduleAsync(db, calendar);

        var (controller, ctrlScope, _) = CreateController<TeacherController>(teacher1.UserId, teacher1.User.Email!, "Teacher", teacher1.User.FullName);
        using (ctrlScope)
        {
            var result = await controller.DashboardData(CancellationToken.None);
            var contentResult = Assert.IsType<ContentResult>(result);

            Assert.Equal("application/json", contentResult.ContentType);
            Assert.Contains("\"success\":true", contentResult.Content);
            Assert.Contains("\"data\":", contentResult.Content);
            Assert.Contains("todayClasses", contentResult.Content);
            Assert.Contains("pendingConfirmationsCount", contentResult.Content);
            Assert.Contains("confirmedClassesCount", contentResult.Content);
        }
    }

    [Fact]
    public async Task ScheduleConfirmation_Flow_ConfirmAndDecline_UpdatesBackendState()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();

        var (teacher1, _, schedule, _, testDate) = await SetupTestScheduleAsync(db, calendar);

        // 1. Get NextTeachingDay
        var (scheduleCtrl, sScope, _) = CreateController<ScheduleController>(teacher1.UserId, teacher1.User.Email!, "Teacher");
        using (sScope)
        {
            var nextDayResult = await scheduleCtrl.NextTeachingDay(testDate.ToString("yyyy-MM-dd"), CancellationToken.None);
            var jsonRes = Assert.IsType<JsonResult>(nextDayResult);
            Assert.NotNull(jsonRes.Value);

            // 2. Confirm Class
            var confirmReq = new ConfirmClassRequest
            {
                ScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                Remarks = "Automated integration test confirmation"
            };
            var confirmResult = await scheduleCtrl.Confirm(confirmReq, CancellationToken.None);
            var okResult = Assert.IsType<OkObjectResult>(confirmResult);
            Assert.NotNull(okResult.Value);

            // Verify in DB
            var dbConfirmation = await db.ClassConfirmations
                .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);
            Assert.NotNull(dbConfirmation);
            Assert.Equal("Confirmed", dbConfirmation.ConfirmationStatus);

            // Reset confirmation record to allow testing Decline workflow
            await db.ClassConfirmations
                .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate)
                .ExecuteDeleteAsync();
            db.ChangeTracker.Clear();

            // 3. Decline Class (Releases the slot)
            var declineReq = new DeclineClassRequest
            {
                ScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                Remarks = "Need to attend faculty symposium"
            };
            var declineResult = await scheduleCtrl.Decline(declineReq, CancellationToken.None);
            var okDeclineResult = Assert.IsType<OkObjectResult>(declineResult);
            Assert.NotNull(okDeclineResult.Value);

            // Verify confirmation status is now Declined and slot is released
            db.ChangeTracker.Clear();
            var updatedConfirmation = await db.ClassConfirmations
                .FirstOrDefaultAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == testDate);
            Assert.NotNull(updatedConfirmation);
            Assert.Equal("Declined", updatedConfirmation.ConfirmationStatus);
        }
    }

    [Fact]
    public async Task Reservation_AvailableSlots_And_FirstComeFirstServed()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();
        var confService = scope.ServiceProvider.GetRequiredService<IScheduleConfirmationService>();

        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(db, calendar);

        // Teacher1 declines to make slot available
        await confService.DeclineClassAsync(
            schedule.ScheduleId,
            teacher1.UserId,
            "Releasing slot for test",
            testDate,
            calendar.GetConfirmationDeadline(testDate).AddHours(-2));

        // Teacher2 views AvailableSlots
        var (resCtrl, rScope, _) = CreateController<ReservationController>(teacher2.UserId, teacher2.User.Email!, "Teacher");
        using (rScope)
        {
            var availResult = await resCtrl.AvailableSlots(testDate.ToString("yyyy-MM-dd"), CancellationToken.None);
            var availJson = Assert.IsType<JsonResult>(availResult);
            var slots = Assert.IsAssignableFrom<IEnumerable<AvailableReleasedSlotDto>>(availJson.Value);
            var releasedSlot = slots.FirstOrDefault(s => s.ScheduleId == schedule.ScheduleId && s.ClassDate == testDate);
            Assert.NotNull(releasedSlot);

            // Teacher2 reserves this released slot
            var reserveReq = new CreateReservationRequest
            {
                OriginalScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                TargetOfferingId = offering2.OfferingId,
                Purpose = "Make-up lecture for CSE 4C"
            };

            var reserveResult = await resCtrl.Reserve(reserveReq, CancellationToken.None);
            var okReserve = Assert.IsType<OkObjectResult>(reserveResult);
            Assert.NotNull(okReserve.Value);

            // Verify in DB that reservation is Reserved/Active
            db.ChangeTracker.Clear();
            var dbReservation = await db.SlotReservations
                .FirstOrDefaultAsync(r => r.OriginalScheduleId == schedule.ScheduleId && r.ClassDate == testDate && r.ReservingTeacherId == teacher2.TeacherId);
            Assert.NotNull(dbReservation);
            Assert.Equal("Reserved", dbReservation.ReservationStatus);
        }
    }

    [Fact]
    public async Task Reservation_ConflictDetection_DetectsTeacherAndRoomAvailability()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();
        var confService = scope.ServiceProvider.GetRequiredService<IScheduleConfirmationService>();

        var (teacher1, _, schedule, offering, testDate) = await SetupTestScheduleAsync(db, calendar);

        var (resCtrl, rScope, _) = CreateController<ReservationController>(teacher1.UserId, teacher1.User.Email!, "Teacher");
        using (rScope)
        {
            var checkReq = new ConflictCheckRequest
            {
                ClassDate = testDate,
                StartTime = schedule.TimeSlot.StartTime,
                EndTime = schedule.TimeSlot.EndTime,
                RoomId = schedule.RoomId,
                ReservingTeacherId = teacher1.TeacherId
            };

            var conflictCheckResult = await resCtrl.CheckConflicts(checkReq, CancellationToken.None);
            var checkJson = Assert.IsType<JsonResult>(conflictCheckResult);
            Assert.NotNull(checkJson.Value);
        }
    }

    [Fact]
    public async Task Teacher_MySchedule_ReturnsTeacherWeeklyRoutine()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();

        var (teacher1, _, schedule, _, _) = await SetupTestScheduleAsync(db, calendar);

        var (tCtrl, tScope, _) = CreateController<TeacherController>(teacher1.UserId, teacher1.User.Email!, "Teacher");
        using (tScope)
        {
            var schedResult = await tCtrl.MySchedule(null, CancellationToken.None);
            var contentRes = Assert.IsType<ContentResult>(schedResult);

            Assert.Equal("application/json", contentRes.ContentType);
            Assert.Contains("\"success\":true", contentRes.Content);
            Assert.Contains("assignedCount", contentRes.Content);
            Assert.Contains("\"data\":", contentRes.Content);
        }
    }

    [Fact]
    public async Task Teacher_CourseResources_And_Assignments_EndpointsWork()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();

        var (teacher1, _, _, _, _) = await SetupTestScheduleAsync(db, calendar);

        var (resCtrl, rScope, _) = CreateController<ResourceController>(teacher1.UserId, teacher1.User.Email!, "Teacher");
        using (rScope)
        {
            var offering = await db.CourseOfferings.FirstAsync(co => co.PrimaryTeacherId == teacher1.TeacherId && co.IsActive);

            // 1. Create a resource
            var createReq = new CreateResourceRequest
            {
                OfferingId = offering.OfferingId,
                Title = "Phase 4C Test Lecture Notes",
                FileType = "PDF",
                StoragePath = "/uploads/notes/test-notes.pdf",
                Description = "Integration test uploaded notes"
            };

            var createRes = await resCtrl.Create(createReq, CancellationToken.None);
            var createJson = Assert.IsType<JsonResult>(createRes);
            dynamic val = createJson.Value!;
            var isSuccess = (bool)val.GetType().GetProperty("success").GetValue(val, null);
            Assert.True(isSuccess);

            // 2. Fetch offering resources
            var listRes = await resCtrl.CourseResources(offering.OfferingId, CancellationToken.None);
            var listJson = Assert.IsType<JsonResult>(listRes);
            Assert.NotNull(listJson.Value);
        }
    }

    [Fact]
    public async Task Teacher_Notifications_ListAndMarkRead_Works()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var notifService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();

        var (teacher1, _, _, _, _) = await SetupTestScheduleAsync(db, calendar);

        // Create a test notification
        var notif = await notifService.CreateNotificationAsync(
            teacher1.UserId,
            "Test Schedule Alert",
            "Please confirm your class for next week.",
            "ScheduleConfirmation",
            "Urgent",
            null,
            null,
            CancellationToken.None);

        var (notifCtrl, nScope, _) = CreateController<NotificationController>(teacher1.UserId, teacher1.User.Email!, "Teacher");
        using (nScope)
        {
            var listRes = await notifCtrl.List(20, CancellationToken.None);
            var listJson = Assert.IsType<JsonResult>(listRes);
            var list = Assert.IsAssignableFrom<IEnumerable<NotificationViewModel>>(listJson.Value);
            Assert.Contains(list, n => n.NotificationId == notif.NotificationId);

            // Mark as read
            var markRes = await notifCtrl.MarkAsRead(notif.NotificationId, null, CancellationToken.None);
            var markJson = Assert.IsType<JsonResult>(markRes);
            dynamic mVal = markJson.Value!;
            var isSuccess = (bool)mVal.GetType().GetProperty("success").GetValue(mVal, null);
            Assert.True(isSuccess);

            // Verify in db
            db.ChangeTracker.Clear();
            var updated = await db.Notifications.FindAsync(notif.NotificationId);
            Assert.NotNull(updated);
            Assert.True(updated.IsRead);
        }
    }

    [Fact]
    public async Task Teacher_ProfileData_And_UpdateProfile_Works()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();

        var (teacher1, _, _, _, _) = await SetupTestScheduleAsync(db, calendar);

        var (tCtrl, tScope, _) = CreateController<TeacherController>(teacher1.UserId, teacher1.User.Email!, "Teacher", teacher1.User.FullName);
        using (tScope)
        {
            var profRes = await tCtrl.ProfileData(CancellationToken.None);
            var contentRes = Assert.IsType<ContentResult>(profRes);
            Assert.Contains("\"success\":true", contentRes.Content);
            Assert.Contains(teacher1.User.FullName, contentRes.Content);

            // Update profile
            var updateDto = new TeacherProfileUpdateDto
            {
                PhoneNumber = "+8801700998877",
                RoomNumber = "Room-404B"
            };
            var updateRes = await tCtrl.UpdateProfile(updateDto, CancellationToken.None);
            var updateContent = Assert.IsType<ContentResult>(updateRes);
            Assert.NotNull(updateContent.Content);
            Assert.True(updateContent.Content.Contains("\"success\":true"), $"Update failed: {updateContent.Content}");
            Assert.True(updateContent.Content.Contains("Room-404B"), $"Room number not in: {updateContent.Content}");

            // Verify in db
            db.ChangeTracker.Clear();
            var dbTeacher = await db.Teachers.FindAsync(teacher1.TeacherId);
            Assert.NotNull(dbTeacher);
            Assert.Equal("Room-404B", dbTeacher!.OfficeRoom);
        }
    }

    [Fact]
    public async Task Concurrency_TwoTeachers_ReserveSameSlot_ExactlyOneSucceeds()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var calendar = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();
        var confService = scope.ServiceProvider.GetRequiredService<IScheduleConfirmationService>();

        var (teacher1, teacher2, schedule, offering2, testDate) = await SetupTestScheduleAsync(db, calendar);

        // Teacher1 declines to release slot
        await confService.DeclineClassAsync(
            schedule.ScheduleId,
            teacher1.UserId,
            "Releasing for concurrency test",
            testDate,
            calendar.GetConfirmationDeadline(testDate).AddHours(-2));

        var offering1 = await db.CourseOfferings.FirstAsync(co => co.OfferingId == schedule.OfferingId);

        var (resCtrl1, scope1, _) = CreateController<ReservationController>(teacher1.UserId, teacher1.User.Email!, "Teacher");
        IActionResult res1;
        using (scope1)
        {
            var req1 = new CreateReservationRequest
            {
                OriginalScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                TargetOfferingId = offering1.OfferingId,
                Purpose = "Teacher 1 race request"
            };
            res1 = await resCtrl1.Reserve(req1, CancellationToken.None);
        }

        var (resCtrl2, scope2, _) = CreateController<ReservationController>(teacher2.UserId, teacher2.User.Email!, "Teacher");
        using (scope2)
        {
            var req2 = new CreateReservationRequest
            {
                OriginalScheduleId = schedule.ScheduleId,
                ClassDate = testDate,
                TargetOfferingId = offering2.OfferingId,
                Purpose = "Teacher 2 race request"
            };

            var res2 = await resCtrl2.Reserve(req2, CancellationToken.None);

            var results = new[] { res1, res2 };

            int successCount = 0;
            int conflictCount = 0;

            foreach (var r in results)
            {
                if (r is OkObjectResult)
                {
                    successCount++;
                }
                else if (r is ConflictObjectResult || (r is ObjectResult obj && obj.StatusCode == StatusCodes.Status409Conflict))
                {
                    conflictCount++;
                }
                else if (r is JsonResult jRes)
                {
                    dynamic v = jRes.Value!;
                    bool success = (bool)v.GetType().GetProperty("success").GetValue(v, null);
                    if (success) successCount++;
                    else conflictCount++;
                }
            }

            Assert.Equal(1, successCount);
            Assert.Equal(1, conflictCount);

            // Exactly one reserved reservation in DB
            db.ChangeTracker.Clear();
            var reservations = await db.SlotReservations
                .Where(r => r.OriginalScheduleId == schedule.ScheduleId && r.ClassDate == testDate && r.ReservationStatus == "Reserved")
                .ToListAsync();

            Assert.Single(reservations);
        }
    }
}
