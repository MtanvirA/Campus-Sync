using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CampusSync.Web.Controllers;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class AdminApiIntegrationTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public AdminApiIntegrationTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private AdminController CreateAdminController(int adminUserId = 1)
    {
        var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var academicService = scope.ServiceProvider.GetRequiredService<IAcademicManagementService>();
        var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
        var currentUserService = scope.ServiceProvider.GetRequiredService<ICurrentUserService>();
        var dashboardService = scope.ServiceProvider.GetRequiredService<IDashboardService>();
        var reportingService = scope.ServiceProvider.GetRequiredService<IReportingService>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var noticeService = scope.ServiceProvider.GetRequiredService<INoticeService>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var controller = new AdminController(
            context,
            academicService,
            auditService,
            currentUserService,
            dashboardService,
            reportingService,
            userManager,
            noticeService,
            notificationService);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, adminUserId.ToString()),
            new Claim(ClaimTypes.Email, "admin@campus.edu"),
            new Claim(ClaimTypes.Role, "Administrator"),
            new Claim("FullName", "Administrator")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);

        var httpContextAccessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext { User = principal };
        httpContextAccessor.HttpContext = httpContext;

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        return controller;
    }

    [Fact]
    public async Task AdminApi_GetDashboard_ReturnsJsonWithRealData()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiDashboard(CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
        Assert.Contains("\"data\":", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetUsers_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiUsers(CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetTeachers_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiTeachers(null, CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetStudents_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiStudents(null, null, CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetDepartments_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiDepartments(CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetSemesters_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiSemesters(CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetCourses_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiCourses(null, CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetRooms_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiRooms(null, CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetSchedules_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiSchedules(null, null, null, null, CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetReservations_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiReservations(CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetNotices_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiNotices(CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_GetAuditLogs_ReturnsList()
    {
        var controller = CreateAdminController();
        var result = await controller.ApiAuditLogs(CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal("application/json", contentResult.ContentType);
        Assert.Contains("\"success\":true", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_ToggleOwnUserStatus_ReturnsBadRequest()
    {
        var controller = CreateAdminController(adminUserId: 1);
        var result = await controller.ApiToggleUserStatus(new AdminIdDto { Id = 1 }, CancellationToken.None);

        var contentResult = Assert.IsType<ContentResult>(result);
        Assert.Equal(StatusCodes.Status400BadRequest, contentResult.StatusCode);
        Assert.Contains("cannot deactivate your own", contentResult.Content);
    }

    [Fact]
    public async Task AdminApi_CreateCourse_DuplicateCode_ReturnsBadRequest()
    {
        var controller = CreateAdminController();

        // 1. Create unique department
        var deptCode = "D" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var deptModel = new DepartmentCreateEditViewModel
        {
            Code = deptCode,
            Name = "Dept " + deptCode,
            Faculty = "Engineering",
            IsActive = true
        };
        await controller.ApiCreateDepartment(deptModel, CancellationToken.None);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var dept = await db.Departments.FirstAsync(d => d.Code == deptCode);

        // 2. Create Course
        var courseCode = "C" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var courseModel = new CourseCreateEditViewModel
        {
            CourseCode = courseCode,
            CourseTitle = "Test Course",
            DepartmentId = dept.DepartmentId,
            Credits = 3.0m,
            SemesterNumber = 1,
            CourseType = "Theory",
            IsActive = true
        };

        var first = await controller.ApiCreateCourse(courseModel, CancellationToken.None);
        var firstResult = Assert.IsType<ContentResult>(first);
        Assert.Equal(StatusCodes.Status200OK, firstResult.StatusCode);

        // 3. Attempt duplicate course creation
        var second = await controller.ApiCreateCourse(courseModel, CancellationToken.None);
        var secondResult = Assert.IsType<ContentResult>(second);
        Assert.Equal(StatusCodes.Status400BadRequest, secondResult.StatusCode);
        Assert.Contains("already exists", secondResult.Content);
    }

    [Fact]
    public async Task AdminApi_CreateNotice_StoresSelectedAudienceAndBody()
    {
        var controller = CreateAdminController();

        // 1. Administrator publishes All (campus-wide) notice
        var allTitle = "Campus Maintenance " + Guid.NewGuid().ToString("N")[..6];
        var allReq = new CreateNoticeRequest
        {
            Title = allTitle,
            Body = "Campus network maintenance scheduled for Sunday evening.",
            AudienceScope = "All"
        };
        var allRes = await controller.ApiCreateNotice(allReq, CancellationToken.None);
        var allResResult = Assert.IsType<ContentResult>(allRes);
        Assert.Equal(StatusCodes.Status200OK, allResResult.StatusCode);
        Assert.Contains("\"success\":true", allResResult.Content);

        // 2. Administrator publishes Department-scoped notice
        var deptTitle = "Dept Orientation " + Guid.NewGuid().ToString("N")[..6];
        var deptReq = new CreateNoticeRequest
        {
            Title = deptTitle,
            Body = "Welcome orientation for all faculty and students.",
            AudienceScope = "Department",
            DepartmentId = 1
        };
        var deptRes = await controller.ApiCreateNotice(deptReq, CancellationToken.None);
        var deptResResult = Assert.IsType<ContentResult>(deptRes);
        Assert.Equal(StatusCodes.Status200OK, deptResResult.StatusCode);

        // 3. Administrator publishes Semester-scoped notice
        var semTitle = "Midterm Routine " + Guid.NewGuid().ToString("N")[..6];
        var semReq = new CreateNoticeRequest
        {
            Title = semTitle,
            Body = "Midterm examination routine has been finalized.",
            AudienceScope = "Semester",
            SemesterId = 1
        };
        var semRes = await controller.ApiCreateNotice(semReq, CancellationToken.None);
        var semResResult = Assert.IsType<ContentResult>(semRes);
        Assert.Equal(StatusCodes.Status200OK, semResResult.StatusCode);

        // 4. Administrator publishes Section-scoped notice
        var secTitle = "Section Lab Task " + Guid.NewGuid().ToString("N")[..6];
        var secReq = new CreateNoticeRequest
        {
            Title = secTitle,
            Body = "Section A laboratory session rescheduled to Room 302.",
            AudienceScope = "Section",
            SectionId = 1
        };
        var secRes = await controller.ApiCreateNotice(secReq, CancellationToken.None);
        var secResResult = Assert.IsType<ContentResult>(secRes);
        Assert.Equal(StatusCodes.Status200OK, secResResult.StatusCode);

        // 5. Invalid audience scope (e.g. 'Faculty') is rejected with 400
        var invalidScopeReq = new CreateNoticeRequest
        {
            Title = "Invalid Scope Notice",
            Body = "Testing unsupported scope rejection",
            AudienceScope = "Faculty"
        };
        var invalidScopeRes = await controller.ApiCreateNotice(invalidScopeReq, CancellationToken.None);
        var invalidScopeResult = Assert.IsType<ContentResult>(invalidScopeRes);
        Assert.Equal(StatusCodes.Status400BadRequest, invalidScopeResult.StatusCode);
        Assert.Contains("Unsupported audience scope", invalidScopeResult.Content);

        // 6. Missing Department target when Department scope selected is rejected with 400
        var missingTargetReq = new CreateNoticeRequest
        {
            Title = "Missing Target Notice",
            Body = "Testing missing target rejection",
            AudienceScope = "Department",
            DepartmentId = null
        };
        var missingTargetRes = await controller.ApiCreateNotice(missingTargetReq, CancellationToken.None);
        var missingTargetResult = Assert.IsType<ContentResult>(missingTargetRes);
        Assert.Equal(StatusCodes.Status400BadRequest, missingTargetResult.StatusCode);
        Assert.Contains("Department target is required", missingTargetResult.Content);

        // 7. Nonexistent Department ID is rejected with 400
        var nonexistentTargetReq = new CreateNoticeRequest
        {
            Title = "Nonexistent Dept Notice",
            Body = "Testing nonexistent target rejection",
            AudienceScope = "Department",
            DepartmentId = 999999
        };
        var nonexistentTargetRes = await controller.ApiCreateNotice(nonexistentTargetReq, CancellationToken.None);
        var nonexistentTargetResult = Assert.IsType<ContentResult>(nonexistentTargetRes);
        Assert.Equal(StatusCodes.Status400BadRequest, nonexistentTargetResult.StatusCode);
        Assert.Contains("does not exist", nonexistentTargetResult.Content);

        // 8. Verify created notices appear in ApiNotices with correct target information
        var noticesListRes = await controller.ApiNotices(CancellationToken.None);
        var noticesListResult = Assert.IsType<ContentResult>(noticesListRes);
        Assert.Contains(allTitle, noticesListResult.Content);
        Assert.Contains(deptTitle, noticesListResult.Content);
        Assert.Contains(semTitle, noticesListResult.Content);
        Assert.Contains(secTitle, noticesListResult.Content);
    }

    [Fact]
    public async Task AdminApi_UpdateRoom_Succeeds()
    {
        var controller = CreateAdminController();

        var roomNumber = "R-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var createModel = new RoomCreateEditViewModel
        {
            RoomNumber = roomNumber,
            Building = "Science Complex",
            Type = "Classroom",
            Capacity = 45,
            IsAvailable = true
        };

        var createRes = await controller.ApiCreateRoom(createModel, CancellationToken.None);
        var createResult = Assert.IsType<ContentResult>(createRes);
        Assert.Equal(StatusCodes.Status200OK, createResult.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var room = await db.Rooms.FirstAsync(r => r.RoomNumber == roomNumber);

        var updateModel = new RoomCreateEditViewModel
        {
            RoomId = room.RoomId,
            RoomNumber = roomNumber,
            Building = "Engineering Complex",
            Type = "Laboratory",
            Capacity = 60,
            IsAvailable = true
        };

        var updateRes = await controller.ApiUpdateRoom(updateModel, CancellationToken.None);
        var updateResult = Assert.IsType<ContentResult>(updateRes);
        Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);

        var refreshedRoom = await db.Rooms.AsNoTracking().FirstAsync(r => r.RoomId == room.RoomId);
        Assert.Equal("Engineering Complex", refreshedRoom.Building);
        Assert.Equal("Laboratory", refreshedRoom.Type);
        Assert.Equal(60, refreshedRoom.Capacity);
    }

    [Fact]
    public async Task AdminApi_UpdateTeacher_Succeeds()
    {
        var controller = CreateAdminController();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var teacher = await db.Teachers.Include(t => t.User).FirstAsync();
        var origFullName = teacher.User.FullName;
        var origInitials = teacher.LecturerInitials ?? teacher.User.Initials ?? "GMB";
        var origDepartmentId = teacher.DepartmentId;
        var origDesignation = teacher.Designation ?? "Professor";
        var origOfficeRoom = teacher.OfficeRoom ?? "Academic Bldg-1, Room 401";
        var origStatus = teacher.Status;
        var origIsUserActive = teacher.User.IsActive;

        try
        {
            var updatedName = "Prof. " + Guid.NewGuid().ToString("N")[..5];
            var updateModel = new TeacherEditViewModel
            {
                TeacherId = teacher.TeacherId,
                UserId = teacher.UserId,
                FullName = updatedName,
                Initials = "TST",
                DepartmentId = teacher.DepartmentId,
                Designation = "Associate Professor",
                OfficeRoom = "Room 404",
                Status = "Active",
                IsUserActive = true
            };

            var updateRes = await controller.ApiUpdateTeacher(updateModel, CancellationToken.None);
            var updateResult = Assert.IsType<ContentResult>(updateRes);
            Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);

            var refreshedTeacher = await db.Teachers.Include(t => t.User).AsNoTracking().FirstAsync(t => t.TeacherId == teacher.TeacherId);
            Assert.Equal(updatedName, refreshedTeacher.User.FullName);
            Assert.Equal("TST", refreshedTeacher.LecturerInitials);
            Assert.Equal("Associate Professor", refreshedTeacher.Designation);
        }
        finally
        {
            await controller.ApiUpdateTeacher(new TeacherEditViewModel
            {
                TeacherId = teacher.TeacherId,
                UserId = teacher.UserId,
                FullName = origFullName,
                Initials = origInitials,
                DepartmentId = origDepartmentId,
                Designation = origDesignation,
                OfficeRoom = origOfficeRoom,
                Status = origStatus,
                IsUserActive = origIsUserActive
            }, CancellationToken.None);
        }
    }

    [Fact]
    public async Task AdminApi_UpdateStudent_Succeeds()
    {
        var controller = CreateAdminController();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var student = await db.Students.Include(s => s.User).FirstAsync();

        var originalName = student.User.FullName;
        var originalStatus = student.Status;
        var originalIsActive = student.User.IsActive;
        var updatedName = "Student " + Guid.NewGuid().ToString("N")[..5];
        var updateModel = new StudentEditViewModel
        {
            StudentId = student.StudentId,
            UserId = student.UserId,
            FullName = updatedName,
            StudentIdNumber = student.StudentIdNumber,
            DepartmentId = student.DepartmentId,
            SemesterId = student.SemesterId,
            SectionId = student.SectionId,
            EnrollmentSession = student.EnrollmentSession,
            Status = "Active",
            IsUserActive = true
        };

        try
        {
            var updateRes = await controller.ApiUpdateStudent(updateModel, CancellationToken.None);
            var updateResult = Assert.IsType<ContentResult>(updateRes);
            Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);

            var refreshedStudent = await db.Students.Include(s => s.User).AsNoTracking().FirstAsync(s => s.StudentId == student.StudentId);
            Assert.Equal(updatedName, refreshedStudent.User.FullName);
        }
        finally
        {
            await controller.ApiUpdateStudent(new StudentEditViewModel
            {
                StudentId = student.StudentId,
                UserId = student.UserId,
                FullName = student.StudentId == 1 ? "SAJIB AHMED" : originalName,
                StudentIdNumber = student.StudentIdNumber,
                DepartmentId = student.DepartmentId,
                SemesterId = student.SemesterId,
                SectionId = student.SectionId,
                EnrollmentSession = student.EnrollmentSession,
                Status = originalStatus,
                IsUserActive = originalIsActive
            }, CancellationToken.None);
        }
    }

    [Fact]
    public async Task AdminApi_CreateAndUpdateSchedule_EnforcesConflictChecks()
    {
        var controller = CreateAdminController();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();

        var offering = await db.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Section)
            .Include(co => co.Semester)
            .FirstAsync(co => co.IsActive && co.Semester.IsActive);
        var room1 = await db.Rooms.FirstAsync(r => r.IsAvailable);
        var room2 = await db.Rooms.Where(r => r.IsAvailable && r.RoomId != room1.RoomId).FirstOrDefaultAsync() ?? room1;
        var teachers = await db.Teachers.Take(2).ToListAsync();
        var teacher1 = teachers[0];
        var teacher2 = teachers.Count > 1 ? teachers[1] : teacher1;

        byte testDay = 6;
        byte testSlot1 = 1;
        byte testSlot2 = 2;

        var existingTestSchedules = await db.ClassSchedules.Where(cs => cs.DayOfWeek == testDay).ToListAsync();
        if (existingTestSchedules.Any())
        {
            db.ClassSchedules.RemoveRange(existingTestSchedules);
            await db.SaveChangesAsync();
        }

        // 1. Create schedule successfully
        var createModel = new AdminScheduleCreateDto
        {
            OfferingId = offering.OfferingId,
            RoomId = room1.RoomId,
            TeacherId = teacher1.TeacherId,
            DayOfWeek = testDay,
            DayName = "Saturday",
            SlotNumber = testSlot1,
            Notes = "Test Schedule 1"
        };

        var createRes = await controller.ApiCreateSchedule(createModel, CancellationToken.None);
        var createResult = Assert.IsType<ContentResult>(createRes);
        Assert.Equal(StatusCodes.Status200OK, createResult.StatusCode);

        var createdSchedule = await db.ClassSchedules.FirstAsync(cs => cs.DayOfWeek == testDay && cs.SlotNumber == testSlot1 && cs.RoomId == room1.RoomId);

        // 2. Conflict Check: Room conflict
        var roomConflictModel = new AdminScheduleCreateDto
        {
            OfferingId = offering.OfferingId,
            RoomId = room1.RoomId,
            TeacherId = teacher2.TeacherId,
            DayOfWeek = testDay,
            DayName = "Saturday",
            SlotNumber = testSlot1,
            Notes = "Conflicting Room"
        };
        var roomConflictRes = await controller.ApiCreateSchedule(roomConflictModel, CancellationToken.None);
        var roomConflictResult = Assert.IsType<ContentResult>(roomConflictRes);
        Assert.Equal(StatusCodes.Status409Conflict, roomConflictResult.StatusCode);
        Assert.Contains("Room conflict", roomConflictResult.Content);

        // 3. Conflict Check: Teacher conflict
        if (room2.RoomId != room1.RoomId)
        {
            var teacherConflictModel = new AdminScheduleCreateDto
            {
                OfferingId = offering.OfferingId,
                RoomId = room2.RoomId,
                TeacherId = teacher1.TeacherId,
                DayOfWeek = testDay,
                DayName = "Saturday",
                SlotNumber = testSlot1,
                Notes = "Conflicting Teacher"
            };
            var teacherConflictRes = await controller.ApiCreateSchedule(teacherConflictModel, CancellationToken.None);
            var teacherConflictResult = Assert.IsType<ContentResult>(teacherConflictRes);
            Assert.Equal(StatusCodes.Status409Conflict, teacherConflictResult.StatusCode);
            Assert.Contains("Teacher conflict", teacherConflictResult.Content);
        }

        // 4. Update Schedule to testSlot2 successfully
        var updateModel = new AdminScheduleUpdateDto
        {
            ScheduleId = createdSchedule.ScheduleId,
            OfferingId = offering.OfferingId,
            RoomId = room1.RoomId,
            TeacherId = teacher1.TeacherId,
            DayOfWeek = testDay,
            DayName = "Saturday",
            SlotNumber = testSlot2,
            Notes = "Updated Schedule to Slot 2"
        };

        var updateRes = await controller.ApiUpdateSchedule(updateModel, CancellationToken.None);
        var updateResult = Assert.IsType<ContentResult>(updateRes);
        Assert.Equal(StatusCodes.Status200OK, updateResult.StatusCode);

        var refreshedSchedule = await db.ClassSchedules.AsNoTracking().FirstAsync(cs => cs.ScheduleId == createdSchedule.ScheduleId);
        Assert.Equal(testSlot2, refreshedSchedule.SlotNumber);
        Assert.Equal("Updated Schedule to Slot 2", refreshedSchedule.Notes);
    }

    [Fact]
    public async Task AdminApi_CreateSchedule_InactiveSemesterOffering_IsRejected_BR14()
    {
        var controller = CreateAdminController();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();

        var inactiveOffering = await db.CourseOfferings
            .Include(co => co.Semester)
            .FirstOrDefaultAsync(co => !co.Semester.IsActive || !co.IsActive);
        Assert.NotNull(inactiveOffering);

        var room = await db.Rooms.FirstAsync(r => r.IsAvailable);
        var teacher = await db.Teachers.FirstAsync();

        var res = await controller.ApiCreateSchedule(new AdminScheduleCreateDto
        {
            OfferingId = inactiveOffering.OfferingId,
            RoomId = room.RoomId,
            TeacherId = teacher.TeacherId,
            DayOfWeek = 6,
            DayName = "Saturday",
            SlotNumber = 3,
            Notes = "Should be blocked by BR-14"
        }, CancellationToken.None);

        var badRequest = Assert.IsType<ContentResult>(res);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
        Assert.Contains("BR-14", badRequest.Content);
    }

    [Fact]
    public async Task AcademicService_CreateCourseOffering_RejectsCrossSemesterSectionOrInactiveCourse()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var academicSvc = scope.ServiceProvider.GetRequiredService<IAcademicManagementService>();

        var course = await db.Courses.AsNoTracking().FirstAsync(c => c.IsActive);
        var teacher = await db.Teachers.AsNoTracking().FirstAsync(t => t.Status == "Active");
        var sem1Section = await db.Sections.AsNoTracking().FirstAsync(s => s.IsActive && s.SemesterId == 1);
        var otherSemester = await db.Semesters.AsNoTracking().FirstOrDefaultAsync(s => s.SemesterId != 1);
        if (otherSemester == null)
        {
            return;
        }

        var (ok, err) = await academicSvc.CreateCourseOfferingAsync(new CourseOfferingCreateEditViewModel
        {
            CourseId = course.CourseId,
            SemesterId = otherSemester.SemesterId,
            SectionId = sem1Section.SectionId,
            PrimaryTeacherId = teacher.TeacherId,
            MaxStudents = 50,
            IsActive = true
        });

        Assert.False(ok);
        Assert.Contains("semester", err ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AcademicService_DropEnrollment_PreservesHistoricalRowAsDropped_AndAllowsReEnroll()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var academicSvc = scope.ServiceProvider.GetRequiredService<IAcademicManagementService>();

        // Find an active offering and an active student not currently enrolled in it
        var offering = await db.CourseOfferings.AsNoTracking().FirstAsync(co => co.IsActive && co.SemesterId == 1);
        var student = await db.Students.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Status == "Active" &&
                                      !db.CourseEnrollments.Any(ce => ce.OfferingId == offering.OfferingId && ce.StudentId == s.StudentId));
        if (student == null)
        {
            return;
        }

        var (enrollOk, enrollErr) = await academicSvc.EnrollStudentAsync(offering.OfferingId, student.StudentId);
        Assert.True(enrollOk, enrollErr);

        var enrollment = await db.CourseEnrollments.AsNoTracking()
            .FirstAsync(ce => ce.OfferingId == offering.OfferingId && ce.StudentId == student.StudentId);
        try
        {
            Assert.Equal("Enrolled", enrollment.Status);

            var (dropOk, dropErr) = await academicSvc.DropEnrollmentAsync(enrollment.EnrollmentId);
            Assert.True(dropOk, dropErr);

            // Row is preserved with Status = "Dropped" (never hard-deleted)
            var dropped = await db.CourseEnrollments.AsNoTracking()
                .FirstOrDefaultAsync(ce => ce.EnrollmentId == enrollment.EnrollmentId);
            Assert.NotNull(dropped);
            Assert.Equal("Dropped", dropped!.Status);

            // Re-enrolling re-activates cleanly without duplicate-key violation
            var (reOk, reErr) = await academicSvc.EnrollStudentAsync(offering.OfferingId, student.StudentId);
            Assert.True(reOk, reErr);

            var reEnrolled = await db.CourseEnrollments.AsNoTracking()
                .FirstAsync(ce => ce.EnrollmentId == enrollment.EnrollmentId);
            Assert.Equal("Enrolled", reEnrolled.Status);
        }
        finally
        {
            await db.CourseEnrollments.Where(ce => ce.EnrollmentId == enrollment.EnrollmentId).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task AdminApi_CreateSchedule_InvalidSlotOrDayRejected_AndValidScheduleNotifiesAndAudits()
    {
        var controller = CreateAdminController();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();

        var offering = await db.CourseOfferings.Include(co => co.Semester).FirstAsync(co => co.IsActive && co.Semester.IsActive);
        var room = await db.Rooms.FirstAsync(r => r.IsAvailable);
        var teacher = await db.Teachers.FirstAsync(t => t.Status == "Active");

        var badSlotRes = await controller.ApiCreateSchedule(new AdminScheduleCreateDto
        {
            OfferingId = offering.OfferingId,
            RoomId = room.RoomId,
            TeacherId = teacher.TeacherId,
            DayOfWeek = 6,
            DayName = "Friday",
            SlotNumber = 99
        }, CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ContentResult>(badSlotRes).StatusCode);

        var badDayRes = await controller.ApiCreateSchedule(new AdminScheduleCreateDto
        {
            OfferingId = offering.OfferingId,
            RoomId = room.RoomId,
            TeacherId = teacher.TeacherId,
            DayOfWeek = 9,
            DayName = "InvalidDay",
            SlotNumber = 1
        }, CancellationToken.None);
        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<ContentResult>(badDayRes).StatusCode);

        // Find an unused Friday/Saturday slot for clean creation + notification + audit verification
        byte? freeDay = null;
        byte? freeSlot = null;
        foreach (byte d in new byte[] { 6, 7 })
        {
            foreach (byte s in new byte[] { 1, 2, 3, 4, 5, 6, 7 })
            {
                var busy = await db.ClassSchedules.AnyAsync(cs => cs.DayOfWeek == d && cs.SlotNumber == s &&
                    (cs.RoomId == room.RoomId || cs.TeacherId == teacher.TeacherId || cs.CourseOffering.SectionId == offering.SectionId));
                if (!busy) { freeDay = d; freeSlot = s; break; }
            }
            if (freeDay.HasValue) break;
        }
        if (!freeDay.HasValue) return;

        var okRes = await controller.ApiCreateSchedule(new AdminScheduleCreateDto
        {
            OfferingId = offering.OfferingId,
            RoomId = room.RoomId,
            TeacherId = teacher.TeacherId,
            DayOfWeek = freeDay.Value,
            SlotNumber = freeSlot!.Value,
            Notes = "Prompt 4 verified schedule"
        }, CancellationToken.None);

        var okContent = Assert.IsType<ContentResult>(okRes);
        Assert.Equal(StatusCodes.Status200OK, okContent.StatusCode);

        var scheduleId = System.Text.Json.JsonDocument.Parse(okContent.Content!).RootElement.GetProperty("scheduleId").GetInt32();
        try
        {
            var hasAudit = await db.AuditLogs.AnyAsync(a => a.EntityType == "ClassSchedule" && a.EntityId == scheduleId.ToString() && a.Action == "Create");
            Assert.True(hasAudit);

            var hasNotif = await db.Notifications.AnyAsync(n => n.RelatedEntityType == "ClassSchedule" && n.RelatedEntityId == scheduleId.ToString() && n.UserId == teacher.UserId);
            Assert.True(hasNotif);
        }
        finally
        {
            await db.Notifications.Where(n => n.RelatedEntityType == "ClassSchedule" && n.RelatedEntityId == scheduleId.ToString()).ExecuteDeleteAsync();
            await db.ClassSchedules.Where(cs => cs.ScheduleId == scheduleId).ExecuteDeleteAsync();
        }
    }
}

