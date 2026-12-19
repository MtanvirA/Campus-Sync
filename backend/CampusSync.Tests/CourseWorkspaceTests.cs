using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class CourseWorkspaceTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public CourseWorkspaceTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private (
        CampusSyncDbContext Context,
        ICourseAccessService CourseAccessService,
        IResourceService ResourceService,
        INoticeService NoticeService,
        IAssignmentService AssignmentService,
        IAssignmentSubmissionService SubmissionService,
        ICourseWorkspaceService WorkspaceService,
        INotificationService NotificationService,
        IAuditService AuditService) CreateServices()
    {
        var scope = _factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        return (
            sp.GetRequiredService<CampusSyncDbContext>(),
            sp.GetRequiredService<ICourseAccessService>(),
            sp.GetRequiredService<IResourceService>(),
            sp.GetRequiredService<INoticeService>(),
            sp.GetRequiredService<IAssignmentService>(),
            sp.GetRequiredService<IAssignmentSubmissionService>(),
            sp.GetRequiredService<ICourseWorkspaceService>(),
            sp.GetRequiredService<INotificationService>(),
            sp.GetRequiredService<IAuditService>()
        );
    }

    private async Task EnsureSemesterOneActiveAsync(CampusSyncDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");
    }

    [Fact]
    public async Task Test_01_EnrolledStudentCanAccessCourse()
    {
        var (context, _, _, _, _, _, workspaceService, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 1 (SAJIB AHMED, UserId: 28) is enrolled in Offering 1 (CCE 221 Sec A)
        var workspace = await workspaceService.GetCourseWorkspaceAsync(offeringId: 1, userId: 28);

        Assert.NotNull(workspace);
        Assert.True(workspace.CourseCode == "CCE-221" || workspace.CourseCode == "CCE 221");
        Assert.Equal("A", workspace.SectionName);
        Assert.True(workspace.UserIsStudent);
    }

    [Fact]
    public async Task Test_02_NonEnrolledStudentCannotAccessCourse_IDOR()
    {
        var (context, _, _, _, _, _, workspaceService, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 32 (SHAKHAR MONDOL, UserId: 59, Sec B) is NOT enrolled in Offering 1 (Sec A)
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            workspaceService.GetCourseWorkspaceAsync(offeringId: 1, userId: 59));

        Assert.Contains("not authorized", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_03_AssignedTeacherCanAccessAndManageCourse()
    {
        var (context, accessService, _, _, _, _, workspaceService, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 (Golam Md. Muradul Bashir, UserId: 2) is primary teacher of Offering 1
        var canAccess = await accessService.CanUserAccessOfferingAsync(userId: 2, offeringId: 1);
        var canManage = await accessService.CanUserManageOfferingAsync(userId: 2, offeringId: 1);
        var workspace = await workspaceService.GetCourseWorkspaceAsync(offeringId: 1, userId: 2);

        Assert.True(canAccess);
        Assert.True(canManage);
        Assert.NotNull(workspace);
        Assert.True(workspace.UserIsTeacher);
    }

    [Fact]
    public async Task Test_04_UnrelatedTeacherCannotManageCourse_IDOR()
    {
        var (context, accessService, _, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 2 (Dr. Md. Samsuzzaman, UserId: 3) teaches Offering 3, NOT Offering 1
        var canManage = await accessService.CanUserManageOfferingAsync(userId: 3, offeringId: 1);

        Assert.False(canManage);
    }

    [Fact]
    public async Task Test_05_TeacherCanCreateResourceForAssignedCourse()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var request = new CreateResourceRequest
        {
            OfferingId = 1,
            Title = $"Lecture Notes {Guid.NewGuid():N}",
            Description = "Automated test notes on Memory Management",
            FileType = "PDF",
            FileSize = "2.1 MB",
            StoragePath = $"/uploads/test_notes_{Guid.NewGuid():N}.pdf"
        };

        var result = await resourceService.CreateResourceAsync(request, userId: 2); // Teacher 1

        Assert.True(result.Success);
        Assert.NotNull(result.Resource);
        Assert.Equal(request.Title, result.Resource.Title);

        // Verify in DB
        var inDb = await context.CourseResources.FindAsync(result.Resource.ResourceId);
        Assert.NotNull(inDb);
        Assert.Equal(request.StoragePath, inDb.StoragePath);
    }

    [Fact]
    public async Task Test_06_EnrolledStudentCanViewResources()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 1 (UserId: 28) views resources of Offering 1
        var resources = await resourceService.GetOfferingResourcesAsync(offeringId: 1, userId: 28);

        Assert.NotNull(resources);
        Assert.NotEmpty(resources);
    }

    [Fact]
    public async Task Test_07_UnrelatedStudentCannotViewResources_IDOR()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 32 (UserId: 59) attempts to view resources of Offering 1 (where he is NOT enrolled)
        var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            resourceService.GetOfferingResourcesAsync(offeringId: 1, userId: 59));

        Assert.Contains("not authorized", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_08_UnrelatedTeacherCannotDeleteOrReplaceResource_BR12()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 creates a resource
        var createResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = $"Resource By Teacher 1 {Guid.NewGuid():N}",
            StoragePath = "/uploads/res_t1.pdf"
        }, userId: 2);

        Assert.True(createResult.Success);
        var resId = createResult.Resource!.ResourceId;

        // Teacher 2 (UserId: 3) attempts to delete it
        var deleteResult = await resourceService.DeleteResourceAsync(resId, userId: 3);

        Assert.False(deleteResult.Success);
        Assert.Contains("Unauthorized", deleteResult.Message);

        // Teacher 2 attempts to update it
        var updateResult = await resourceService.UpdateResourceAsync(new UpdateResourceRequest
        {
            ResourceId = resId,
            Title = "Tampered Title",
            StoragePath = "/uploads/tampered.pdf"
        }, userId: 3);

        Assert.False(updateResult.Success);
        Assert.Contains("Unauthorized", updateResult.Message);
    }

    [Fact]
    public async Task Test_09_UploadingTeacherCanDeleteResource_BR12()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 creates and then deletes their own resource
        var createResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = $"Temporary Resource {Guid.NewGuid():N}",
            StoragePath = "/uploads/temp_res.pdf"
        }, userId: 2);

        Assert.True(createResult.Success);
        var resId = createResult.Resource!.ResourceId;

        var deleteResult = await resourceService.DeleteResourceAsync(resId, userId: 2);
        Assert.True(deleteResult.Success);

        var inDb = await context.CourseResources.FindAsync(resId);
        Assert.Null(inDb);
    }

    [Fact]
    public async Task Test_10_AdministratorCanManageAndDeletedResource_BR12()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 creates resource
        var createResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = $"Admin Test Resource {Guid.NewGuid():N}",
            StoragePath = "/uploads/admin_test_res.pdf"
        }, userId: 2);

        Assert.True(createResult.Success);
        var resId = createResult.Resource!.ResourceId;

        // Administrator (UserId: 1) deletes it (BR-12 allows admin)
        var deleteResult = await resourceService.DeleteResourceAsync(resId, userId: 1);
        Assert.True(deleteResult.Success);

        var inDb = await context.CourseResources.FindAsync(resId);
        Assert.Null(inDb);
    }

    [Fact]
    public async Task Test_11_TeacherCanPublishNoticeForAssignedSection()
    {
        var (context, _, _, noticeService, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var request = new CreateNoticeRequest
        {
            Title = $"Extra Lab Session Notice {Guid.NewGuid():N}",
            Body = "There will be a special tutorial this Monday.",
            AudienceScope = "Section",
            SectionId = 1
        };

        var result = await noticeService.CreateNoticeAsync(request, userId: 2); // Teacher 1 teaches Sec 1

        Assert.True(result.Success);
        Assert.NotNull(result.Notice);
        Assert.Equal("Section", result.Notice.AudienceScope);
        Assert.Equal("teacher", result.Notice.AuthorRole);
    }

    [Fact]
    public async Task Test_12_CRCanPublishNoticeForRepresentedSection_BR08()
    {
        var (context, _, _, noticeService, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // CR (UserId: 37) represents Section 1
        var request = new CreateNoticeRequest
        {
            Title = $"CR Announcement {Guid.NewGuid():N}",
            Body = "Please submit assignment hard copies tomorrow.",
            AudienceScope = "Section",
            SectionId = 1
        };

        var result = await noticeService.CreateNoticeAsync(request, userId: 37);

        Assert.True(result.Success);
        Assert.NotNull(result.Notice);
        Assert.Equal("cr", result.Notice.AuthorRole);
        Assert.Equal(1, result.Notice.SectionId);
    }

    [Fact]
    public async Task Test_13_CRCannotPublishNoticeForAnotherSection_BR08_IDOR()
    {
        var (context, _, _, noticeService, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // CR (UserId: 37, represents Section 1) attempts to publish notice for Section 2
        var request = new CreateNoticeRequest
        {
            Title = "Unauthorized CR Notice",
            Body = "This should be rejected.",
            AudienceScope = "Section",
            SectionId = 2
        };

        var result = await noticeService.CreateNoticeAsync(request, userId: 37);

        Assert.False(result.Success);
        Assert.Contains("only publish notices for the section you represent", result.Message, StringComparison.OrdinalIgnoreCase);

        // CR attempts to publish with "Department" scope
        var requestDept = new CreateNoticeRequest
        {
            Title = "CR Dept Notice",
            Body = "Should fail.",
            AudienceScope = "Department",
            DepartmentId = 1
        };

        var resultDept = await noticeService.CreateNoticeAsync(requestDept, userId: 37);
        Assert.False(resultDept.Success);
        Assert.Contains("Section scope", resultDept.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_14_StudentsSeeOnlyRelevantNotices_BR09()
    {
        var (context, _, _, noticeService, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Create Section 2 notice
        var sec2NoticeTitle = $"Section 2 Secret Notice {Guid.NewGuid():N}";
        await noticeService.CreateNoticeAsync(new CreateNoticeRequest
        {
            Title = sec2NoticeTitle,
            Body = "Exclusive for Section B.",
            AudienceScope = "Section",
            SectionId = 2
        }, userId: 1); // Admin created

        // Student 1 (Sec A, UserId: 28) views visible notices
        var noticesForSecA = await noticeService.GetVisibleNoticesAsync(userId: 28);
        Assert.DoesNotContain(noticesForSecA, n => n.Title == sec2NoticeTitle);

        // Student 32 (Sec B, UserId: 59) views visible notices
        var noticesForSecB = await noticeService.GetVisibleNoticesAsync(userId: 59);
        Assert.Contains(noticesForSecB, n => n.Title == sec2NoticeTitle);
    }

    [Fact]
    public async Task Test_15_TeacherCanCreateAssignment()
    {
        var (context, _, _, _, assignmentService, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var request = new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Homework Assignment {Guid.NewGuid():N}",
            Description = "Implement Page Replacement Algorithms",
            Deadline = DateTime.UtcNow.AddDays(7),
            MaxMarks = 25.00m
        };

        var result = await assignmentService.CreateAssignmentAsync(request, userId: 2); // Teacher 1

        Assert.True(result.Success);
        Assert.NotNull(result.Assignment);
        Assert.Equal(request.Title, result.Assignment.Title);
        Assert.Equal(25.00m, result.Assignment.MaxMarks);
    }

    [Fact]
    public async Task Test_16_StudentSeesEnrolledCourseAssignment_UnrelatedStudentCannot()
    {
        var (context, _, _, _, assignmentService, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Create assignment for Offering 1 (Sec A)
        var createResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Enrolled Test Assignment {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(5),
            MaxMarks = 20.00m
        }, userId: 2);

        Assert.True(createResult.Success);
        var assignId = createResult.Assignment!.AssignmentId;

        // Enrolled Student 1 (UserId: 28) can view
        var assignments = await assignmentService.GetOfferingAssignmentsAsync(offeringId: 1, userId: 28);
        Assert.Contains(assignments, a => a.AssignmentId == assignId);

        // Unenrolled Student 32 (UserId: 59) cannot view
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            assignmentService.GetOfferingAssignmentsAsync(offeringId: 1, userId: 59));
    }

    [Fact]
    public async Task Test_17_SubmissionBeforeDeadlineSucceeds_BR11()
    {
        var (context, _, _, _, assignmentService, submissionService, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"On-Time Test Assignment {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(3),
            MaxMarks = 20.00m
        }, userId: 2);

        var assignId = assignResult.Assignment!.AssignmentId;

        // Student 1 (UserId: 28) submits before deadline
        var submissionTime = DateTime.UtcNow.AddDays(1);
        var result = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = "My initial solution",
            AttachmentPath = "/uploads/submissions/test_sol.zip"
        }, userId: 28, submissionTimeUtc: submissionTime);

        Assert.True(result.Success);
        Assert.NotNull(result.Submission);
        Assert.False(result.Submission.IsLate);
        Assert.Equal("Submitted", result.Submission.Status);
    }

    [Fact]
    public async Task Test_18_SubmissionAfterDeadlineFailsWithoutExtension_BR11()
    {
        var (context, _, _, _, assignmentService, submissionService, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Late Test Assignment {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(2),
            MaxMarks = 20.00m
        }, userId: 2);

        var assignId = assignResult.Assignment!.AssignmentId;

        // Student 1 (UserId: 28) attempts to submit after deadline
        var lateSubmissionTime = DateTime.UtcNow.AddDays(4); // 2 days past deadline
        var result = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = "Late submission attempt"
        }, userId: 28, submissionTimeUtc: lateSubmissionTime);

        Assert.False(result.Success);
        Assert.Contains("deadline has passed", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_19_ValidExtensionPermitsLateSubmission_BR11()
    {
        var (context, _, _, _, assignmentService, submissionService, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var deadline = DateTime.UtcNow.AddDays(2);
        var extendedDeadline = DateTime.UtcNow.AddDays(5);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Extension Test Assignment {Guid.NewGuid():N}",
            Deadline = deadline,
            MaxMarks = 20.00m
        }, userId: 2);

        var assignId = assignResult.Assignment!.AssignmentId;

        // Teacher 1 grants extension to Student 1 (StudentId: 1)
        var extResult = await assignmentService.GrantExtensionAsync(new GrantExtensionRequest
        {
            AssignmentId = assignId,
            StudentId = 1,
            ExtendedDeadline = extendedDeadline,
            Reason = "Approved sick leave."
        }, userId: 2);

        Assert.True(extResult.Success);

        // Student 1 submits at Day 3 (past original deadline, but before extended deadline)
        var submissionTime = DateTime.UtcNow.AddDays(3);
        var submitResult = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = "Submitted with medical extension."
        }, userId: 28, submissionTimeUtc: submissionTime);

        Assert.True(submitResult.Success);
        Assert.NotNull(submitResult.Submission);
        Assert.NotNull(submitResult.Submission.ExtensionId);
        Assert.False(submitResult.Submission.IsLate);
    }

    [Fact]
    public async Task Test_20_ExpiredExtensionFailsSubmission_BR11()
    {
        var (context, _, _, _, assignmentService, submissionService, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var deadline = DateTime.UtcNow.AddDays(2);
        var extendedDeadline = DateTime.UtcNow.AddDays(4);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Expired Ext Assignment {Guid.NewGuid():N}",
            Deadline = deadline,
            MaxMarks = 20.00m
        }, userId: 2);

        var assignId = assignResult.Assignment!.AssignmentId;

        // Grant extension to Day 4
        await assignmentService.GrantExtensionAsync(new GrantExtensionRequest
        {
            AssignmentId = assignId,
            StudentId = 1,
            ExtendedDeadline = extendedDeadline,
            Reason = "Official department leave."
        }, userId: 2);

        // Student submits at Day 6 (past extended deadline)
        var submissionTime = DateTime.UtcNow.AddDays(6);
        var submitResult = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = "Extremely late submission."
        }, userId: 28, submissionTimeUtc: submissionTime);

        Assert.False(submitResult.Success);
        Assert.Contains("deadline has passed", submitResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_21_StudentCannotGrantExtensionToSelf_BR11_IDOR()
    {
        var (context, _, _, _, assignmentService, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Self Extension Test {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(2),
            MaxMarks = 20.00m
        }, userId: 2);

        var assignId = assignResult.Assignment!.AssignmentId;

        // Student 1 (UserId: 28) attempts to grant an extension to themselves
        var extResult = await assignmentService.GrantExtensionAsync(new GrantExtensionRequest
        {
            AssignmentId = assignId,
            StudentId = 1,
            ExtendedDeadline = DateTime.UtcNow.AddDays(10),
            Reason = "Self-granted extension."
        }, userId: 28);

        Assert.False(extResult.Success);
        Assert.Contains("Students cannot grant extensions", extResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_22_TeacherCannotGrantExtensionForUnrelatedCourse_IDOR()
    {
        var (context, _, _, _, assignmentService, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 creates assignment on Offering 1
        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Teacher Ext Test {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(2),
            MaxMarks = 20.00m
        }, userId: 2);

        var assignId = assignResult.Assignment!.AssignmentId;

        // Teacher 2 (UserId: 3, teaches Offering 3, not Offering 1) attempts to grant extension
        var extResult = await assignmentService.GrantExtensionAsync(new GrantExtensionRequest
        {
            AssignmentId = assignId,
            StudentId = 1,
            ExtendedDeadline = DateTime.UtcNow.AddDays(5),
            Reason = "Unauthorized extension attempt."
        }, userId: 3);

        Assert.False(extResult.Success);
        Assert.Contains("courses you teach", extResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_23_StudentCannotViewOrModifyAnotherStudentsSubmission_IDOR()
    {
        var (context, _, _, _, assignmentService, submissionService, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Privacy Test Assignment {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(5),
            MaxMarks = 20.00m
        }, userId: 2);

        var assignId = assignResult.Assignment!.AssignmentId;

        // Student 1 (UserId: 6) submits
        await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = "Student 1 confidential code."
        }, userId: 6);

        // Student 2 (UserId: 7) queries their own submission
        var student2Submission = await submissionService.GetStudentSubmissionAsync(assignId, userId: 7);
        Assert.Null(student2Submission); // Should NOT see Student 1's submission

        // Student 2 attempts to call GetAllSubmissionsForAssignmentAsync
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            submissionService.GetAllSubmissionsForAssignmentAsync(assignId, userId: 7));
    }

    [Fact]
    public async Task Test_24_UserCannotAccessAnotherUsersNotifications_AndAuditRecordsCreated()
    {
        var (context, _, _, _, _, _, _, notificationService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Create notification for User 6 (Student 1)
        var notif = await notificationService.CreateNotificationAsync(
            userId: 6,
            title: "Private Notification",
            message: "Student 1 Grade update",
            category: "Assignment");

        // User 7 (Student 2) attempts to mark User 6's notification as read
        var markSuccess = await notificationService.MarkAsReadAsync(notif.NotificationId, userId: 7);
        Assert.False(markSuccess); // User 7 cannot modify User 6's notification!

        // Verify in DB that notification remains unread
        var inDb = await context.Notifications.FindAsync(notif.NotificationId);
        Assert.NotNull(inDb);
        Assert.False(inDb.IsRead);

        // User 6 marks it as read
        var user6MarkSuccess = await notificationService.MarkAsReadAsync(notif.NotificationId, userId: 6);
        Assert.True(user6MarkSuccess);

        var inDbAfter = await context.Notifications.FindAsync(notif.NotificationId);
        Assert.NotNull(inDbAfter);
        Assert.True(inDbAfter.IsRead);

        // Verify Audit Logs exist in database for Course Workspace actions
        var auditLogs = await context.AuditLogs
            .Where(a => a.Category == "Assignment" || a.Category == "Resource" || a.Category == "Notice")
            .ToListAsync();

        Assert.NotEmpty(auditLogs);
    }

    [Fact]
    public async Task Test_25_TeacherUploadsRealResourceFile_AndAuthorizedStudentCanDownload()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 (UserId: 2) uploads a real PDF file to Offering 1
        var fileContent = "%PDF-1.4 sample content for campus sync testing"u8.ToArray();
        using var stream = new MemoryStream(fileContent);
        var formFile = new Microsoft.AspNetCore.Http.FormFile(stream, 0, fileContent.Length, "file", "lecture_notes.pdf")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var resourceTitle = "Real Lecture PDF";
        var createResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = resourceTitle,
            File = formFile
        }, userId: 2);

        Assert.True(createResult.Success);
        Assert.NotNull(createResult.Resource);
        var resId = createResult.Resource!.ResourceId;
        Assert.True(createResult.Resource.FileExists);
        Assert.Contains($"/Resource/Download?id={resId}", createResult.Resource.DownloadUrl);

        // Verify physical file was written to disk
        var physicalPath = resourceService.ResolvePhysicalPath(createResult.Resource.StoragePath);
        Assert.True(File.Exists(physicalPath));

        // Authorized Student (UserId: 28) downloads the resource
        var downloadResult = await resourceService.GetResourceFileForDownloadAsync(resId, userId: 28);
        Assert.True(downloadResult.Success);
        Assert.NotNull(downloadResult.FilePath);
        Assert.True(File.Exists(downloadResult.FilePath));
        Assert.Equal("application/pdf", downloadResult.ContentType);
        Assert.Equal("Real Lecture PDF.pdf", downloadResult.DownloadName);

        // Cleanup resource and ensure physical file is also removed
        var deleteResult = await resourceService.DeleteResourceAsync(resId, userId: 2);
        Assert.True(deleteResult.Success);
        Assert.False(File.Exists(physicalPath));
    }

    [Fact]
    public async Task Test_26_UnauthorizedStudentCannotDownloadResource_IDOR()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 (UserId: 2) uploads a file for Offering 1
        var fileContent = new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00, 0x00, 0x00 };
        using var stream = new MemoryStream(fileContent);
        var formFile = new Microsoft.AspNetCore.Http.FormFile(stream, 0, fileContent.Length, "file", "slides.pptx")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
            ContentType = "application/vnd.openxmlformats-officedocument.presentationml.presentation"
        };

        var createResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = $"Slides Deck {Guid.NewGuid():N}",
            File = formFile
        }, userId: 2);

        Assert.True(createResult.Success);
        var resId = createResult.Resource!.ResourceId;

        try
        {
            // Student 32 (UserId: 59) is NOT enrolled in Offering 1.
            // Attempting to download resource from Offering 1 must throw UnauthorizedAccessException
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                resourceService.GetResourceFileForDownloadAsync(resId, userId: 59));
        }
        finally
        {
            await resourceService.DeleteResourceAsync(resId, userId: 2);
        }
    }

    [Fact]
    public async Task Test_27_InvalidFileExtensionOrOversized_RejectedWithoutOrphanFile()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Disallowed extension (.exe)
        var fileContent = "malicious payload"u8.ToArray();
        using var stream = new MemoryStream(fileContent);
        var formFile = new Microsoft.AspNetCore.Http.FormFile(stream, 0, fileContent.Length, "file", "malware.exe")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
            ContentType = "application/octet-stream"
        };

        var createResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = "Malware Attempt",
            File = formFile
        }, userId: 2);

        Assert.False(createResult.Success);
        Assert.Contains("Unsupported file type", createResult.Message);

        // Oversized file (> 20 MB)
        var bigDummyFile = new Microsoft.AspNetCore.Http.FormFile(Stream.Null, 0, (21 * 1024 * 1024), "file", "large.zip");
        var oversizedResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = "Oversized Archive",
            File = bigDummyFile
        }, userId: 2);

        Assert.False(oversizedResult.Success);
        Assert.Contains("exceeds the 20 MB limit", oversizedResult.Message);
    }

    [Fact]
    public async Task Test_28_StudentSubmissionPersistsContentNotesAndAttachmentPath_VisibleToTeacher()
    {
        var (context, _, _, _, assignmentService, submissionService, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 creates assignment
        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Submission Details Test {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(5),
            MaxMarks = 25.00m
        }, userId: 2);

        Assert.True(assignResult.Success);
        var assignId = assignResult.Assignment!.AssignmentId;

        // Student 1 (SAJIB AHMED, StudentId: 1, UserId: 28) submits solution with notes and attachment link
        var notes = "Here is my complete solution with documentation.";
        var attachment = "https://github.com/student/assignment-1-repo";

        var submitResult = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = notes,
            AttachmentPath = attachment
        }, userId: 28);

        Assert.True(submitResult.Success);
        Assert.NotNull(submitResult.Submission);
        Assert.Equal(notes, submitResult.Submission.ContentNotes);
        Assert.Equal(attachment, submitResult.Submission.AttachmentPath);
        Assert.Equal("Submitted", submitResult.Submission.Status);

        // Teacher 1 reviews all submissions
        var teacherSubmissions = await submissionService.GetAllSubmissionsForAssignmentAsync(assignId, userId: 2);
        Assert.NotEmpty(teacherSubmissions);
        var reviewed = teacherSubmissions.FirstOrDefault(s => s.StudentId == 1);
        Assert.NotNull(reviewed);
        Assert.Equal("SAJIB AHMED", reviewed.StudentName);
        Assert.Equal(notes, reviewed.ContentNotes);
        Assert.Equal(attachment, reviewed.AttachmentPath);
        Assert.Equal("Submitted", reviewed.Status);
    }

    [Fact]
    public async Task Test_29_TeacherCanGetEligibleExtensionStudents_UnrelatedTeacherIsRejected()
    {
        var (context, _, _, _, assignmentService, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Teacher 1 creates assignment on Offering 1
        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Eligible Students Test {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(3),
            MaxMarks = 20.00m
        }, userId: 2);

        Assert.True(assignResult.Success);
        var assignId = assignResult.Assignment!.AssignmentId;

        // Teacher 1 retrieves eligible students
        var eligibleStudents = await assignmentService.GetEligibleExtensionStudentsAsync(assignId, userId: 2);
        Assert.NotEmpty(eligibleStudents);
        // Student 1 (StudentId: 1) is enrolled in Offering 1
        Assert.Contains(eligibleStudents, s => s.StudentId == 1 && s.StudentName == "SAJIB AHMED");

        // Teacher 2 (UserId: 3, not teaching Offering 1) must be rejected with UnauthorizedAccessException
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            assignmentService.GetEligibleExtensionStudentsAsync(assignId, userId: 3));
    }

    [Fact]
    public async Task Test_30_GrantExtensionToSelectedStudent_DoesNotAffectOtherStudents()
    {
        var (context, _, _, _, assignmentService, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var originalDeadline = DateTime.UtcNow.AddDays(2);
        var extendedDeadline = DateTime.UtcNow.AddDays(6);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Selective Extension Test {Guid.NewGuid():N}",
            Deadline = originalDeadline,
            MaxMarks = 20.00m
        }, userId: 2);

        Assert.True(assignResult.Success);
        var assignId = assignResult.Assignment!.AssignmentId;

        // Grant extension to Student 1 (StudentId: 1)
        var grantResult = await assignmentService.GrantExtensionAsync(new GrantExtensionRequest
        {
            AssignmentId = assignId,
            StudentId = 1,
            ExtendedDeadline = extendedDeadline,
            Reason = "Extenuating circumstance approved"
        }, userId: 2);

        Assert.True(grantResult.Success);

        // Fetch eligible list and verify extension status isolation
        var eligibleList = await assignmentService.GetEligibleExtensionStudentsAsync(assignId, userId: 2);
        var student1 = eligibleList.FirstOrDefault(s => s.StudentId == 1);
        Assert.NotNull(student1);
        Assert.True(student1.HasApprovedExtension);
        Assert.Equal(extendedDeadline, student1.ExtendedDeadline);

        // Other students in the offering must NOT have extensions
        var otherStudents = eligibleList.Where(s => s.StudentId != 1).ToList();
        foreach (var other in otherStudents)
        {
            Assert.False(other.HasApprovedExtension);
            Assert.Null(other.ExtendedDeadline);
        }
    }

    [Fact]
    public async Task Test_31_UnenrolledStudentCannotReceiveExtension()
    {
        var (context, _, _, _, assignmentService, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Unenrolled Extension Test {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(2),
            MaxMarks = 20.00m
        }, userId: 2);

        Assert.True(assignResult.Success);
        var assignId = assignResult.Assignment!.AssignmentId;

        // Student 32 (UserId: 59, StudentId: 32) is NOT enrolled in Offering 1
        var student32 = await context.Students.FirstOrDefaultAsync(s => s.UserId == 59);
        Assert.NotNull(student32);

        var grantResult = await assignmentService.GrantExtensionAsync(new GrantExtensionRequest
        {
            AssignmentId = assignId,
            StudentId = student32.StudentId,
            ExtendedDeadline = DateTime.UtcNow.AddDays(5),
            Reason = "Invalid extension attempt"
        }, userId: 2);

        Assert.False(grantResult.Success);
        Assert.Contains("not enrolled", grantResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResourceService_RejectsPathTraversalAndRootedStoragePaths()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var rootedResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = "Traversal Attempt Rooted",
            FileType = "PDF",
            StoragePath = @"C:\Windows\System32\drivers\etc\hosts"
        }, userId: 2);

        Assert.False(rootedResult.Success);
        Assert.Contains("invalid storage path", rootedResult.Message, StringComparison.OrdinalIgnoreCase);

        var traversalResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = "Traversal Attempt DotDot",
            FileType = "PDF",
            StoragePath = "../../appsettings.json"
        }, userId: 2);

        Assert.False(traversalResult.Success);
        Assert.Contains("invalid storage path", traversalResult.Message, StringComparison.OrdinalIgnoreCase);

        Assert.Null(((ResourceService)resourceService).ResolvePhysicalPath(@"C:\Windows\win.ini"));
        Assert.Null(((ResourceService)resourceService).ResolvePhysicalPath("../../appsettings.json"));
    }

    [Fact]
    public async Task NoticeService_NonAdminTeacher_CannotPublishInstitutionWideAllNotice()
    {
        var (context, _, _, noticeService, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var teacherAttempt = await noticeService.CreateNoticeAsync(new CreateNoticeRequest
        {
            Title = "Unauthorized Global Notice",
            Body = "Teachers must not broadcast All-scope notices.",
            AudienceScope = "All"
        }, userId: 2);

        Assert.False(teacherAttempt.Success);
        Assert.Contains("administrator", teacherAttempt.Message, StringComparison.OrdinalIgnoreCase);

        var adminAttempt = await noticeService.CreateNoticeAsync(new CreateNoticeRequest
        {
            Title = "Authorized Admin Notice",
            Body = "Admin can broadcast All-scope notices.",
            AudienceScope = "All"
        }, userId: 1);

        Assert.True(adminAttempt.Success, adminAttempt.Message);
    }

    [Fact]
    public async Task AssignmentSubmission_TeacherCanGrade_UnauthorizedTeacherRejected_AndResubmissionClearsStaleGrade()
    {
        var (context, _, _, _, assignmentService, submissionService, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var assignResult = await assignmentService.CreateAssignmentAsync(new CreateAssignmentRequest
        {
            OfferingId = 1,
            Title = $"Grading Test {Guid.NewGuid():N}",
            Deadline = DateTime.UtcNow.AddDays(3),
            MaxMarks = 25.00m
        }, userId: 2);

        Assert.True(assignResult.Success);
        var assignId = assignResult.Assignment!.AssignmentId;

        var submitResult = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = "Initial submission",
            AttachmentPath = "https://example.com/submission-1"
        }, userId: 28, submissionTimeUtc: DateTime.UtcNow);

        Assert.True(submitResult.Success);
        var submissionId = submitResult.Submission!.SubmissionId;

        // Unrelated teacher (UserId 3) cannot grade Offering 1
        var unauthorizedGrade = await submissionService.GradeSubmissionAsync(new GradeSubmissionRequest
        {
            SubmissionId = submissionId,
            MarksAwarded = 20.0m,
            Feedback = "Unauthorized"
        }, userId: 3);

        Assert.False(unauthorizedGrade.Success);
        Assert.Contains("unauthorized", unauthorizedGrade.Message, StringComparison.OrdinalIgnoreCase);

        // Assigned teacher (UserId 2) grades validly
        var gradeResult = await submissionService.GradeSubmissionAsync(new GradeSubmissionRequest
        {
            SubmissionId = submissionId,
            MarksAwarded = 22.5m,
            Feedback = "Well structured"
        }, userId: 2);

        Assert.True(gradeResult.Success, gradeResult.Message);
        Assert.Equal("Graded", gradeResult.Submission!.Status);
        Assert.Equal(22.5m, gradeResult.Submission.MarksAwarded);
        Assert.Equal("Well structured", gradeResult.Submission.Feedback);

        // Student resubmits before deadline -> stale grade & feedback must be cleared
        var resubmitResult = await submissionService.SubmitAssignmentAsync(new SubmitAssignmentRequest
        {
            AssignmentId = assignId,
            ContentNotes = "Updated submission before deadline",
            AttachmentPath = "https://example.com/submission-2"
        }, userId: 28, submissionTimeUtc: DateTime.UtcNow);

        Assert.True(resubmitResult.Success);
        Assert.Equal("Submitted", resubmitResult.Submission!.Status);
        Assert.Null(resubmitResult.Submission.MarksAwarded);
        Assert.Null(resubmitResult.Submission.Feedback);
    }

    [Fact]
    public async Task NotificationController_MarkAsRead_AcceptsQueryStringNotificationId()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        await EnsureSemesterOneActiveAsync(context);

        var notification = await notificationService.CreateNotificationAsync(
            userId: 28,
            title: "Query MarkAsRead Test",
            message: "Testing student/CR query string binding",
            type: "info",
            category: "Notice");

        var controller = new CampusSync.Web.Controllers.NotificationController(
            notificationService,
            new TestNotificationCurrentUserService(28));

        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        httpContext.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString($"?notificationId={notification.NotificationId}");
        controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = httpContext };

        var actionResult = await controller.MarkAsRead(null, null, CancellationToken.None);
        var json = Assert.IsType<Microsoft.AspNetCore.Mvc.JsonResult>(actionResult);
        Assert.NotNull(json.Value);

        var updated = await context.Notifications.AsNoTracking().FirstAsync(n => n.NotificationId == notification.NotificationId);
        Assert.True(updated.IsRead);
    }

    [Fact]
    public async Task ResourceUpload_SpoofedExecutableOrMimeMismatch_IsRejected()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // 1. Windows PE executable ("MZ") renamed to .pdf
        var exeBytes = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 };
        using var exeStream = new MemoryStream(exeBytes);
        var spoofedPdf = new Microsoft.AspNetCore.Http.FormFile(exeStream, 0, exeBytes.Length, "file", "notes.pdf")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var exeResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = "Spoofed Executable",
            File = spoofedPdf
        }, userId: 2);

        Assert.False(exeResult.Success);
        Assert.Contains("prohibited", exeResult.Message, StringComparison.OrdinalIgnoreCase);

        // 2. Valid PDF header but mismatched ContentType ("text/html")
        var pdfBytes = "%PDF-1.4 valid header"u8.ToArray();
        using var pdfStream = new MemoryStream(pdfBytes);
        var mimeMismatch = new Microsoft.AspNetCore.Http.FormFile(pdfStream, 0, pdfBytes.Length, "file", "lecture.pdf")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
            ContentType = "text/html"
        };

        var mimeResult = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = "MIME Mismatch PDF",
            File = mimeMismatch
        }, userId: 2);

        Assert.False(mimeResult.Success);
        Assert.Contains("MIME", mimeResult.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResourceDelete_DoesNotDeletePhysicalFileStillReferencedByAnotherRecord()
    {
        var (context, _, resourceService, _, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var pdfBytes = "%PDF-1.4 shared storage test"u8.ToArray();
        using var stream = new MemoryStream(pdfBytes);
        var formFile = new Microsoft.AspNetCore.Http.FormFile(stream, 0, pdfBytes.Length, "file", "shared.pdf")
        {
            Headers = new Microsoft.AspNetCore.Http.HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var res1 = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = $"Shared Resource 1 {Guid.NewGuid():N}",
            File = formFile
        }, userId: 2);
        Assert.True(res1.Success, res1.Message);

        var sharedPath = res1.Resource!.StoragePath;
        var physicalPath = resourceService.ResolvePhysicalPath(sharedPath);
        Assert.NotNull(physicalPath);
        Assert.True(File.Exists(physicalPath));

        // Second record referencing the same safe relative storage path
        var res2 = await resourceService.CreateResourceAsync(new CreateResourceRequest
        {
            OfferingId = 1,
            Title = $"Shared Resource 2 {Guid.NewGuid():N}",
            FileType = "PDF",
            StoragePath = sharedPath
        }, userId: 2);
        Assert.True(res2.Success, res2.Message);

        try
        {
            var del1 = await resourceService.DeleteResourceAsync(res1.Resource.ResourceId, userId: 2);
            Assert.True(del1.Success);
            Assert.True(File.Exists(physicalPath));
        }
        finally
        {
            await resourceService.DeleteResourceAsync(res2.Resource!.ResourceId, userId: 2);
        }

        Assert.False(File.Exists(physicalPath));
    }

    [Fact]
    public async Task NoticeCreate_InvalidTitleOrBodyLength_IsRejected()
    {
        var (context, _, _, noticeService, _, _, _, _, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        var shortTitle = await noticeService.CreateNoticeAsync(new CreateNoticeRequest
        {
            Title = "Hi",
            Body = "Valid notice body content.",
            AudienceScope = "All"
        }, userId: 1);
        Assert.False(shortTitle.Success);

        var shortBody = await noticeService.CreateNoticeAsync(new CreateNoticeRequest
        {
            Title = "Valid Notice Title",
            Body = "No",
            AudienceScope = "All"
        }, userId: 1);
        Assert.False(shortBody.Success);
    }

    private sealed class TestNotificationCurrentUserService : ICurrentUserService
    {
        private readonly int _userId;
        public TestNotificationCurrentUserService(int userId) => _userId = userId;
        public int? UserId => _userId;
        public string? Email => "2302002@student.pstu.ac.bd";
        public string? FullName => "SAJIB AHMED";
        public string? Role => "Student";
        public IReadOnlyList<string> Roles => new[] { "Student" };
        public bool IsAuthenticated => true;
        public bool IsInRole(string role) => string.Equals(role, "Student", StringComparison.OrdinalIgnoreCase);
        public Task<int?> GetTeacherIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(null);
        public Task<int?> GetStudentIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(1);
        public Task<int?> GetCrSectionIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(null);
        public Task<int?> GetClassRepresentativeSectionIdAsync(CancellationToken ct = default) => Task.FromResult<int?>(null);
    }
}
