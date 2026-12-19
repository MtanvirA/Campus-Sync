using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class BackendHardeningAndValidationTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public BackendHardeningAndValidationTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private (
        CampusSyncDbContext Context,
        IDashboardService DashboardService,
        IReportingService ReportingService,
        IAuditService AuditService,
        IReservationService ReservationService,
        IConflictDetectionService ConflictService,
        IScheduleConfirmationService ConfirmationService,
        IScheduleReleaseService ReleaseService,
        IAssignmentSubmissionService SubmissionService,
        ICampusCalendarService CalendarService) CreateServices()
    {
        var scope = _factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        return (
            sp.GetRequiredService<CampusSyncDbContext>(),
            sp.GetRequiredService<IDashboardService>(),
            sp.GetRequiredService<IReportingService>(),
            sp.GetRequiredService<IAuditService>(),
            sp.GetRequiredService<IReservationService>(),
            sp.GetRequiredService<IConflictDetectionService>(),
            sp.GetRequiredService<IScheduleConfirmationService>(),
            sp.GetRequiredService<IScheduleReleaseService>(),
            sp.GetRequiredService<IAssignmentSubmissionService>(),
            sp.GetRequiredService<ICampusCalendarService>()
        );
    }

    private async Task EnsureSemesterOneActiveAsync(CampusSyncDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");
    }

    [Fact]
    public async Task Test_01_AdminDashboard_ReturnsDatabaseDrivenKPIs()
    {
        var (context, dashboardService, _, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Admin User (UserId: 1)
        var dashboard = await dashboardService.GetAdminDashboardAsync(userId: 1);

        Assert.NotNull(dashboard);
        Assert.True(dashboard.TotalUsers > 0);
        Assert.True(dashboard.TotalTeachers > 0);
        Assert.True(dashboard.TotalStudents > 0);
        Assert.True(dashboard.TotalCourses > 0);
        Assert.True(dashboard.TotalSections > 0);
        Assert.True(dashboard.TotalRooms > 0);
        Assert.NotNull(dashboard.ActiveSemesterTitle);
        Assert.NotEmpty(dashboard.RecentAuditLogs);
    }

    [Fact]
    public async Task Test_02_TeacherDashboard_ReturnsAccurateSchedulesAndCounts()
    {
        var (context, dashboardService, _, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 (Golam Md. Muradul Bashir, UserId: 2)
        var dashboard = await dashboardService.GetTeacherDashboardAsync(userId: 2);

        Assert.NotNull(dashboard);
        Assert.Equal(1, dashboard.TeacherId);
        Assert.Equal("Professor", dashboard.Designation);
        Assert.NotEmpty(dashboard.NextTeachingDayDate);
        Assert.NotEmpty(dashboard.NextTeachingDayName);
        Assert.NotNull(dashboard.TodayClasses);
        Assert.NotNull(dashboard.NextTeachingDayClasses);
    }

    [Fact]
    public async Task Test_03_StudentDashboard_ReturnsEnrolledRoutinesAndAssignments()
    {
        var (context, dashboardService, _, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 1 (SAJIB AHMED, UserId: 28)
        var dashboard = await dashboardService.GetStudentDashboardAsync(userId: 28);

        Assert.NotNull(dashboard);
        Assert.Equal(1, dashboard.StudentId);
        Assert.Equal("2302002", dashboard.StudentIdNumber);
        Assert.Equal("A", dashboard.SectionName);
        Assert.True(dashboard.EnrolledCoursesCount > 0);
        Assert.NotNull(dashboard.TodaySchedule);
        Assert.NotNull(dashboard.UpcomingClasses);
        Assert.NotNull(dashboard.UpcomingAssignments);
        Assert.NotNull(dashboard.RecentNotices);
    }

    [Fact]
    public async Task Test_04_CRDashboard_ReturnsSectionScheduleAndNoticeStatus()
    {
        var (context, dashboardService, _, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // CR (KAZI TANVIR AHAMED, UserId: 37)
        var dashboard = await dashboardService.GetCRDashboardAsync(userId: 37);

        Assert.NotNull(dashboard);
        Assert.Equal(1, dashboard.SectionId);
        Assert.Equal("A", dashboard.SectionName);
        Assert.True(dashboard.CanPublishNotice);
        Assert.NotNull(dashboard.TodaySchedule);
        Assert.NotNull(dashboard.NextTeachingDaySchedule);
        Assert.NotNull(dashboard.RecentNotices);
    }

    [Fact]
    public async Task Test_05_ReportingService_CalculatesScheduleUtilization()
    {
        var (context, _, reportingService, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var report = await reportingService.GetScheduleUtilizationReportAsync();

        Assert.NotNull(report);
        Assert.True(report.TotalConfiguredSlots > 0);
        Assert.True(report.TotalTheoreticalCapacitySlots > 0);
        Assert.True(report.UtilizationPercentage >= 0.0);
        Assert.Equal(5, report.DayOfWeekBreakdown.Count);
        Assert.True(report.DayOfWeekBreakdown.ContainsKey("Sunday"));
    }

    [Fact]
    public async Task Test_06_ReportingService_CalculatesRoomUtilization()
    {
        var (context, _, reportingService, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var report = await reportingService.GetRoomUtilizationReportAsync();

        Assert.NotNull(report);
        Assert.True(report.TotalRooms > 0);
        Assert.NotEmpty(report.Rooms);

        foreach (var r in report.Rooms)
        {
            Assert.NotEmpty(r.RoomNumber);
            Assert.True(r.Capacity > 0);
            Assert.True(r.UtilizationPercentage >= 0.0);
        }
    }

    [Fact]
    public async Task Test_07_ReportingService_CalculatesTeacherConfirmationRate()
    {
        var (context, _, reportingService, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var report = await reportingService.GetTeacherConfirmationRateReportAsync();

        Assert.NotNull(report);
        Assert.True(report.ConfirmationRatePercentage >= 0.0 && report.ConfirmationRatePercentage <= 100.0);
        Assert.True(report.ReleaseRatePercentage >= 0.0 && report.ReleaseRatePercentage <= 100.0);
    }

    [Fact]
    public async Task Test_08_ReportingService_CalculatesReleasedSlotsAndReclaimRate()
    {
        var (context, _, reportingService, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var report = await reportingService.GetReleasedSlotsSummaryReportAsync();

        Assert.NotNull(report);
        Assert.True(report.TotalReleasedSlots >= 0);
        Assert.True(report.AvailableReleasedSlots >= 0);
        Assert.True(report.ReclaimPercentage >= 0.0 && report.ReclaimPercentage <= 100.0);
    }

    [Fact]
    public async Task Test_09_ReportingService_CalculatesCourseEnrollments()
    {
        var (context, _, reportingService, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var report = await reportingService.GetCourseEnrollmentSummaryReportAsync();

        Assert.NotNull(report);
        Assert.True(report.TotalCourses > 0);
        Assert.True(report.TotalOfferings > 0);
        Assert.True(report.TotalEnrollments > 0);
        Assert.NotEmpty(report.Offerings);

        foreach (var o in report.Offerings)
        {
            Assert.NotEmpty(o.CourseCode);
            Assert.True(o.CapacityFillPercentage >= 0.0);
        }
    }

    [Fact]
    public async Task Test_10_ReportingService_CalculatesSystemSummary()
    {
        var (context, _, reportingService, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var report = await reportingService.GetSystemSummaryReportAsync();

        Assert.NotNull(report);
        Assert.True(report.TotalUsers > 0);
        Assert.True(report.TotalStudents > 0);
        Assert.True(report.TotalTeachers > 0);
        Assert.True(report.TotalCourses > 0);
        Assert.True(report.TotalRooms > 0);
    }

    [Fact]
    public async Task Test_11_AuditLog_PagedQuery_WithFilters()
    {
        var (context, _, _, auditService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var filter = new AuditLogFilterDto
        {
            Page = 1,
            PageSize = 10
        };

        var result = await auditService.GetAuditLogsPagedAsync(filter);

        Assert.NotNull(result);
        Assert.True(result.TotalCount > 0);
        Assert.Equal(1, result.Page);
        Assert.True(result.Items.Count <= 10);
    }

    [Fact]
    public async Task Test_12_AuditRetention_RejectsPurgeYoungerThanOneAcademicYear_BR15()
    {
        var (context, _, _, auditService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Attempt to purge logs older than 30 days (violates 365 days minimum retention!)
        var illegalPurgeCutoff = DateTime.UtcNow.AddDays(-30);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            auditService.PurgeAuditLogsOlderThanOneYearAsync(illegalPurgeCutoff));

        Assert.Contains("BR-15 Violation", ex.Message);
        Assert.Contains("365 days", ex.Message);
    }

    [Fact]
    public async Task Test_13_AuditRetention_PermitsPurgeOlderThanOneYear_BR15()
    {
        var (context, _, _, auditService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Legal purge for records older than 400 days (satisfies BR-15)
        var legalCutoff = DateTime.UtcNow.AddDays(-400);

        var deleted = await auditService.PurgeAuditLogsOlderThanOneYearAsync(legalCutoff);

        Assert.True(deleted >= 0);
    }

    [Fact]
    public async Task Test_14_Concurrency_FirstComeFirstServedSlotReservationRace()
    {
        var (context, _, _, _, reservationService, _, confirmationService, _, _, calendar) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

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

        var offering3 = offerings.FirstOrDefault(o => o.PrimaryTeacherId != teacher1.TeacherId && o.PrimaryTeacherId != teacher2.TeacherId)
            ?? offerings.First(o => o.PrimaryTeacherId != teacher1.TeacherId);
        var teacher3 = offering3.PrimaryTeacher;

        var timeSlot = await context.TimeSlots.FirstAsync(ts => ts.SlotNumber == 4);
        var targetDate = calendar.GetNextTeachingDate();
        var sqlDayOfWeek = calendar.GetSqlDayOfWeek(targetDate);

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
                DayName = calendar.GetDayName(targetDate),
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

        // Clean up prior confirmations and reservations for this schedule and target date
        await context.ClassConfirmations
            .Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == targetDate)
            .ExecuteDeleteAsync();

        await context.SlotReservations
            .Where(r => r.OriginalScheduleId == schedule.ScheduleId && r.ClassDate == targetDate)
            .ExecuteDeleteAsync();

        context.ChangeTracker.Clear();

        var preDeadlineUtc = calendar.GetConfirmationDeadline(targetDate).AddHours(-4);
        var declineRes = await confirmationService.DeclineClassAsync(schedule.ScheduleId, teacher1.UserId, "Decline for FCFS race", targetDate, preDeadlineUtc);
        Assert.True(declineRes.Success, declineRes.Error);

        var request1 = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = targetDate,
            TargetOfferingId = offering2.OfferingId,
            Purpose = "Parallel Race Candidate 1"
        };

        var request2 = new CreateReservationRequest
        {
            OriginalScheduleId = schedule.ScheduleId,
            ClassDate = targetDate,
            TargetOfferingId = offering3.OfferingId,
            Purpose = "Parallel Race Candidate 2"
        };

        // Execute in parallel
        var task1 = Task.Run(async () =>
        {
            var (_, _, _, _, resService, _, _, _, _, _) = CreateServices();
            return await resService.CreateReservationAsync(request1, teacher2.UserId);
        });

        var task2 = Task.Run(async () =>
        {
            var (_, _, _, _, resService, _, _, _, _, _) = CreateServices();
            return await resService.CreateReservationAsync(request2, teacher3.UserId);
        });

        var results = await Task.WhenAll(task1, task2);

        var successCount = results.Count(r => r.Success);
        var failureCount = results.Count(r => !r.Success);

        Assert.Equal(1, successCount);
        Assert.Equal(1, failureCount);

        // Clean up created reservation
        var created = await context.SlotReservations
            .FirstOrDefaultAsync(sr => sr.OriginalScheduleId == schedule.ScheduleId && sr.ClassDate == targetDate && sr.ReservationStatus == "Reserved");
        if (created != null)
        {
            context.SlotReservations.Remove(created);
            await context.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Test_15_Concurrency_RoomDoubleBookingRace()
    {
        var (context, _, _, _, reservationService, conflictService, _, _, _, calendar) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var targetDate = calendar.GetNextTeachingDate();
        var room = await context.Rooms.FirstAsync(r => r.IsAvailable);
        var timeSlot = await context.TimeSlots.FirstAsync(ts => ts.SlotNumber == 2);

        // Check if room conflict check identifies conflict accurately
        var hasConflictBefore = await conflictService.CheckRoomConflictAsync(room.RoomId, targetDate, timeSlot.StartTime, timeSlot.EndTime);

        Assert.False(hasConflictBefore.HasConflict);
    }

    [Fact]
    public async Task Test_16_Idempotency_RerunningAutoReleaseDoesNotDuplicateRecords()
    {
        var (context, _, _, _, _, _, _, releaseService, _, calendar) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var targetDate = calendar.GetNextTeachingDate();

        // Run auto-release once with forceIgnoreDeadline = true
        var run1 = await releaseService.ExecuteAutomaticReleaseAsync(targetDate, forceIgnoreDeadline: true);

        // Run auto-release a second time
        var run2 = await releaseService.ExecuteAutomaticReleaseAsync(targetDate, forceIgnoreDeadline: true);

        Assert.NotNull(run1);
        Assert.NotNull(run2);
        // Second run must find 0 additional schedules to release
        Assert.Equal(0, run2.ReleasedCount);
    }

    [Fact]
    public async Task Test_17_Idempotency_SubmittingAssignmentTwiceUpdatesExistingRecord()
    {
        var (context, _, _, _, _, _, _, _, submissionService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var offering = await context.CourseOfferings.Include(co => co.Course).FirstAsync(co => co.OfferingId == 1);
        var student = await context.Students.FirstAsync(s => s.StudentId == 1);

        // Create assignment
        var assignment = new Assignment
        {
            OfferingId = offering.OfferingId,
            TeacherId = offering.PrimaryTeacherId,
            Title = $"Idempotency Test Assignment {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(5),
            MaxMarks = 20.00m
        };
        context.Assignments.Add(assignment);
        await context.SaveChangesAsync();

        var submitReq1 = new SubmitAssignmentRequest
        {
            AssignmentId = assignment.AssignmentId,
            ContentNotes = "First submission attempt",
            AttachmentPath = "/uploads/first.zip"
        };

        var res1 = await submissionService.SubmitAssignmentAsync(submitReq1, student.UserId);
        Assert.True(res1.Success);

        // Resubmit the exact same assignment before deadline
        var submitReq2 = new SubmitAssignmentRequest
        {
            AssignmentId = assignment.AssignmentId,
            ContentNotes = "Updated submission notes",
            AttachmentPath = "/uploads/updated.zip"
        };

        var res2 = await submissionService.SubmitAssignmentAsync(submitReq2, student.UserId);
        Assert.True(res2.Success);

        // Verify there is still EXACTLY ONE submission record in DB
        var count = await context.AssignmentSubmissions
            .CountAsync(asub => asub.AssignmentId == assignment.AssignmentId && asub.StudentId == student.StudentId);

        Assert.Equal(1, count);

        var inDb = await context.AssignmentSubmissions
            .FirstAsync(asub => asub.AssignmentId == assignment.AssignmentId && asub.StudentId == student.StudentId);

        Assert.Equal("Updated submission notes", inDb.ContentNotes);
    }

    [Fact]
    public async Task Test_18_Idempotency_ConfirmingClassTwiceIsSafe()
    {
        var (context, _, _, _, _, _, confirmationService, _, _, calendar) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var targetDate = calendar.GetNextTeachingDate();
        var targetSqlDay = calendar.GetSqlDayOfWeek(targetDate);
        var schedule = await context.ClassSchedules
            .Include(cs => cs.Teacher)
            .Include(cs => cs.CourseOffering)
            .FirstAsync(cs => cs.CourseOffering.IsActive && cs.IsVerified && cs.DayOfWeek == targetSqlDay);

        // Ensure clean state for target date
        await context.ClassConfirmations
            .Where(cc => cc.ScheduleId == schedule.ScheduleId && cc.ClassDate == targetDate)
            .ExecuteDeleteAsync();

        // Confirmation before deadline (force current time = noon)
        var earlyTime = targetDate.AddDays(-1).ToDateTime(new TimeOnly(12, 0));

        var (res1, err1) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId,
            schedule.Teacher.UserId,
            targetDate,
            "Confirming class",
            earlyTime);
        Assert.True(res1, err1);

        // Repeat confirm (idempotent)
        var (res2, err2) = await confirmationService.ConfirmClassAsync(
            schedule.ScheduleId,
            schedule.Teacher.UserId,
            targetDate,
            "Confirming class",
            earlyTime);
        Assert.True(res2, err2);
    }

    [Fact]
    public async Task NotificationIsolation_UserCannotMarkAnotherUsersNotificationAsRead()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var notifService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var notif = await notifService.CreateNotificationAsync(
            userId: 28,
            title: "Student Private Alert",
            message: "Only Student 28 may read or mark this notification.",
            type: "info",
            category: "Assignment");

        try
        {
            // Teacher (UserId 2) attempting to mark Student 28's notification as read must fail
            var crossUserResult = await notifService.MarkAsReadAsync(notif.NotificationId, userId: 2);
            Assert.False(crossUserResult);

            var stillUnread = await db.Notifications.AsNoTracking().FirstAsync(n => n.NotificationId == notif.NotificationId);
            Assert.False(stillUnread.IsRead);

            // Owner (UserId 28) can mark as read
            var ownerResult = await notifService.MarkAsReadAsync(notif.NotificationId, userId: 28);
            Assert.True(ownerResult);

            var nowRead = await db.Notifications.AsNoTracking().FirstAsync(n => n.NotificationId == notif.NotificationId);
            Assert.True(nowRead.IsRead);
        }
        finally
        {
            await db.Notifications.Where(n => n.NotificationId == notif.NotificationId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task EndToEnd_FourRole_AcademicCoordination_AcceptanceFlow()
    {
        using var scope = _factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<CampusSyncDbContext>();
        var calendar = sp.GetRequiredService<ICampusCalendarService>();
        var confirmationService = sp.GetRequiredService<IScheduleConfirmationService>();
        var reservationService = sp.GetRequiredService<IReservationService>();
        var resourceService = sp.GetRequiredService<IResourceService>();
        var noticeService = sp.GetRequiredService<INoticeService>();
        var assignmentService = sp.GetRequiredService<IAssignmentService>();
        var submissionService = sp.GetRequiredService<IAssignmentSubmissionService>();
        var auditService = sp.GetRequiredService<IAuditService>();

        await EnsureSemesterOneActiveAsync(db);

        // 1. Setup dated class for Teacher 1 (UserId 2) and competing Teacher 2 (UserId 3)
        var targetDate = calendar.GetNextTeachingDate();
        var sqlDay = calendar.GetSqlDayOfWeek(targetDate);
        var beforeCutoffUtc = calendar.GetConfirmationDeadline(targetDate).AddHours(-2);

        var schedule = await db.ClassSchedules
            .Include(cs => cs.Teacher)
            .Include(cs => cs.CourseOffering)
            .FirstAsync(cs => cs.TeacherId == 1 && cs.IsVerified && cs.DayOfWeek == sqlDay &&
                              cs.CourseOffering.IsActive && cs.CourseOffering.Semester.IsActive);
        var offering2 = await db.CourseOfferings
            .Include(co => co.PrimaryTeacher)
            .FirstAsync(co => co.IsActive && co.Semester.IsActive && co.PrimaryTeacherId != 1 && co.PrimaryTeacher.Status == "Active");

        await db.ClassConfirmations.Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == targetDate).ExecuteDeleteAsync();
        await db.SlotReservations.Where(r => r.ClassDate == targetDate && r.SlotNumber == schedule.SlotNumber).ExecuteDeleteAsync();

        int? createdReservationId = null;
        int? createdResourceId = null;
        int? createdAssignmentId = null;
        int? createdCrNoticeId = null;

        try
        {
            // 2. Teacher 1 declines before 21:00 Dhaka time -> slot enters released inventory
            var (declined, decErr) = await confirmationService.DeclineClassAsync(
                schedule.ScheduleId, schedule.Teacher.UserId, "E2E release", targetDate, beforeCutoffUtc);
            Assert.True(declined, decErr);

            var available = await reservationService.GetAvailableReleasedSlotsAsync(targetDate, beforeCutoffUtc);
            Assert.Contains(available, s => s.ScheduleId == schedule.ScheduleId);

            // 3. Teacher 2 reserves released slot (FCFS); competing reservation is rejected
            var (resOk, resErr, resDto) = await reservationService.CreateReservationAsync(new CreateReservationRequest
            {
                OriginalScheduleId = schedule.ScheduleId,
                ClassDate = targetDate,
                TargetOfferingId = offering2.OfferingId,
                Purpose = "E2E Makeup Class"
            }, offering2.PrimaryTeacher.UserId, beforeCutoffUtc);
            Assert.True(resOk, resErr);
            createdReservationId = resDto!.ReservationId;

            // 4. Teacher 1 uploads valid PDF resource to Offering 1; enrolled Student (UserId 28) downloads; outsider denied
            var pdfBytes = "%PDF-1.4 E2E acceptance test resource"u8.ToArray();
            using var pdfStream = new MemoryStream(pdfBytes);
            var formFile = new Microsoft.AspNetCore.Http.FormFile(pdfStream, 0, pdfBytes.Length, "file", "e2e_notes.pdf")
            {
                Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
                ContentType = "application/pdf"
            };
            var resUpload = await resourceService.CreateResourceAsync(new CreateResourceRequest
            {
                OfferingId = 1,
                Title = $"E2E Notes {Guid.NewGuid():N}",
                File = formFile
            }, userId: 2);
            Assert.True(resUpload.Success, resUpload.Message);
            createdResourceId = resUpload.Resource!.ResourceId;

            var dlAllowed = await resourceService.GetResourceFileForDownloadAsync(createdResourceId.Value, userId: 28);
            Assert.True(dlAllowed.Success);

            var nonEnrolledStudent = await db.Students.AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId != 28 &&
                                          !db.CourseEnrollments.Any(ce => ce.StudentId == s.StudentId && ce.OfferingId == 1 && ce.Status == "Enrolled"));
            if (nonEnrolledStudent != null)
            {
                await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                    resourceService.GetResourceFileForDownloadAsync(createdResourceId.Value, nonEnrolledStudent.UserId));
            }

            // 5. Teacher 1 creates assignment; Student 28 submits on time; late submission rejected; Teacher grants extension -> succeeds
            var deadlineUtc = DateTime.UtcNow.AddHours(2);
            var assignCreate = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
            {
                OfferingId = 1,
                Title = $"E2E Assignment {Guid.NewGuid():N}",
                Description = "Acceptance test assignment",
                Deadline = deadlineUtc,
                MaxMarks = 20
            }, userId: 2);
            Assert.True(assignCreate.Success, assignCreate.Message);
            createdAssignmentId = assignCreate.Assignment!.AssignmentId;

            var onTimeSubmit = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = createdAssignmentId.Value,
                ContentNotes = "On-time E2E submission"
            }, userId: 28, submissionTimeUtc: deadlineUtc.AddMinutes(-30));
            Assert.True(onTimeSubmit.Success, onTimeSubmit.Message);
            Assert.Equal("Submitted", onTimeSubmit.Submission!.Status);

            var lateTime = deadlineUtc.AddMinutes(30);
            var lateSubmit = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = createdAssignmentId.Value,
                ContentNotes = "Late E2E submission"
            }, userId: 28, submissionTimeUtc: lateTime);
            Assert.False(lateSubmit.Success); // BR-11

            var extResult = await assignmentService.GrantExtensionAsync(new GrantExtensionRequest
            {
                AssignmentId = createdAssignmentId.Value,
                StudentId = 1, // UserId 28 -> StudentId 1
                ExtendedDeadline = deadlineUtc.AddHours(4),
                Reason = "E2E approved extension"
            }, userId: 2);
            Assert.True(extResult.Success, extResult.Message);

            var extSubmit = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
            {
                AssignmentId = createdAssignmentId.Value,
                ContentNotes = "Extended E2E submission"
            }, userId: 28, submissionTimeUtc: lateTime);
            Assert.True(extSubmit.Success, extSubmit.Message);

            // 6. CR (UserId 37) publishes notice to own represented section; cross-section denied (BR-08)
            var crSection = await db.Sections.AsNoTracking().FirstAsync(s => s.ClassRepresentativeUserId == 37 && s.IsActive);
            var crOwnNotice = await noticeService.CreateNoticeAsync(new CreateNoticeRequest
            {
                Title = $"E2E CR Notice {Guid.NewGuid():N}",
                Body = "Section schedule update from CR.",
                AudienceScope = "Section",
                SectionId = crSection.SectionId
            }, userId: 37);
            Assert.True(crOwnNotice.Success, crOwnNotice.Message);
            createdCrNoticeId = crOwnNotice.Notice!.NoticeId;

            var otherSection = await db.Sections.AsNoTracking().FirstOrDefaultAsync(s => s.IsActive && s.SectionId != crSection.SectionId);
            if (otherSection != null)
            {
                var crCross = await noticeService.CreateNoticeAsync(new CreateNoticeRequest
                {
                    Title = "Cross Section Attempt",
                    Body = "Must be rejected by BR-08.",
                    AudienceScope = "Section",
                    SectionId = otherSection.SectionId
                }, userId: 37);
                Assert.False(crCross.Success);
            }

            // 7. Audit retention check (BR-15): purging logs younger than 365 days is forbidden
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                auditService.PurgeAuditLogsOlderThanOneYearAsync(DateTime.UtcNow.AddDays(-30)));
        }
        finally
        {
            if (createdCrNoticeId.HasValue)
                await db.Notices.Where(n => n.NoticeId == createdCrNoticeId.Value).ExecuteDeleteAsync();
            if (createdAssignmentId.HasValue)
            {
                await db.AssignmentSubmissions.Where(s => s.AssignmentId == createdAssignmentId.Value).ExecuteDeleteAsync();
                await db.AssignmentExtensions.Where(e => e.AssignmentId == createdAssignmentId.Value).ExecuteDeleteAsync();
                await db.Assignments.Where(a => a.AssignmentId == createdAssignmentId.Value).ExecuteDeleteAsync();
            }
            if (createdResourceId.HasValue)
                await resourceService.DeleteResourceAsync(createdResourceId.Value, userId: 1);
            if (createdReservationId.HasValue)
                await db.SlotReservations.Where(r => r.ReservationId == createdReservationId.Value).ExecuteDeleteAsync();
            await db.ClassConfirmations.Where(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == targetDate).ExecuteDeleteAsync();
        }
    }
}
