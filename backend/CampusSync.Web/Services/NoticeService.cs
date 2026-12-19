using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class NoticeService : INoticeService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<NoticeService> _logger;

    public NoticeService(
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        INotificationService notificationService,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        ILogger<NoticeService> logger)
    {
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _notificationService = notificationService;
        _auditService = auditService;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<List<NoticeDto>> GetVisibleNoticesAsync(int userId, string? scopeFilter = null, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive) return new List<NoticeDto>();

        var roles = await _userManager.GetRolesAsync(user);
        var isAdmin = roles.Contains("Administrator");
        var isTeacher = roles.Contains("Teacher");
        var isCR = roles.Contains("ClassRepresentative");

        var query = _dbContext.Notices
            .Include(n => n.Department)
            .Include(n => n.Semester)
            .Include(n => n.Section)
            .Include(n => n.AuthorUser)
            .Where(n => n.IsActive);

        if (!isAdmin)
        {
            if (isTeacher)
            {
                var teacher = await _dbContext.Teachers
                    .Include(t => t.PrimaryOfferings)
                    .FirstOrDefaultAsync(t => t.UserId == userId, ct);

                var teacherDeptId = teacher?.DepartmentId ?? 0;
                var teacherSectionIds = teacher?.PrimaryOfferings
                    .Select(po => po.SectionId)
                    .Distinct()
                    .ToList() ?? new List<int>();

                query = query.Where(n =>
                    n.AudienceScope == "All" ||
                    (n.AudienceScope == "Department" && n.DepartmentId == teacherDeptId) ||
                    (n.AudienceScope == "Section" && n.SectionId.HasValue && teacherSectionIds.Contains(n.SectionId.Value)) ||
                    n.AuthorUserId == userId);
            }
            else
            {
                // Student or CR
                var student = await _dbContext.Students
                    .FirstOrDefaultAsync(s => s.UserId == userId, ct);

                var studentDeptId = student?.DepartmentId ?? 0;
                var studentSemId = student?.SemesterId ?? 0;
                var studentSecId = student?.SectionId ?? 0;

                // Also check if CR represents a section
                int? crSecId = null;
                if (isCR)
                {
                    crSecId = await _courseAccessService.GetCrRepresentedSectionIdAsync(userId, ct);
                }

                query = query.Where(n =>
                    n.AudienceScope == "All" ||
                    (n.AudienceScope == "Department" && n.DepartmentId == studentDeptId) ||
                    (n.AudienceScope == "Semester" && n.SemesterId == studentSemId) ||
                    (n.AudienceScope == "Section" && n.SectionId.HasValue && (n.SectionId.Value == studentSecId || (crSecId.HasValue && n.SectionId.Value == crSecId.Value))) ||
                    n.AuthorUserId == userId);
            }
        }

        if (!string.IsNullOrWhiteSpace(scopeFilter))
        {
            query = query.Where(n => n.AudienceScope == scopeFilter.Trim());
        }

        var notices = await query
            .OrderByDescending(n => n.PublishedAt)
            .ToListAsync(ct);

        return notices.Select(n => new NoticeDto
        {
            NoticeId = n.NoticeId,
            Title = n.Title,
            Body = n.Body,
            AudienceScope = n.AudienceScope,
            DepartmentId = n.DepartmentId,
            DepartmentName = n.Department?.Name,
            SemesterId = n.SemesterId,
            SemesterBatch = n.Semester?.Batch,
            SectionId = n.SectionId,
            SectionName = n.Section?.SectionName,
            AuthorUserId = n.AuthorUserId,
            AuthorName = n.AuthorUser?.FullName ?? "Staff",
            AuthorRole = n.AuthorRole,
            PublishedAt = n.PublishedAt,
            IsActive = n.IsActive,
            CanEditOrDelete = isAdmin || n.AuthorUserId == userId
        }).ToList();
    }

    public async Task<NoticeDto?> GetNoticeByIdAsync(int noticeId, int userId, CancellationToken ct = default)
    {
        var visible = await GetVisibleNoticesAsync(userId, null, ct);
        return visible.FirstOrDefault(n => n.NoticeId == noticeId);
    }

    public async Task<(bool Success, string Message, NoticeDto? Notice)> CreateNoticeAsync(CreateNoticeRequest request, int userId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive)
        {
            return (false, "User account is invalid or inactive.", null);
        }

        var roles = await _userManager.GetRolesAsync(user);
        var isAdmin = roles.Contains("Administrator");
        var isTeacher = roles.Contains("Teacher");
        var isCR = roles.Contains("ClassRepresentative");

        if (!isAdmin && !isTeacher && !isCR)
        {
            return (false, "You do not have permission to publish notices.", null);
        }

        var trimmedTitle = (request.Title ?? string.Empty).Trim();
        var trimmedBody = (request.Body ?? string.Empty).Trim();
        if (trimmedTitle.Length < 3 || trimmedTitle.Length > 200)
        {
            return (false, "Notice title must be between 3 and 200 characters.", null);
        }
        if (trimmedBody.Length < 5 || trimmedBody.Length > 4000)
        {
            return (false, "Notice body must be between 5 and 4000 characters.", null);
        }

        var authorRole = isAdmin ? "admin" : (isTeacher ? "teacher" : "cr");
        var scope = string.IsNullOrWhiteSpace(request.AudienceScope) ? "Section" : request.AudienceScope.Trim();

        var supportedScopes = new[] { "All", "Department", "Semester", "Section" };
        if (!supportedScopes.Contains(scope, StringComparer.OrdinalIgnoreCase))
        {
            return (false, $"Unsupported audience scope '{scope}'. Allowed scopes are: All, Department, Semester, Section.", null);
        }

        // Canonical scope casing
        scope = supportedScopes.First(s => s.Equals(scope, StringComparison.OrdinalIgnoreCase));

        // BR-08: Class Representative notice publishing restrictions
        if (isCR && !isAdmin && !isTeacher)
        {
            if (scope != "Section")
            {
                return (false, "Class Representatives can only publish notices with Section scope.", null);
            }

            var crSectionId = await _courseAccessService.GetCrRepresentedSectionIdAsync(userId, ct);
            if (!crSectionId.HasValue)
            {
                return (false, "You do not represent any active section.", null);
            }

            if (!request.SectionId.HasValue)
            {
                request.SectionId = crSectionId.Value;
            }
            else if (request.SectionId.Value != crSectionId.Value)
            {
                return (false, "You can only publish notices for the section you represent.", null);
            }
        }

        // Validate target presence and existence in DB based on scope
        if (scope == "Department")
        {
            if (!request.DepartmentId.HasValue || request.DepartmentId.Value <= 0)
            {
                return (false, "Department target is required for Department-scoped notices.", null);
            }
            var deptExists = await _dbContext.Departments.AnyAsync(d => d.DepartmentId == request.DepartmentId.Value && d.IsActive, ct);
            if (!deptExists)
            {
                return (false, "Specified department does not exist or is inactive.", null);
            }
            request.SemesterId = null;
            request.SectionId = null;
        }
        else if (scope == "Semester")
        {
            if (!request.SemesterId.HasValue || request.SemesterId.Value <= 0)
            {
                return (false, "Semester target is required for Semester-scoped notices.", null);
            }
            var semExists = await _dbContext.Semesters.AnyAsync(s => s.SemesterId == request.SemesterId.Value && s.IsActive, ct);
            if (!semExists)
            {
                return (false, "Specified semester does not exist or is inactive.", null);
            }
            request.DepartmentId = null;
            request.SectionId = null;
        }
        else if (scope == "Section")
        {
            if (!request.SectionId.HasValue || request.SectionId.Value <= 0)
            {
                return (false, "Section target is required for Section-scoped notices.", null);
            }
            var secExists = await _dbContext.Sections.AnyAsync(s => s.SectionId == request.SectionId.Value && s.IsActive, ct);
            if (!secExists)
            {
                return (false, "Specified section does not exist or is inactive.", null);
            }
            request.DepartmentId = null;
            request.SemesterId = null;
        }
        else if (scope == "All")
        {
            request.DepartmentId = null;
            request.SemesterId = null;
            request.SectionId = null;
        }

        // Validate teacher scope
        if (isTeacher && !isAdmin)
        {
            var teacher = await _dbContext.Teachers
                .Include(t => t.PrimaryOfferings)
                .FirstOrDefaultAsync(t => t.UserId == userId, ct);

            if (teacher == null)
            {
                return (false, "Teacher profile not found for this account.", null);
            }

            if (scope == "All")
            {
                return (false, "Only administrators can publish institution-wide notices.", null);
            }

            if (scope == "Section")
            {
                if (!request.SectionId.HasValue)
                {
                    return (false, "Section ID is required for Section-scoped notices.", null);
                }

                var teachesSection = teacher.PrimaryOfferings.Any(po => po.IsActive && po.SectionId == request.SectionId.Value);
                if (!teachesSection)
                {
                    return (false, "You can only publish notices for sections you are assigned to teach.", null);
                }
            }
            else if (scope == "Semester")
            {
                if (!request.SemesterId.HasValue)
                {
                    return (false, "Semester ID is required for Semester-scoped notices.", null);
                }

                var teachesSemester = teacher.PrimaryOfferings.Any(po => po.IsActive && po.SemesterId == request.SemesterId.Value);
                if (!teachesSemester)
                {
                    return (false, "You can only publish notices for semesters you are assigned to teach.", null);
                }
            }
            else if (scope == "Department")
            {
                if (!request.DepartmentId.HasValue || request.DepartmentId.Value != teacher.DepartmentId)
                {
                    return (false, "You can only publish department notices for your own assigned department.", null);
                }
            }
        }

        var notice = new Notice
        {
            Title = trimmedTitle,
            Body = trimmedBody,
            AudienceScope = scope,
            DepartmentId = request.DepartmentId,
            SemesterId = request.SemesterId,
            SectionId = request.SectionId,
            AuthorUserId = userId,
            AuthorRole = authorRole,
            PublishedAt = DateTime.UtcNow,
            IsActive = true
        };

        _dbContext.Notices.Add(notice);
        await _dbContext.SaveChangesAsync(ct);

        // Audit Log
        var actorName = user.FullName ?? "User";
        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: actorName,
            actorRole: authorRole,
            action: "NoticeCreated",
            category: "Notice",
            entityType: "Notice",
            entityId: notice.NoticeId.ToString(),
            target: $"{notice.AudienceScope}: Sec={notice.SectionId}, Dept={notice.DepartmentId}",
            details: $"Published notice '{notice.Title}'.",
            ct: ct);

        // Notify target students
        var recipientUserIds = new List<int>();
        if (notice.AudienceScope == "Section" && notice.SectionId.HasValue)
        {
            recipientUserIds = await _dbContext.Students
                .Where(s => s.SectionId == notice.SectionId.Value && s.User.IsActive && s.UserId != userId)
                .Select(s => s.UserId)
                .Distinct()
                .ToListAsync(ct);
        }
        else if (notice.AudienceScope == "Semester" && notice.SemesterId.HasValue)
        {
            recipientUserIds = await _dbContext.Students
                .Where(s => s.SemesterId == notice.SemesterId.Value && s.User.IsActive && s.UserId != userId)
                .Select(s => s.UserId)
                .Distinct()
                .ToListAsync(ct);
        }
        else if (notice.AudienceScope == "Department" && notice.DepartmentId.HasValue)
        {
            recipientUserIds = await _dbContext.Students
                .Where(s => s.DepartmentId == notice.DepartmentId.Value && s.User.IsActive && s.UserId != userId)
                .Select(s => s.UserId)
                .Distinct()
                .ToListAsync(ct);
        }
        else if (notice.AudienceScope == "All")
        {
            recipientUserIds = await _dbContext.Users
                .Where(u => u.IsActive && u.Id != userId)
                .Select(u => u.Id)
                .Distinct()
                .ToListAsync(ct);
        }

        if (recipientUserIds.Any())
        {
            await _notificationService.CreateBulkNotificationsAsync(
                userIds: recipientUserIds,
                title: $"Notice: {notice.Title}",
                message: $"{actorName} ({authorRole.ToUpperInvariant()}) posted a new notice: {notice.Title}",
                type: "info",
                category: "Notice",
                relatedEntityType: "Notice",
                relatedEntityId: notice.NoticeId.ToString(),
                ct: ct);
        }

        var dto = new NoticeDto
        {
            NoticeId = notice.NoticeId,
            Title = notice.Title,
            Body = notice.Body,
            AudienceScope = notice.AudienceScope,
            DepartmentId = notice.DepartmentId,
            SemesterId = notice.SemesterId,
            SectionId = notice.SectionId,
            AuthorUserId = notice.AuthorUserId,
            AuthorName = actorName,
            AuthorRole = notice.AuthorRole,
            PublishedAt = notice.PublishedAt,
            IsActive = notice.IsActive,
            CanEditOrDelete = true
        };

        return (true, "Notice published successfully.", dto);
    }

    public async Task<(bool Success, string Message)> DeactivateNoticeAsync(int noticeId, int userId, CancellationToken ct = default)
    {
        var notice = await _dbContext.Notices.FindAsync(new object[] { noticeId }, ct);
        if (notice == null) return (false, "Notice not found.");

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
        var isAdmin = roles.Contains("Administrator");

        if (!isAdmin && notice.AuthorUserId != userId)
        {
            return (false, "Unauthorized: Only the author or an administrator can deactivate this notice.");
        }

        notice.IsActive = false;
        await _dbContext.SaveChangesAsync(ct);

        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: user?.FullName ?? "User",
            actorRole: roles.FirstOrDefault() ?? "User",
            action: "NoticeDeactivated",
            category: "Notice",
            entityType: "Notice",
            entityId: noticeId.ToString(),
            target: notice.Title,
            details: $"Deactivated notice '{notice.Title}'.",
            ct: ct);

        return (true, "Notice deactivated successfully.");
    }
}
