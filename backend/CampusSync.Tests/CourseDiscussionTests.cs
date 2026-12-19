using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using CampusSync.Web.Data;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class CourseDiscussionTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;

    public CourseDiscussionTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private (
        CampusSyncDbContext Context,
        ICourseAccessService CourseAccessService,
        IDiscussionService DiscussionService,
        IAuditService AuditService) CreateServices()
    {
        var scope = _factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        return (
            sp.GetRequiredService<CampusSyncDbContext>(),
            sp.GetRequiredService<ICourseAccessService>(),
            sp.GetRequiredService<IDiscussionService>(),
            sp.GetRequiredService<IAuditService>()
        );
    }

    private async Task EnsureSemesterOneActiveAsync(CampusSyncDbContext context)
    {
        await context.Database.ExecuteSqlRawAsync("UPDATE Semesters SET IsActive = CASE WHEN SemesterId = 1 THEN 1 ELSE 0 END;");
    }

    [Fact]
    public async Task Test_01_EnrolledStudentCanCreateDiscussionThreadAndRetrieveIt()
    {
        var (context, _, discussionService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 1 (SAJIB AHMED, UserId: 28) enrolled in Offering 1 (CCE 221 Sec A)
        var uniqueTitle = $"ER Diagram Question {Guid.NewGuid():N}";
        var uniqueContent = "How should we model many-to-many relationship cardinality?";

        var createdThread = await discussionService.CreateThreadAsync(new CreateDiscussionThreadRequest
        {
            OfferingId = 1,
            Title = uniqueTitle,
            Content = uniqueContent
        }, userId: 28);

        Assert.NotNull(createdThread);
        Assert.True(createdThread.DiscussionId > 0);
        Assert.Equal(uniqueTitle, createdThread.Title);
        Assert.Equal(uniqueContent, createdThread.Content);
        Assert.Equal(28, createdThread.AuthorUserId);
        Assert.False(createdThread.IsHidden);

        // Retrieve discussions for Offering 1 as student
        var discussions = await discussionService.GetOfferingDiscussionsAsync(1, userId: 28);
        var foundThread = discussions.FirstOrDefault(d => d.DiscussionId == createdThread.DiscussionId);

        Assert.NotNull(foundThread);
        Assert.Equal(uniqueTitle, foundThread.Title);
        Assert.Equal(uniqueContent, foundThread.Content);
        Assert.False(foundThread.CanModerate);
    }

    [Fact]
    public async Task Test_02_NonEnrolledStudentCannotAccessOrPostDiscussion_IDOR()
    {
        var (context, _, discussionService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 32 (SHAKHAR MONDOL, UserId: 59, Sec B) is NOT enrolled in Offering 1 (Sec A)
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            discussionService.GetOfferingDiscussionsAsync(1, userId: 59));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            discussionService.CreateThreadAsync(new CreateDiscussionThreadRequest
            {
                OfferingId = 1,
                Title = "Illegal Cross-Section Post",
                Content = "Should be rejected by authorization"
            }, userId: 59));
    }

    [Fact]
    public async Task Test_03_AssignedTeacherCanReplyToThread()
    {
        var (context, _, discussionService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student 1 (UserId: 28) creates a thread
        var thread = await discussionService.CreateThreadAsync(new CreateDiscussionThreadRequest
        {
            OfferingId = 1,
            Title = $"Query about Normalization {Guid.NewGuid():N}",
            Content = "When do we prefer BCNF over 3NF?"
        }, userId: 28);

        // Primary Teacher of Offering 1 (Golam Md. Muradul Bashir, UserId: 2) posts reply
        var replyContent = "BCNF eliminates all anomalies from functional dependencies.";
        var reply = await discussionService.CreateReplyAsync(new CreateDiscussionReplyRequest
        {
            OfferingId = 1,
            ParentDiscussionId = thread.DiscussionId,
            Content = replyContent
        }, userId: 2);

        Assert.NotNull(reply);
        Assert.Equal(thread.DiscussionId, reply.ParentDiscussionId);
        Assert.Equal(2, reply.AuthorUserId);
        Assert.Equal(replyContent, reply.Content);

        // Student reloads discussions and sees the teacher's reply under the thread
        var studentDiscussions = await discussionService.GetOfferingDiscussionsAsync(1, userId: 28);
        var threadWithReplies = studentDiscussions.FirstOrDefault(d => d.DiscussionId == thread.DiscussionId);

        Assert.NotNull(threadWithReplies);
        Assert.NotEmpty(threadWithReplies.Replies);
        Assert.Contains(threadWithReplies.Replies, r => r.DiscussionId == reply.DiscussionId && r.Content == replyContent);
    }

    [Fact]
    public async Task Test_04_NestedReplyToReplyIsRejected()
    {
        var (context, _, discussionService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Thread by student
        var thread = await discussionService.CreateThreadAsync(new CreateDiscussionThreadRequest
        {
            OfferingId = 1,
            Title = $"Thread for nested test {Guid.NewGuid():N}",
            Content = "Thread content"
        }, userId: 28);

        // Reply 1
        var reply1 = await discussionService.CreateReplyAsync(new CreateDiscussionReplyRequest
        {
            OfferingId = 1,
            ParentDiscussionId = thread.DiscussionId,
            Content = "First-level reply"
        }, userId: 2);

        // Attempt to reply to reply1 (nested)
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            discussionService.CreateReplyAsync(new CreateDiscussionReplyRequest
            {
                OfferingId = 1,
                ParentDiscussionId = reply1.DiscussionId,
                Content = "Invalid nested reply"
            }, userId: 28));

        Assert.Contains("nested", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_05_CrossCourseReplyIsRejected()
    {
        var (context, _, discussionService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Create thread in Offering 1
        var threadInOffering1 = await discussionService.CreateThreadAsync(new CreateDiscussionThreadRequest
        {
            OfferingId = 1,
            Title = $"Thread in Offering 1 {Guid.NewGuid():N}",
            Content = "Course offering 1 content"
        }, userId: 28);

        // Attempt to reply referencing Offering 2 with threadInOffering1 parent
        var ex = await Assert.ThrowsAsync<ArgumentException>(() =>
            discussionService.CreateReplyAsync(new CreateDiscussionReplyRequest
            {
                OfferingId = 2,
                ParentDiscussionId = threadInOffering1.DiscussionId,
                Content = "Mismatched offering reply"
            }, userId: 28));

        Assert.Contains("does not belong", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Test_06_TeacherCanHideAndRestorePost_StudentCannotModerate()
    {
        var (context, _, discussionService, _) = CreateServices();
        await EnsureSemesterOneActiveAsync(context);

        // Student creates thread
        var thread = await discussionService.CreateThreadAsync(new CreateDiscussionThreadRequest
        {
            OfferingId = 1,
            Title = $"Spam test thread {Guid.NewGuid():N}",
            Content = "Inappropriate text to moderate"
        }, userId: 28);

        // Student (UserId: 28) attempts to hide thread -> 403 Forbidden
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            discussionService.HidePostAsync(thread.DiscussionId, "Spam", userId: 28));

        // Teacher (UserId: 2) hides thread
        var hiddenThread = await discussionService.HidePostAsync(thread.DiscussionId, "Violates code of conduct", userId: 2);
        Assert.True(hiddenThread.IsHidden);
        Assert.Equal("Violates code of conduct", hiddenThread.HiddenReason);

        // When student retrieves discussions, hidden post content is masked
        var studentDiscussions = await discussionService.GetOfferingDiscussionsAsync(1, userId: 28);
        var maskedThread = studentDiscussions.FirstOrDefault(d => d.DiscussionId == thread.DiscussionId);
        Assert.NotNull(maskedThread);
        Assert.True(maskedThread.IsHidden);
        Assert.Contains("hidden by a moderator", maskedThread.Content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Inappropriate text to moderate", maskedThread.Content);
        Assert.Null(maskedThread.HiddenReason); // reason not exposed to student

        // When teacher retrieves discussions, original content and reason are visible
        var teacherDiscussions = await discussionService.GetOfferingDiscussionsAsync(1, userId: 2);
        var visibleThread = teacherDiscussions.FirstOrDefault(d => d.DiscussionId == thread.DiscussionId);
        Assert.NotNull(visibleThread);
        Assert.True(visibleThread.IsHidden);
        Assert.Equal("Inappropriate text to moderate", visibleThread.Content);
        Assert.Equal("Violates code of conduct", visibleThread.HiddenReason);
        Assert.True(visibleThread.CanModerate);

        // Teacher restores thread
        var restored = await discussionService.RestorePostAsync(thread.DiscussionId, userId: 2);
        Assert.False(restored.IsHidden);

        // Student sees restored original content
        var studentDiscussionsAfterRestore = await discussionService.GetOfferingDiscussionsAsync(1, userId: 28);
        var unmaskedThread = studentDiscussionsAfterRestore.FirstOrDefault(d => d.DiscussionId == thread.DiscussionId);
        Assert.NotNull(unmaskedThread);
        Assert.False(unmaskedThread.IsHidden);
        Assert.Equal("Inappropriate text to moderate", unmaskedThread.Content);
    }

    [Fact]
    public async Task CreateReply_ToHiddenThread_IsRejected()
    {
        using var scope = _factory.Services.CreateScope();
        var discussionService = scope.ServiceProvider.GetRequiredService<IDiscussionService>();

        var thread = await discussionService.CreateThreadAsync(new CreateDiscussionThreadRequest
        {
            OfferingId = 1,
            Title = "Hidden Reply Guard Test",
            Content = "Thread to be hidden"
        }, userId: 28);

        await discussionService.HidePostAsync(thread.DiscussionId, "Moderated", userId: 2);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            discussionService.CreateReplyAsync(new CreateDiscussionReplyRequest
            {
                OfferingId = 1,
                ParentDiscussionId = thread.DiscussionId,
                Content = "Reply to hidden thread"
            }, userId: 28));
    }
}
