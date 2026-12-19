using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class DiscussionService : IDiscussionService
{
    private const string HiddenPlaceholder = "[This post has been hidden by a moderator]";

    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;

    public DiscussionService(
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _auditService = auditService;
        _userManager = userManager;
    }

    public async Task<List<CourseDiscussionDto>> GetOfferingDiscussionsAsync(int offeringId, int userId, CancellationToken ct = default)
    {
        var hasAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, offeringId, ct);
        if (!hasAccess)
        {
            throw new UnauthorizedAccessException("You do not have access to discussions for this course offering.");
        }

        var canModerate = await _courseAccessService.CanUserManageOfferingAsync(userId, offeringId, ct);

        var posts = await _dbContext.CourseDiscussions
            .AsNoTracking()
            .Include(d => d.AuthorUser)
            .Where(d => d.OfferingId == offeringId)
            .OrderBy(d => d.CreatedAt)
            .ToListAsync(ct);

        var topLevelPosts = posts.Where(d => d.ParentDiscussionId == null).OrderByDescending(d => d.CreatedAt).ToList();
        var repliesGrouped = posts.Where(d => d.ParentDiscussionId != null)
            .GroupBy(d => d.ParentDiscussionId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(r => r.CreatedAt).ToList());

        var result = new List<CourseDiscussionDto>();
        foreach (var post in topLevelPosts)
        {
            var dto = MapToDto(post, canModerate);
            if (repliesGrouped.TryGetValue(post.DiscussionId, out var replies))
            {
                dto.Replies = replies.Select(r => MapToDto(r, canModerate)).ToList();
            }
            result.Add(dto);
        }

        return result;
    }

    public async Task<CourseDiscussionDto> CreateThreadAsync(CreateDiscussionThreadRequest request, int userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length < 3)
        {
            throw new ArgumentException("Discussion title must be at least 3 characters long.");
        }

        if (string.IsNullOrWhiteSpace(request.Content) || request.Content.Trim().Length < 2)
        {
            throw new ArgumentException("Discussion content cannot be empty.");
        }

        var hasAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, request.OfferingId, ct);
        if (!hasAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to participate in discussions for this course offering.");
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("Active user account required.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var authorRole = roles.FirstOrDefault() ?? "Student";

        var thread = new CourseDiscussion
        {
            OfferingId = request.OfferingId,
            ParentDiscussionId = null,
            AuthorUserId = userId,
            AuthorRole = authorRole,
            Title = request.Title.Trim(),
            Content = request.Content.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsHidden = false
        };

        _dbContext.CourseDiscussions.Add(thread);
        await _dbContext.SaveChangesAsync(ct);

        thread.AuthorUser = user;
        var canModerate = await _courseAccessService.CanUserManageOfferingAsync(userId, request.OfferingId, ct);

        await _auditService.LogEventAsync(
            userId,
            user.FullName,
            authorRole,
            "CreateDiscussionThread",
            "Resource",
            "CourseDiscussion",
            thread.DiscussionId.ToString(),
            $"Offering {request.OfferingId}",
            $"Created discussion thread: {thread.Title}",
            ct);

        return MapToDto(thread, canModerate);
    }

    public async Task<CourseDiscussionDto> CreateReplyAsync(CreateDiscussionReplyRequest request, int userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Content) || request.Content.Trim().Length < 1)
        {
            throw new ArgumentException("Reply content cannot be empty.");
        }

        var hasAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, request.OfferingId, ct);
        if (!hasAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to participate in discussions for this course offering.");
        }

        var parent = await _dbContext.CourseDiscussions
            .FirstOrDefaultAsync(d => d.DiscussionId == request.ParentDiscussionId, ct);

        if (parent == null)
        {
            throw new KeyNotFoundException("Discussion thread not found.");
        }

        if (parent.OfferingId != request.OfferingId)
        {
            throw new ArgumentException("Parent discussion does not belong to the specified course offering.");
        }

        if (parent.ParentDiscussionId != null)
        {
            throw new ArgumentException("Nested replies to replies are not supported. Please reply to the top-level thread.");
        }

        if (parent.IsHidden)
        {
            throw new ArgumentException("Cannot reply to a hidden discussion thread.");
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("Active user account required.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var authorRole = roles.FirstOrDefault() ?? "Student";

        var reply = new CourseDiscussion
        {
            OfferingId = request.OfferingId,
            ParentDiscussionId = parent.DiscussionId,
            AuthorUserId = userId,
            AuthorRole = authorRole,
            Title = null,
            Content = request.Content.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsHidden = false
        };

        _dbContext.CourseDiscussions.Add(reply);
        await _dbContext.SaveChangesAsync(ct);

        reply.AuthorUser = user;
        var canModerate = await _courseAccessService.CanUserManageOfferingAsync(userId, request.OfferingId, ct);

        await _auditService.LogEventAsync(
            userId,
            user.FullName,
            authorRole,
            "CreateDiscussionReply",
            "Resource",
            "CourseDiscussion",
            reply.DiscussionId.ToString(),
            $"Offering {request.OfferingId}",
            $"Created reply to thread {parent.DiscussionId}",
            ct);

        return MapToDto(reply, canModerate);
    }

    public async Task<CourseDiscussionDto> HidePostAsync(int discussionId, string? reason, int userId, CancellationToken ct = default)
    {
        var post = await _dbContext.CourseDiscussions
            .Include(d => d.AuthorUser)
            .FirstOrDefaultAsync(d => d.DiscussionId == discussionId, ct);

        if (post == null)
        {
            throw new KeyNotFoundException("Discussion post not found.");
        }

        var canModerate = await _courseAccessService.CanUserManageOfferingAsync(userId, post.OfferingId, ct);
        if (!canModerate)
        {
            throw new UnauthorizedAccessException("Only course teachers and administrators can moderate discussion posts.");
        }

        var moderator = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var modRoles = moderator != null ? await _userManager.GetRolesAsync(moderator) : new List<string>();

        post.IsHidden = true;
        post.HiddenByUserId = userId;
        post.HiddenReason = string.IsNullOrWhiteSpace(reason) ? "Inappropriate or off-topic content" : reason.Trim();
        post.HiddenAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            userId,
            moderator?.FullName ?? "Moderator",
            modRoles.FirstOrDefault() ?? "Teacher",
            "HideDiscussionPost",
            "Resource",
            "CourseDiscussion",
            post.DiscussionId.ToString(),
            $"Offering {post.OfferingId}",
            $"Post hidden: {post.HiddenReason}",
            ct);

        return MapToDto(post, canModerate);
    }

    public async Task<CourseDiscussionDto> RestorePostAsync(int discussionId, int userId, CancellationToken ct = default)
    {
        var post = await _dbContext.CourseDiscussions
            .Include(d => d.AuthorUser)
            .FirstOrDefaultAsync(d => d.DiscussionId == discussionId, ct);

        if (post == null)
        {
            throw new KeyNotFoundException("Discussion post not found.");
        }

        var canModerate = await _courseAccessService.CanUserManageOfferingAsync(userId, post.OfferingId, ct);
        if (!canModerate)
        {
            throw new UnauthorizedAccessException("Only course teachers and administrators can moderate discussion posts.");
        }

        var moderator = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var modRoles = moderator != null ? await _userManager.GetRolesAsync(moderator) : new List<string>();

        post.IsHidden = false;
        post.HiddenByUserId = null;
        post.HiddenReason = null;
        post.HiddenAt = null;

        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            userId,
            moderator?.FullName ?? "Moderator",
            modRoles.FirstOrDefault() ?? "Teacher",
            "RestoreDiscussionPost",
            "Resource",
            "CourseDiscussion",
            post.DiscussionId.ToString(),
            $"Offering {post.OfferingId}",
            "Post restored by moderator",
            ct);

        return MapToDto(post, canModerate);
    }

    private static CourseDiscussionDto MapToDto(CourseDiscussion entity, bool canModerate)
    {
        var content = entity.IsHidden && !canModerate ? HiddenPlaceholder : entity.Content;
        var title = entity.IsHidden && !canModerate ? "[Hidden Discussion]" : entity.Title;

        return new CourseDiscussionDto
        {
            DiscussionId = entity.DiscussionId,
            OfferingId = entity.OfferingId,
            ParentDiscussionId = entity.ParentDiscussionId,
            Title = title,
            Content = content,
            AuthorUserId = entity.AuthorUserId,
            AuthorName = entity.AuthorUser != null ? entity.AuthorUser.FullName : "User",
            AuthorRole = entity.AuthorRole,
            CreatedAt = entity.CreatedAt,
            IsHidden = entity.IsHidden,
            HiddenReason = canModerate ? entity.HiddenReason : null,
            HiddenAt = canModerate ? entity.HiddenAt : null,
            CanModerate = canModerate,
            Replies = new List<CourseDiscussionDto>()
        };
    }
}
