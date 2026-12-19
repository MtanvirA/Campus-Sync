using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class AcademicManagementTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public AcademicManagementTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private (CampusSyncDbContext Context, IAcademicManagementService Service, IAuditService AuditService) CreateServices()
    {
        var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var academicService = scope.ServiceProvider.GetRequiredService<IAcademicManagementService>();
        var auditService = scope.ServiceProvider.GetRequiredService<IAuditService>();
        return (context, academicService, auditService);
    }

    [Fact]
    public async Task Test_01_CreateSemester_Succeeds()
    {
        var (_, service, _) = CreateServices();
        var uniqueBatch = "Batch-" + Guid.NewGuid().ToString("N")[..6];

        var model = new SemesterCreateEditViewModel
        {
            SemesterNumber = 6,
            Batch = uniqueBatch,
            AcademicYear = "2026-2027",
            Title = $"6th Semester ({uniqueBatch})",
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(5)),
            IsActive = false
        };

        var (success, error) = await service.CreateSemesterAsync(model);

        Assert.True(success, $"Failed to create semester: {error}");
    }

    [Fact]
    public async Task Test_02_ActivateSemester_EnforcesSingleActiveSemester_BR14()
    {
        var (context, service, _) = CreateServices();
        var uniqueBatch = "ActSem-" + Guid.NewGuid().ToString("N")[..6];

        var model = new SemesterCreateEditViewModel
        {
            SemesterNumber = 3,
            Batch = uniqueBatch,
            AcademicYear = "2026-2027",
            Title = $"3rd Semester ({uniqueBatch})",
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow),
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(5)),
            IsActive = false
        };

        var (createSuccess, _) = await service.CreateSemesterAsync(model);
        Assert.True(createSuccess);

        var created = await context.Semesters.FirstAsync(s => s.Batch == uniqueBatch);
        var (activateSuccess, _) = await service.ActivateSemesterAsync(created.SemesterId);
        Assert.True(activateSuccess);

        var activeCount = await context.Semesters.CountAsync(s => s.IsActive);
        Assert.Equal(1, activeCount);

        var currentActive = await service.GetActiveSemesterAsync();
        Assert.NotNull(currentActive);
        Assert.Equal(created.SemesterId, currentActive.SemesterId);

        // Restore Semester 1 to active for subsequent tests
        await service.ActivateSemesterAsync(1);
    }

    [Fact]
    public async Task Test_03_CreateCourse_Succeeds()
    {
        var (context, service, _) = CreateServices();
        var dept = await context.Departments.FirstAsync(d => d.IsActive);
        var uniqueCode = $"CS-{Guid.NewGuid():N}"[..8].ToUpperInvariant();

        var model = new CourseCreateEditViewModel
        {
            DepartmentId = dept.DepartmentId,
            CourseCode = uniqueCode,
            CourseTitle = "Test Distributed Systems",
            Credits = 3.0m,
            SemesterNumber = 5,
            CourseType = "Theory",
            IsActive = true
        };

        var (success, error) = await service.CreateCourseAsync(model);
        Assert.True(success, $"Failed to create course: {error}");

        var courseInDb = await context.Courses.FirstOrDefaultAsync(c => c.CourseCode == uniqueCode);
        Assert.NotNull(courseInDb);
        Assert.Equal("Test Distributed Systems", courseInDb.CourseTitle);
    }

    [Fact]
    public async Task Test_04_CreateSection_And_AssignCR_Succeeds_BR08()
    {
        var (context, service, _) = CreateServices();
        var dept = await context.Departments.FirstAsync(d => d.IsActive);
        var sem = await context.Semesters.FirstAsync(s => s.SemesterId == 1);
        var uniqueSecName = $"S-{Guid.NewGuid():N}"[..6].ToUpperInvariant();

        var model = new SectionCreateEditViewModel
        {
            DepartmentId = dept.DepartmentId,
            SemesterId = sem.SemesterId,
            SectionName = uniqueSecName,
            IsActive = true
        };

        var (success, error) = await service.CreateSectionAsync(model);
        Assert.True(success, $"Failed to create section: {error}");

        var section = await context.Sections.FirstAsync(s => s.DepartmentId == dept.DepartmentId && s.SectionName == uniqueSecName);
        Assert.NotNull(section);

        // Assign CR (UserId 37 / Kazi Tanvir Ahamed)
        var crUser = await context.Users.FirstAsync(u => u.Email == "2302014@student.pstu.ac.bd");
        var (crSuccess, crError) = await service.AssignClassRepresentativeAsync(section.SectionId, crUser.Id);
        Assert.True(crSuccess, $"Failed to assign CR: {crError}");

        var updatedSec = await context.Sections.FirstAsync(s => s.SectionId == section.SectionId);
        Assert.Equal(crUser.Id, updatedSec.ClassRepresentativeUserId);
    }

    [Fact]
    public async Task Test_05_CreateTeacher_TransactionallyCreatesUserAndProfile()
    {
        var (context, service, _) = CreateServices();
        var dept = await context.Departments.FirstAsync(d => d.IsActive);
        var uniqueEmail = "prof.test." + Guid.NewGuid().ToString("N")[..6] + "@pstu.ac.bd";

        var model = new TeacherCreateViewModel
        {
            FullName = "Prof. Test Teacher",
            Email = uniqueEmail,
            Initials = "PT",
            Password = "CampusSync2026!#",
            DepartmentId = dept.DepartmentId,
            Designation = "Professor",
            OfficeRoom = "Room 501"
        };

        var (success, error) = await service.CreateTeacherAsync(model);
        Assert.True(success, $"Failed to create teacher: {error}");

        var teacherUser = await context.Users.Include(u => u.TeacherProfile).FirstOrDefaultAsync(u => u.Email == uniqueEmail);
        Assert.NotNull(teacherUser);
        Assert.NotNull(teacherUser.TeacherProfile);
        Assert.Equal("teacher", teacherUser.Role);
        Assert.Equal("Professor", teacherUser.TeacherProfile.Designation);
    }

    [Fact]
    public async Task Test_06_CreateStudent_TransactionallyCreatesUserAndProfile()
    {
        var (context, service, _) = CreateServices();
        var dept = await context.Departments.FirstAsync(d => d.IsActive);
        var sem = await context.Semesters.FirstAsync();
        var sec = await context.Sections.FirstAsync(s => s.DepartmentId == dept.DepartmentId);
        var uniqueRoll = "Roll-" + Random.Shared.Next(100000, 999999);
        var uniqueEmail = "student.test." + Guid.NewGuid().ToString("N")[..6] + "@pstu.ac.bd";

        var model = new StudentCreateViewModel
        {
            FullName = "Test Student",
            Email = uniqueEmail,
            StudentIdNumber = uniqueRoll,
            Password = "CampusSync2026!#",
            DepartmentId = dept.DepartmentId,
            SemesterId = sem.SemesterId,
            SectionId = sec.SectionId,
            EnrollmentSession = "2024-2025"
        };

        var (success, error) = await service.CreateStudentAsync(model);
        Assert.True(success, $"Failed to create student: {error}");

        var studentUser = await context.Users.Include(u => u.StudentProfile).FirstOrDefaultAsync(u => u.Email == uniqueEmail);
        Assert.NotNull(studentUser);
        Assert.NotNull(studentUser.StudentProfile);
        Assert.Equal("student", studentUser.Role);
        Assert.Equal(uniqueRoll, studentUser.StudentProfile.StudentIdNumber);
    }

    [Fact]
    public async Task Test_07_CreateCourseOffering_AssignsTeacherToCourseAndSection()
    {
        var (context, service, _) = CreateServices();
        var dept = await context.Departments.FirstAsync(d => d.IsActive);
        var teacher = await context.Teachers.FirstAsync(t => t.Status == "Active");
        var sem = await context.Semesters.FirstAsync();

        // Create new course and section to guarantee uniqueness
        var uniqueCode = $"CO-{Guid.NewGuid():N}"[..7].ToUpperInvariant();
        var uniqueSec = $"S{Guid.NewGuid():N}"[..6].ToUpperInvariant();

        var (cSuccess, _) = await service.CreateCourseAsync(new CourseCreateEditViewModel
        {
            DepartmentId = dept.DepartmentId,
            CourseCode = uniqueCode,
            CourseTitle = "Assignment Test Course",
            Credits = 3.0m,
            SemesterNumber = 1,
            CourseType = "Theory"
        });
        Assert.True(cSuccess);

        var (sSuccess, _) = await service.CreateSectionAsync(new SectionCreateEditViewModel
        {
            DepartmentId = dept.DepartmentId,
            SemesterId = sem.SemesterId,
            SectionName = uniqueSec
        });
        Assert.True(sSuccess);

        var course = await context.Courses.FirstAsync(c => c.CourseCode == uniqueCode);
        var section = await context.Sections.FirstAsync(s => s.DepartmentId == dept.DepartmentId && s.SectionName == uniqueSec);

        var model = new CourseOfferingCreateEditViewModel
        {
            CourseId = course.CourseId,
            SemesterId = sem.SemesterId,
            SectionId = section.SectionId,
            PrimaryTeacherId = teacher.TeacherId,
            MaxStudents = 60,
            IsActive = true
        };

        var (success, error) = await service.CreateCourseOfferingAsync(model);
        Assert.True(success, $"Failed to create course offering: {error}");

        var offeringInDb = await context.CourseOfferings
            .FirstOrDefaultAsync(co => co.CourseId == course.CourseId && co.SectionId == section.SectionId);
        Assert.NotNull(offeringInDb);
        Assert.Equal(teacher.TeacherId, offeringInDb.PrimaryTeacherId);
    }

    [Fact]
    public async Task Test_08_EnrollStudent_AddsStudentToOffering_BR09()
    {
        var (context, service, _) = CreateServices();
        var student = await context.Students.FirstAsync(s => s.Status == "Active");
        var offering = await context.CourseOfferings.FirstAsync(co => co.IsActive);

        // Remove any pre-existing enrollment to test clean enrollment
        var existing = await context.CourseEnrollments
            .FirstOrDefaultAsync(ce => ce.OfferingId == offering.OfferingId && ce.StudentId == student.StudentId);
        if (existing != null)
        {
            context.CourseEnrollments.Remove(existing);
            await context.SaveChangesAsync();
        }

        var (success, error) = await service.EnrollStudentAsync(offering.OfferingId, student.StudentId);
        Assert.True(success, $"Failed to enroll student: {error}");

        var enrollmentInDb = await context.CourseEnrollments
            .FirstOrDefaultAsync(ce => ce.OfferingId == offering.OfferingId && ce.StudentId == student.StudentId);
        Assert.NotNull(enrollmentInDb);
        Assert.Equal("Enrolled", enrollmentInDb.Status);
    }

    [Fact]
    public async Task Test_09_CreateClassroom_Succeeds()
    {
        var (context, service, _) = CreateServices();
        var uniqueRoom = "CR-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        var model = new RoomCreateEditViewModel
        {
            RoomNumber = uniqueRoom,
            Building = "Main Academic Complex",
            Type = "Classroom",
            Capacity = 65,
            IsAvailable = true
        };

        var (success, error) = await service.CreateRoomAsync(model);
        Assert.True(success, $"Failed to create classroom: {error}");

        var room = await context.Rooms.FirstOrDefaultAsync(r => r.RoomNumber == uniqueRoom);
        Assert.NotNull(room);
        Assert.Equal("Classroom", room.Type);
    }

    [Fact]
    public async Task Test_10_CreateLaboratory_Succeeds()
    {
        var (context, service, _) = CreateServices();
        var uniqueLab = "LAB-" + Random.Shared.Next(1000, 9999);

        var model = new RoomCreateEditViewModel
        {
            RoomNumber = uniqueLab,
            Building = "CSE High-Performance Computing Lab",
            Type = "Laboratory",
            Capacity = 45,
            IsAvailable = true
        };

        var (success, error) = await service.CreateRoomAsync(model);
        Assert.True(success, $"Failed to create lab: {error}");

        var lab = await context.Rooms.FirstOrDefaultAsync(r => r.RoomNumber == uniqueLab);
        Assert.NotNull(lab);
        Assert.Equal("Laboratory", lab.Type);
    }

    [Fact]
    public async Task Test_11_EditCourse_UpdatesPropertiesCorrectly()
    {
        var (context, service, _) = CreateServices();
        var course = await context.Courses.FirstAsync();

        var baseTitle = course.CourseTitle.Replace(" (Revised)", "").Trim();
        var editModel = new CourseCreateEditViewModel
        {
            CourseId = course.CourseId,
            DepartmentId = course.DepartmentId,
            CourseCode = course.CourseCode,
            CourseTitle = $"{baseTitle} (Revised)",
            Credits = course.Credits,
            SemesterNumber = course.SemesterNumber,
            CourseType = course.CourseType,
            IsActive = course.IsActive
        };

        var (success, error) = await service.UpdateCourseAsync(editModel);
        Assert.True(success, $"Failed to update course: {error}");

        var updated = await context.Courses.FirstAsync(c => c.CourseId == course.CourseId);
        Assert.Contains("(Revised)", updated.CourseTitle);

        // Revert to base title to prevent length accumulation
        editModel.CourseTitle = baseTitle;
        await service.UpdateCourseAsync(editModel);
    }

    [Fact]
    public async Task Test_12_DeactivateRecord_SoftDeletesWithoutOrphaningHistory()
    {
        var (context, service, _) = CreateServices();
        var dept = await context.Departments.FirstAsync(d => d.IsActive);
        var uniqueEmail = $"deact.test.{Guid.NewGuid():N}@pstu.ac.bd";

        // Create a dedicated teacher for deactivation testing to avoid mutating seed records
        var (createOk, _) = await service.CreateTeacherAsync(new TeacherCreateViewModel
        {
            FullName = "Deactivation Test Teacher",
            Email = uniqueEmail,
            DepartmentId = dept.DepartmentId,
            Designation = "Assistant Professor",
            Initials = "DTT",
            OfficeRoom = "Room-Deact"
        });
        Assert.True(createOk);

        var teacher = await context.Teachers.Include(t => t.User).FirstAsync(t => t.User.Email == uniqueEmail);

        var (success, _) = await service.ToggleTeacherStatusAsync(teacher.TeacherId);
        Assert.True(success);

        var deactivated = await context.Teachers.Include(t => t.User).FirstAsync(t => t.TeacherId == teacher.TeacherId);
        Assert.Equal("On leave", deactivated.Status);
        Assert.False(deactivated.User.IsActive);

        // Historical record still exists in database
        Assert.True(deactivated.TeacherId > 0);

        // Toggle back to active
        await service.ToggleTeacherStatusAsync(teacher.TeacherId);
        var reactivated = await context.Teachers.Include(t => t.User).FirstAsync(t => t.TeacherId == teacher.TeacherId);
        Assert.Equal("Active", reactivated.Status);
        Assert.True(reactivated.User.IsActive);

        // Ensure any seed users that might have been touched in earlier runs are restored
        var seedUsers = await context.Users.Where(u => u.Email != null && u.Email.Contains("@pstu.ac.bd") && !u.Email.Contains("deact")).ToListAsync();
        foreach (var u in seedUsers)
        {
            u.IsActive = true;
        }
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task Test_13_DuplicateCourseCode_RejectsWithValidationFailure()
    {
        var (context, service, _) = CreateServices();
        var existingCourse = await context.Courses.FirstAsync();

        var model = new CourseCreateEditViewModel
        {
            DepartmentId = existingCourse.DepartmentId,
            CourseCode = existingCourse.CourseCode,
            CourseTitle = "Duplicate Attempt",
            Credits = 3.0m,
            SemesterNumber = 1
        };

        var (success, error) = await service.CreateCourseAsync(model);
        Assert.False(success);
        Assert.Contains("already exists", error);
    }

    [Fact]
    public async Task Test_14_DuplicateEnrollment_RejectsWithValidationFailure_BR09()
    {
        var (context, service, _) = CreateServices();
        var enrollment = await context.CourseEnrollments.FirstAsync();

        // Attempt duplicate enrollment for same student and offering
        var (success, error) = await service.EnrollStudentAsync(enrollment.OfferingId, enrollment.StudentId);
        Assert.False(success);
        Assert.Contains("already enrolled", error);
    }

    [Fact]
    public async Task Test_15_InvalidTeacherAssignment_InactiveTeacher_RejectsWithValidationFailure()
    {
        var (context, service, _) = CreateServices();
        var dept = await context.Departments.FirstAsync();
        var sem = await context.Semesters.FirstAsync();
        var sec = await context.Sections.FirstAsync();
        var course = await context.Courses.FirstAsync();

        // Deactivate teacher or use non-existent ID
        var model = new CourseOfferingCreateEditViewModel
        {
            CourseId = course.CourseId,
            SemesterId = sem.SemesterId,
            SectionId = sec.SectionId,
            PrimaryTeacherId = 999999, // Non-existent teacher
            MaxStudents = 50
        };

        var (success, error) = await service.CreateCourseOfferingAsync(model);
        Assert.False(success);
        Assert.Contains("not active or does not exist", error);
    }

    [Theory]
    [InlineData("/Admin/Departments")]
    [InlineData("/Admin/Semesters")]
    [InlineData("/Admin/Courses")]
    [InlineData("/Admin/Sections")]
    [InlineData("/Admin/Teachers")]
    [InlineData("/Admin/Students")]
    [InlineData("/Admin/Rooms")]
    [InlineData("/Admin/Offerings")]
    [InlineData("/Admin/Enrollments")]
    [InlineData("/Admin/AuditLogs")]
    public async Task Test_16_NonAdminAccessToAcademicCrud_Enforces403Forbidden(string adminUrl)
    {
        // Teacher attempting admin CRUD endpoint
        var client = CreateClientForRole("muradul.bashir@pstu.ac.bd", "Teacher", 2);
        var response = await client.GetAsync(adminUrl);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Test_17_AuditLogs_AreGeneratedForAdministrativeActions()
    {
        var (_, service, auditService) = CreateServices();
        var uniqueRoom = "AUDIT-RM-" + Random.Shared.Next(100, 999);

        await service.CreateRoomAsync(new RoomCreateEditViewModel
        {
            RoomNumber = uniqueRoom,
            Building = "Audit Complex",
            Type = "Classroom",
            Capacity = 50
        });

        var recentLogs = await auditService.GetRecentAuditLogsAsync(500);
        var auditEntry = recentLogs.FirstOrDefault(l => l.Target == uniqueRoom);

        Assert.NotNull(auditEntry);
        Assert.Equal("Create", auditEntry.Action);
        Assert.Equal("Room", auditEntry.EntityType);
    }

    private HttpClient CreateClientForRole(string email, string role, int userId)
    {
        var customFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestAuth";
                    options.DefaultChallengeScheme = "TestAuth";
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", options => { });
            });
        });

        var client = customFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        client.DefaultRequestHeaders.Add("X-Test-Email", email);
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-FullName", email);

        return client;
    }
}
