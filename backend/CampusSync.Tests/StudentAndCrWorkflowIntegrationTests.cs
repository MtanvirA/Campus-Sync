using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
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

public class StudentAndCrWorkflowIntegrationTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public StudentAndCrWorkflowIntegrationTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private (
        TController Controller,
        IServiceScope Scope,
        CampusSyncDbContext DbContext
    ) CreateController<TController>(int userId, string email, string role, string fullName = "Test User")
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

    private static JsonDocument ParseResponse(IActionResult actionResult)
    {
        if (actionResult is ContentResult cr)
        {
            return JsonDocument.Parse(cr.Content ?? "{}");
        }
        if (actionResult is JsonResult jr)
        {
            return JsonDocument.Parse(JsonSerializer.Serialize(jr.Value));
        }
        if (actionResult is ObjectResult or)
        {
            return JsonDocument.Parse(JsonSerializer.Serialize(or.Value));
        }
        throw new InvalidOperationException($"Unsupported ActionResult type: {actionResult.GetType().Name}");
    }

    private static bool TryGetProp(JsonElement el, string name, out JsonElement val)
    {
        if (el.ValueKind != JsonValueKind.Object)
        {
            val = default;
            return false;
        }
        if (el.TryGetProperty(name, out val)) return true;
        var camel = char.ToLowerInvariant(name[0]) + name[1..];
        if (el.TryGetProperty(camel, out val)) return true;
        var pascal = char.ToUpperInvariant(name[0]) + name[1..];
        return el.TryGetProperty(pascal, out val);
    }

    private async Task EnsureSemesterOneActiveAsync(CampusSyncDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");
    }

    [Fact]
    public async Task Test_01_StudentDashboard_ReturnsRealMetricsAndTodaySchedule()
    {
        // SAJIB AHMED (UserId: 28, Student, Section A)
        var (controller, scope, db) = CreateController<StudentController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            var actionResult = await controller.DashboardData(CancellationToken.None);
            var doc = ParseResponse(actionResult);

            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
            var data = doc.RootElement.GetProperty("data");
            Assert.True(TryGetProp(data, "fullName", out var fn) || TryGetProp(data, "studentName", out fn));
            Assert.Equal("SAJIB AHMED", fn.GetString());
            Assert.True(TryGetProp(data, "sectionName", out var sn));
            Assert.Contains("A", sn.GetString()!);
            Assert.True(TryGetProp(data, "enrolledCoursesCount", out var cc));
            Assert.True(cc.GetInt32() > 0);
            Assert.True(TryGetProp(data, "todaySchedule", out _) || TryGetProp(data, "todayClasses", out _));
            Assert.True(TryGetProp(data, "recentNotices", out _));
        }
    }

    [Fact]
    public async Task Test_02_StudentTimetable_ReturnsOnlyEnrolledSectionSchedule()
    {
        // SAJIB AHMED (UserId: 28, Student, Section A)
        var (controller, scope, db) = CreateController<StudentController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            var actionResult = await controller.Timetable(null, CancellationToken.None);
            var doc = ParseResponse(actionResult);

            var data = doc.RootElement.GetProperty("data");
            Assert.True(data.GetArrayLength() >= 0);

            // Verify all returned slots belong to Section A
            foreach (var slot in data.EnumerateArray())
            {
                Assert.True(TryGetProp(slot, "section", out var s));
                Assert.Equal("A", s.GetString());
            }

            // Test day filter using a day present in the section routine if slots exist
            if (data.GetArrayLength() > 0)
            {
                var firstSlot = data.EnumerateArray().First();
                Assert.True(TryGetProp(firstSlot, "day", out var dayProp));
                var testDay = dayProp.GetString()!;

                var dayResult = await controller.Timetable(testDay, CancellationToken.None);
                var dayDoc = ParseResponse(dayResult);
                var dayTimetable = dayDoc.RootElement.GetProperty("data");
                Assert.True(dayTimetable.GetArrayLength() > 0);
                foreach (var slot in dayTimetable.EnumerateArray())
                {
                    Assert.True(TryGetProp(slot, "day", out var d));
                    Assert.Equal(testDay, d.GetString());
                }
            }
        }
    }

    [Fact]
    public async Task Test_02B_StudentTimetable_DateSpecificConfirmation()
    {
        // SAJIB AHMED (UserId: 28, Student, Section A)
        var (controller, scope, db) = CreateController<StudentController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            // Find a verified schedule for Section A (e.g. ScheduleId 1 on Sunday)
            var schedule = await db.ClassSchedules
                .FirstAsync(cs => cs.CourseOffering.SectionId == 1 && cs.IsVerified && cs.DayOfWeek == 1);

            // Compute current Sunday occurrence date
            var calendarService = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();
            var today = calendarService.GetCampusToday();
            var diffSunday = ((int)DayOfWeek.Sunday - (int)today.DayOfWeek + 7) % 7;
            var thisSunday = today.AddDays(diffSunday);
            var lastSunday = thisSunday.AddDays(-7);

            // Clean up any existing confirmations for this schedule to avoid test contamination
            var existingConf = await db.ClassConfirmations
                .Where(c => c.ScheduleId == schedule.ScheduleId)
                .ToListAsync();
            db.ClassConfirmations.RemoveRange(existingConf);
            await db.SaveChangesAsync();

            // Scenario 1: A historical cancellation on last Sunday should NOT cause this Sunday's class to be declined
            db.ClassConfirmations.Add(new ClassConfirmation
            {
                ScheduleId = schedule.ScheduleId,
                ClassDate = lastSunday,
                TeacherId = schedule.TeacherId,
                ConfirmationStatus = "Declined",
                Deadline = calendarService.GetConfirmationDeadline(lastSunday),
                ConfirmedAt = DateTime.UtcNow.AddDays(-8),
                Remarks = "Cancelled in previous week"
            });
            await db.SaveChangesAsync();

            // Call timetable
            var result1 = await controller.Timetable("Sunday", CancellationToken.None);
            var doc1 = ParseResponse(result1);
            var data1 = doc1.RootElement.GetProperty("data");
            var item1 = data1.EnumerateArray().FirstOrDefault(e => e.GetProperty("scheduleId").GetInt32() == schedule.ScheduleId);

            Assert.True(item1.ValueKind != JsonValueKind.Undefined);
            // This occurrence has no confirmation yet, so status must be "Pending" and IsReleased must be false
            Assert.Equal("Pending", item1.GetProperty("status").GetString());
            Assert.False(item1.GetProperty("isReleased").GetBoolean());
            Assert.Equal(thisSunday.ToString("yyyy-MM-dd"), item1.GetProperty("dateLabel").GetString());

            // Scenario 2: Add confirmation for thisSunday as "Confirmed"
            db.ClassConfirmations.Add(new ClassConfirmation
            {
                ScheduleId = schedule.ScheduleId,
                ClassDate = thisSunday,
                TeacherId = schedule.TeacherId,
                ConfirmationStatus = "Confirmed",
                Deadline = calendarService.GetConfirmationDeadline(thisSunday),
                ConfirmedAt = DateTime.UtcNow,
                Remarks = "Confirmed for this occurrence"
            });
            await db.SaveChangesAsync();

            var result2 = await controller.Timetable("Sunday", CancellationToken.None);
            var doc2 = ParseResponse(result2);
            var data2 = doc2.RootElement.GetProperty("data");
            var item2 = data2.EnumerateArray().First(e => e.GetProperty("scheduleId").GetInt32() == schedule.ScheduleId);

            Assert.Equal("Confirmed", item2.GetProperty("status").GetString());
            Assert.False(item2.GetProperty("isReleased").GetBoolean());

            // Scenario 3: Update thisSunday's confirmation to "Declined"
            var thisConf = await db.ClassConfirmations
                .FirstAsync(c => c.ScheduleId == schedule.ScheduleId && c.ClassDate == thisSunday);
            thisConf.ConfirmationStatus = "Declined";
            await db.SaveChangesAsync();

            var result3 = await controller.Timetable("Sunday", CancellationToken.None);
            var doc3 = ParseResponse(result3);
            var data3 = doc3.RootElement.GetProperty("data");
            var item3 = data3.EnumerateArray().First(e => e.GetProperty("scheduleId").GetInt32() == schedule.ScheduleId);

            Assert.Equal("Declined", item3.GetProperty("status").GetString());
            Assert.True(item3.GetProperty("isReleased").GetBoolean());

            // Cleanup created confirmations
            var cleanup = await db.ClassConfirmations.Where(c => c.ScheduleId == schedule.ScheduleId).ToListAsync();
            db.ClassConfirmations.RemoveRange(cleanup);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Test_02C_StudentTimetable_UpcomingMakeupReservations()
    {
        // SAJIB AHMED (UserId: 28, Student, Section A)
        var (controller, scope, db) = CreateController<StudentController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            var calendarService = scope.ServiceProvider.GetRequiredService<ICampusCalendarService>();
            var today = calendarService.GetCampusToday();
            var pastDate = today.AddDays(-2);
            var futureDate1 = today.AddDays(2);
            var futureDate2 = today.AddDays(9); // Next week same weekday

            // Clean up any preexisting slot reservations for Section A to guarantee test isolation
            var existingRes = await db.SlotReservations
                .Where(r => r.TargetOffering.SectionId == 1)
                .ToListAsync();
            db.SlotReservations.RemoveRange(existingRes);
            await db.SaveChangesAsync();

            // 1. Create a historical reservation (ClassDate in past)
            var pastRes = new SlotReservation
            {
                OriginalScheduleId = 1,
                ClassDate = pastDate,
                SlotNumber = 3,
                RoomId = 1,
                ReservingTeacherId = 1,
                TargetOfferingId = 1, // Section A offering
                Purpose = "Past makeup session",
                ReservationStatus = "Reserved",
                ReservedAt = DateTime.UtcNow.AddDays(-5)
            };
            db.SlotReservations.Add(pastRes);

            // 2. Create an upcoming reservation (ClassDate in future)
            var futureRes1 = new SlotReservation
            {
                OriginalScheduleId = 1,
                ClassDate = futureDate1,
                SlotNumber = 4,
                RoomId = 2,
                ReservingTeacherId = 1,
                TargetOfferingId = 1,
                Purpose = "Upcoming lab makeup 1",
                ReservationStatus = "Reserved",
                ReservedAt = DateTime.UtcNow
            };
            db.SlotReservations.Add(futureRes1);

            // 3. Create a second upcoming reservation for Section A on another future date
            var futureRes2 = new SlotReservation
            {
                OriginalScheduleId = 2,
                ClassDate = futureDate2,
                SlotNumber = 4,
                RoomId = 3,
                ReservingTeacherId = 1,
                TargetOfferingId = 1,
                Purpose = "Upcoming lab makeup 2",
                ReservationStatus = "Reserved",
                ReservedAt = DateTime.UtcNow
            };
            db.SlotReservations.Add(futureRes2);

            // 4. Create an upcoming reservation for Section B (TargetOfferingId 11) to test section isolation
            var secBRes = new SlotReservation
            {
                OriginalScheduleId = 3,
                ClassDate = futureDate1,
                SlotNumber = 5,
                RoomId = 1,
                ReservingTeacherId = 1,
                TargetOfferingId = 11, // Section B
                Purpose = "Section B only makeup",
                ReservationStatus = "Reserved",
                ReservedAt = DateTime.UtcNow
            };
            db.SlotReservations.Add(secBRes);
            await db.SaveChangesAsync();

            // Query timetable as Section A student
            var actionResult = await controller.Timetable(null, CancellationToken.None);
            var doc = ParseResponse(actionResult);

            var summary = doc.RootElement.GetProperty("summary");
            var extraCount = summary.GetProperty("extraCount").GetInt32();

            // Past reservation must NOT be included in upcoming count (should be 2, not 3 or 4)
            Assert.Equal(2, extraCount);

            var makeupArray = doc.RootElement.GetProperty("upcomingMakeupSessions");
            Assert.Equal(2, makeupArray.GetArrayLength());

            var makeupList = makeupArray.EnumerateArray().ToList();
            // Verify future reservations exist and past/cross-section reservations do not
            Assert.Contains(makeupList, m => m.GetProperty("reservationId").GetInt32() == futureRes1.ReservationId);
            Assert.Contains(makeupList, m => m.GetProperty("reservationId").GetInt32() == futureRes2.ReservationId);
            Assert.DoesNotContain(makeupList, m => m.GetProperty("reservationId").GetInt32() == pastRes.ReservationId);
            Assert.DoesNotContain(makeupList, m => m.GetProperty("reservationId").GetInt32() == secBRes.ReservationId);

            // Verify date labels match
            var f1Item = makeupList.First(m => m.GetProperty("reservationId").GetInt32() == futureRes1.ReservationId);
            Assert.Equal(futureDate1.ToString("yyyy-MM-dd"), f1Item.GetProperty("dateLabel").GetString());

            // Recurring data array must NOT contain the one-off reservations
            var recurringArray = doc.RootElement.GetProperty("data");
            foreach (var item in recurringArray.EnumerateArray())
            {
                Assert.False(item.GetProperty("isExtra").GetBoolean());
            }

            // Cleanup
            var toClean = await db.SlotReservations
                .Where(r => r.ReservationId == pastRes.ReservationId ||
                            r.ReservationId == futureRes1.ReservationId ||
                            r.ReservationId == futureRes2.ReservationId ||
                            r.ReservationId == secBRes.ReservationId)
                .ToListAsync();
            db.SlotReservations.RemoveRange(toClean);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Test_03_StudentCourses_And_Workspace_Authorization_IDOR()
    {
        // SAJIB AHMED (UserId: 28, Student, enrolled in Offering 1 - CCE 221 Sec A)
        var (sajibController, sajibScope, db) = CreateController<CourseController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (sajibScope)
        {
            await EnsureSemesterOneActiveAsync(db);

            // MyCourses returns enrolled offerings (array)
            var myCoursesResult = await sajibController.MyCourses(CancellationToken.None);
            var coursesDoc = ParseResponse(myCoursesResult);
            Assert.True(coursesDoc.RootElement.GetArrayLength() > 0);

            // Workspace for enrolled offering 1 succeeds
            var workspaceResult = await sajibController.Workspace(1, CancellationToken.None);
            var wsDoc = ParseResponse(workspaceResult);
            Assert.True(TryGetProp(wsDoc.RootElement, "courseCode", out var cc));
            Assert.True(cc.GetString() == "CCE-221" || cc.GetString() == "CCE 221");
        }

        // Student 32 (UserId: 59, SHAKHAR MONDOL, Section B) is NOT enrolled in Offering 1 (Section A)
        var (shakharController, shakharScope, _) = CreateController<CourseController>(59, "2302041@student.pstu.ac.bd", "Student", "SHAKHAR MONDOL");
        using (shakharScope)
        {
            var unauthorizedResult = await shakharController.Workspace(1, CancellationToken.None);
            var status = Assert.IsType<ObjectResult>(unauthorizedResult);
            Assert.Equal(403, status.StatusCode);
        }
    }

    [Fact]
    public async Task Test_04_Student_Assignment_Submissions_Deadline_BR11_And_Extension_BR12()
    {
        var (subController, scope, db) = CreateController<AssignmentSubmissionController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            // Create two assignments for Offering 1 (CCE 221 Sec A)
            // 1. Open assignment (future deadline)
            var activeAsg = new Assignment
            {
                OfferingId = 1,
                TeacherId = 1, // Golam Md. Muradul Bashir
                Title = "Active Lab Task " + Guid.NewGuid().ToString("N")[..6],
                Description = "Submit git repository link",
                Deadline = DateTime.UtcNow.AddDays(3),
                MaxMarks = 100,
                CreatedAt = DateTime.UtcNow
            };
            // 2. Expired assignment (past deadline)
            var expiredAsg = new Assignment
            {
                OfferingId = 1,
                TeacherId = 1,
                Title = "Expired Quiz " + Guid.NewGuid().ToString("N")[..6],
                Description = "Overdue task",
                Deadline = DateTime.UtcNow.AddHours(-2),
                MaxMarks = 50,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            };

            db.Assignments.AddRange(activeAsg, expiredAsg);
            await db.SaveChangesAsync();

            // STEP 1: Student submits to active assignment -> SUCCEEDS
            var activeSubmitResult = await subController.Submit(new SubmitAssignmentRequest
            {
                AssignmentId = activeAsg.AssignmentId,
                ContentNotes = "https://github.com/nafis/lab-solutions",
                AttachmentPath = "https://drive.google.com/test-solution.pdf"
            }, CancellationToken.None);

            var activeDoc = ParseResponse(activeSubmitResult);
            Assert.True(activeDoc.RootElement.GetProperty("success").GetBoolean());

            // Verify student can view own submission
            var mySubResult = await subController.MySubmission(activeAsg.AssignmentId, CancellationToken.None);
            var mySubDoc = ParseResponse(mySubResult);
            Assert.True(TryGetProp(mySubDoc.RootElement, "contentNotes", out var cn));
            Assert.Equal("https://github.com/nafis/lab-solutions", cn.GetString());

            // STEP 2: Student submits to expired assignment WITHOUT extension -> REJECTED (BR-11, 403)
            var expiredSubmitResult = await subController.Submit(new SubmitAssignmentRequest
            {
                AssignmentId = expiredAsg.AssignmentId,
                ContentNotes = "Late submission attempt without extension"
            }, CancellationToken.None);

            var expiredStatus = Assert.IsType<ObjectResult>(expiredSubmitResult);
            Assert.Equal(403, expiredStatus.StatusCode);
            var expiredErrDoc = ParseResponse(expiredSubmitResult);
            Assert.True(TryGetProp(expiredErrDoc.RootElement, "message", out var errMsg));
            Assert.Contains("deadline has passed", errMsg.GetString(), StringComparison.OrdinalIgnoreCase);

            // STEP 3: Grant an extension to Student 1 (SAJIB AHMED, StudentId: 1) for expired assignment (BR-12)
            var student = await db.Students.FirstAsync(s => s.UserId == 28);
            var extension = new AssignmentExtension
            {
                AssignmentId = expiredAsg.AssignmentId,
                StudentId = student.StudentId,
                GrantedByTeacherId = 1,
                ExtendedDeadline = DateTime.UtcNow.AddDays(2),
                Reason = "Approved medical excuse",
                GrantedAt = DateTime.UtcNow
            };
            db.AssignmentExtensions.Add(extension);
            await db.SaveChangesAsync();

            // STEP 4: Now student submits to expired assignment WITH valid extension -> SUCCEEDS (BR-12)
            var extensionSubmitResult = await subController.Submit(new SubmitAssignmentRequest
            {
                AssignmentId = expiredAsg.AssignmentId,
                ContentNotes = "Submitted under approved extension"
            }, CancellationToken.None);

            var extDoc = ParseResponse(extensionSubmitResult);
            Assert.True(extDoc.RootElement.GetProperty("success").GetBoolean());
        }
    }

    [Fact]
    public async Task Test_05_Submission_IDOR_StudentCannotViewAnotherStudentsSubmissions()
    {
        // SAJIB AHMED (UserId: 28) submits an assignment
        var (sajibController, scope, db) = CreateController<AssignmentSubmissionController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            var asg = new Assignment
            {
                OfferingId = 1,
                TeacherId = 1,
                Title = "Privacy Test Assignment " + Guid.NewGuid().ToString("N")[..6],
                Deadline = DateTime.UtcNow.AddDays(1),
                MaxMarks = 100,
                CreatedAt = DateTime.UtcNow
            };
            db.Assignments.Add(asg);
            await db.SaveChangesAsync();

            await sajibController.Submit(new SubmitAssignmentRequest
            {
                AssignmentId = asg.AssignmentId,
                ContentNotes = "Secret answer by Sajib",
                AttachmentPath = "https://drive.google.com/private-sajib-work.pdf"
            }, CancellationToken.None);

            // Another student (MD. MAHAFUZ AHMED, UserId: 29) queries MySubmission -> gets 404 (has not submitted)
            var (mahafuzController, mahafuzScope, _) = CreateController<AssignmentSubmissionController>(29, "2302004@student.pstu.ac.bd", "Student", "MD. MAHAFUZ AHMED");
            using (mahafuzScope)
            {
                var mahafuzResult = await mahafuzController.MySubmission(asg.AssignmentId, CancellationToken.None);
                var notFound = Assert.IsType<NotFoundObjectResult>(mahafuzResult);
                Assert.Equal(404, notFound.StatusCode);
            }
        }
    }

    [Fact]
    public async Task Test_06_CR_Dashboard_ReturnsRepresentedSectionAndSectionSchedule()
    {
        // KAZI TANVIR AHAMED (UserId: 37, ClassRepresentative, Section 1 / Section A)
        var (controller, scope, db) = CreateController<CRController>(37, "2302014@student.pstu.ac.bd", "ClassRepresentative", "KAZI TANVIR AHAMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            var actionResult = await controller.DashboardData(CancellationToken.None);
            var doc = ParseResponse(actionResult);

            Assert.True(doc.RootElement.GetProperty("success").GetBoolean());
            var data = doc.RootElement.GetProperty("data");
            Assert.True(TryGetProp(data, "fullName", out var fn) || TryGetProp(data, "crName", out fn));
            Assert.Contains("TANVIR", fn.GetString()!.ToUpperInvariant());
            Assert.True(TryGetProp(data, "representedSectionName", out var sn) || TryGetProp(data, "sectionName", out sn));
            Assert.Contains("A", sn.GetString()!);
            Assert.True(TryGetProp(data, "todaySchedule", out _) || TryGetProp(data, "todayClasses", out _));
            Assert.True(TryGetProp(data, "recentNotices", out _));
        }
    }

    [Fact]
    public async Task Test_07_CR_SectionSchedule_ReturnsOnlyRepresentedSection()
    {
        // KAZI TANVIR AHAMED (UserId: 37, ClassRepresentative, Section A)
        var (controller, scope, db) = CreateController<CRController>(37, "2302014@student.pstu.ac.bd", "ClassRepresentative", "KAZI TANVIR AHAMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            var actionResult = await controller.SectionSchedule(null, CancellationToken.None);
            var doc = ParseResponse(actionResult);

            var data = doc.RootElement.GetProperty("data");
            Assert.True(data.GetArrayLength() >= 0);

            // All schedule items are for Section A
            foreach (var slot in data.EnumerateArray())
            {
                Assert.True(TryGetProp(slot, "section", out var s));
                Assert.Equal("A", s.GetString());
            }
        }
    }

    [Fact]
    public async Task Test_08_CR_Notice_Publishing_Enforces_BR08_SectionScope()
    {
        // KAZI TANVIR AHAMED (UserId: 37, ClassRepresentative, Section A)
        var (noticeController, scope, db) = CreateController<NoticeController>(37, "2302014@student.pstu.ac.bd", "ClassRepresentative", "KAZI TANVIR AHAMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            // 1. CR creates notice for represented section without sectionId (backend derives Section A) -> SUCCEEDS
            var validResult = await noticeController.Create(new CreateNoticeRequest
            {
                Title = "CR Notice For Section A " + Guid.NewGuid().ToString("N")[..6],
                Body = "Please prepare your project slides for tomorrow.",
                AudienceScope = "Section"
            }, CancellationToken.None);

            var validDoc = ParseResponse(validResult);
            Assert.True(validDoc.RootElement.GetProperty("success").GetBoolean());

            // 2. CR attempts to publish notice for another section (Section B, SectionId: 2) -> REJECTED (403, BR-08)
            var crossSectionResult = await noticeController.Create(new CreateNoticeRequest
            {
                Title = "Malicious Cross-Section Notice",
                Body = "Attempting to post to Section B",
                AudienceScope = "Section",
                SectionId = 2
            }, CancellationToken.None);

            var crossStatus = Assert.IsType<ObjectResult>(crossSectionResult);
            Assert.Equal(403, crossStatus.StatusCode);
            var crossErrDoc = ParseResponse(crossSectionResult);
            Assert.True(TryGetProp(crossErrDoc.RootElement, "message", out var crossErrMsg));
            Assert.Contains("section you represent", crossErrMsg.GetString());

            // 3. CR attempts to publish notice with 'Department' or 'All' scope -> REJECTED (403, BR-08)
            var broadScopeResult = await noticeController.Create(new CreateNoticeRequest
            {
                Title = "Department Wide Notice Attempt",
                Body = "CR posting to all departments",
                AudienceScope = "Department"
            }, CancellationToken.None);

            var broadStatus = Assert.IsType<ObjectResult>(broadScopeResult);
            Assert.Equal(403, broadStatus.StatusCode);
            var broadErrDoc = ParseResponse(broadScopeResult);
            Assert.True(TryGetProp(broadErrDoc.RootElement, "message", out var broadErrMsg));
            Assert.Contains("only publish notices with Section scope", broadErrMsg.GetString());
        }
    }

    [Fact]
    public async Task Test_09_CrossSection_Visibility_SectionANotice_HiddenFromSectionB()
    {
        var (noticeController, scope, db) = CreateController<NoticeController>(37, "2302014@student.pstu.ac.bd", "ClassRepresentative", "KAZI TANVIR AHAMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            var noticeTitle = "Exclusive Sec A Notice " + Guid.NewGuid().ToString("N")[..6];
            await noticeController.Create(new CreateNoticeRequest
            {
                Title = noticeTitle,
                Body = "Section A exclusive instructions",
                AudienceScope = "Section"
            }, CancellationToken.None);

            // Student A (SAJIB AHMED, UserId: 28, Section A) CAN see the notice
            var (studentAController, studentAScope, _) = CreateController<NoticeController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
            using (studentAScope)
            {
                var noticesResult = await studentAController.VisibleNotices(null, CancellationToken.None);
                var noticesDoc = ParseResponse(noticesResult);
                var found = false;
                foreach (var n in noticesDoc.RootElement.EnumerateArray())
                {
                    if (TryGetProp(n, "title", out var t) && t.GetString() == noticeTitle)
                    {
                        found = true;
                        break;
                    }
                }
                Assert.True(found, "Student in Section A should see Section A notice.");
            }

            // Student B (SHAKHAR MONDOL, UserId: 59, Section B) CANNOT see the notice
            var (studentBController, studentBScope, _) = CreateController<NoticeController>(59, "2302041@student.pstu.ac.bd", "Student", "SHAKHAR MONDOL");
            using (studentBScope)
            {
                var noticesResult = await studentBController.VisibleNotices(null, CancellationToken.None);
                var noticesDoc = ParseResponse(noticesResult);
                var found = false;
                foreach (var n in noticesDoc.RootElement.EnumerateArray())
                {
                    if (TryGetProp(n, "title", out var t) && t.GetString() == noticeTitle)
                    {
                        found = true;
                        break;
                    }
                }
                Assert.False(found, "Student in Section B must NOT see Section A notice.");
            }
        }
    }

    [Fact]
    public async Task Test_10_Profile_And_Notifications_Management()
    {
        // Student Profile & Notifications
        var (studentController, scope, db) = CreateController<StudentController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
        using (scope)
        {
            await EnsureSemesterOneActiveAsync(db);

            // Profile Data
            var profileResult = await studentController.ProfileData(CancellationToken.None);
            var pDoc = ParseResponse(profileResult);
            Assert.Equal("SAJIB AHMED", pDoc.RootElement.GetProperty("data").GetProperty("fullName").GetString());
            Assert.Equal("A", pDoc.RootElement.GetProperty("data").GetProperty("sectionName").GetString());

            // Update Phone
            var updateResult = await studentController.UpdateProfile(new StudentProfileUpdateDto
            {
                PhoneNumber = "+880 1711 999 888"
            }, CancellationToken.None);
            Assert.True(ParseResponse(updateResult).RootElement.GetProperty("success").GetBoolean());

            // Notifications
            var (notifController, notifScope, _) = CreateController<NotificationController>(28, "2302002@student.pstu.ac.bd", "Student", "SAJIB AHMED");
            using (notifScope)
            {
                var notifListResult = await notifController.List(50, CancellationToken.None);
                var notifListDoc = ParseResponse(notifListResult);
                Assert.True(notifListDoc.RootElement.ValueKind == JsonValueKind.Array);

                var markAllResult = await notifController.MarkAllAsRead(CancellationToken.None);
                Assert.True(ParseResponse(markAllResult).RootElement.GetProperty("success").GetBoolean());
            }
        }

        // CR Profile
        var (crController, crScope, _) = CreateController<CRController>(37, "2302014@student.pstu.ac.bd", "ClassRepresentative", "KAZI TANVIR AHAMED");
        using (crScope)
        {
            var crProfileResult = await crController.ProfileData(CancellationToken.None);
            var crDoc = ParseResponse(crProfileResult);
            Assert.Contains("TANVIR", crDoc.RootElement.GetProperty("data").GetProperty("fullName").GetString()!.ToUpperInvariant());
            Assert.Equal("A", crDoc.RootElement.GetProperty("data").GetProperty("representedSectionName").GetString());

            var crUpdateResult = await crController.UpdateProfile(new StudentProfileUpdateDto
            {
                PhoneNumber = "+880 1722 333 444"
            }, CancellationToken.None);
            Assert.True(ParseResponse(crUpdateResult).RootElement.GetProperty("success").GetBoolean());
        }
    }
}
