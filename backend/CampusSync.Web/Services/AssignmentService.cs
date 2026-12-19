using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class AssignmentService : IAssignmentService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AssignmentService> _logger;

    public AssignmentService(
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        INotificationService notificationService,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        ILogger<AssignmentService> logger)
    {
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _notificationService = notificationService;
        _auditService = auditService;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<List<AssignmentDto>> GetOfferingAssignmentsAsync(int offeringId, int userId, CancellationToken ct = default)
    {
        var canAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, offeringId, ct);
        if (!canAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to view assignments for this course offering.");
        }

        var student = await _dbContext.Students.FirstOrDefaultAsync(s => s.UserId == userId, ct);
        var studentId = student?.StudentId;

        var assignments = await _dbContext.Assignments
            .Include(a => a.CourseOffering)
                .ThenInclude(co => co.Course)
            .Include(a => a.Teacher)
                .ThenInclude(t => t.User)
            .Include(a => a.Extensions)
            .Include(a => a.Submissions)
            .Where(a => a.OfferingId == offeringId)
            .OrderByDescending(a => a.Deadline)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;

        return assignments.Select(a =>
        {
            var userExtension = studentId.HasValue
                ? a.Extensions.FirstOrDefault(e => e.StudentId == studentId.Value)
                : null;

            var userSubmission = studentId.HasValue
                ? a.Submissions.FirstOrDefault(s => s.StudentId == studentId.Value)
                : null;

            var effectiveDeadline = userExtension?.ExtendedDeadline ?? a.Deadline;
            var isPastDeadline = now > effectiveDeadline;

            return new AssignmentDto
            {
                AssignmentId = a.AssignmentId,
                OfferingId = a.OfferingId,
                CourseCode = a.CourseOffering?.Course?.CourseCode ?? string.Empty,
                CourseTitle = a.CourseOffering?.Course?.CourseTitle ?? string.Empty,
                TeacherId = a.TeacherId,
                TeacherName = a.Teacher?.User?.FullName ?? "Instructor",
                Title = a.Title,
                Description = a.Description,
                Deadline = a.Deadline,
                MaxMarks = a.MaxMarks,
                CreatedAt = a.CreatedAt,
                IsPastDeadline = isPastDeadline,
                HasApprovedExtension = userExtension != null,
                EffectiveDeadline = effectiveDeadline,
                ExtensionReason = userExtension?.Reason,
                HasSubmitted = userSubmission != null,
                SubmissionStatus = userSubmission?.Status,
                MarksAwarded = userSubmission?.MarksAwarded,
                SubmissionsCount = a.Submissions.Count
            };
        }).ToList();
    }

    public async Task<AssignmentDto?> GetAssignmentByIdAsync(int assignmentId, int userId, CancellationToken ct = default)
    {
        var assignment = await _dbContext.Assignments
            .Include(a => a.CourseOffering)
                .ThenInclude(co => co.Course)
            .Include(a => a.Teacher)
                .ThenInclude(t => t.User)
            .Include(a => a.Extensions)
            .Include(a => a.Submissions)
            .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId, ct);

        if (assignment == null) return null;

        var canAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, assignment.OfferingId, ct);
        if (!canAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to view this assignment.");
        }

        var student = await _dbContext.Students.FirstOrDefaultAsync(s => s.UserId == userId, ct);
        var studentId = student?.StudentId;

        var userExtension = studentId.HasValue
            ? assignment.Extensions.FirstOrDefault(e => e.StudentId == studentId.Value)
            : null;

        var userSubmission = studentId.HasValue
            ? assignment.Submissions.FirstOrDefault(s => s.StudentId == studentId.Value)
            : null;

        var effectiveDeadline = userExtension?.ExtendedDeadline ?? assignment.Deadline;
        var now = DateTime.UtcNow;

        return new AssignmentDto
        {
            AssignmentId = assignment.AssignmentId,
            OfferingId = assignment.OfferingId,
            CourseCode = assignment.CourseOffering?.Course?.CourseCode ?? string.Empty,
            CourseTitle = assignment.CourseOffering?.Course?.CourseTitle ?? string.Empty,
            TeacherId = assignment.TeacherId,
            TeacherName = assignment.Teacher?.User?.FullName ?? "Instructor",
            Title = assignment.Title,
            Description = assignment.Description,
            Deadline = assignment.Deadline,
            MaxMarks = assignment.MaxMarks,
            CreatedAt = assignment.CreatedAt,
            IsPastDeadline = now > effectiveDeadline,
            HasApprovedExtension = userExtension != null,
            EffectiveDeadline = effectiveDeadline,
            ExtensionReason = userExtension?.Reason,
            HasSubmitted = userSubmission != null,
            SubmissionStatus = userSubmission?.Status,
            MarksAwarded = userSubmission?.MarksAwarded,
            SubmissionsCount = assignment.Submissions.Count
        };
    }

    public async Task<(bool Success, string Message, AssignmentDto? Assignment)> CreateAssignmentAsync(CreateAssignmentRequest request, int userId, CancellationToken ct = default)
    {
        var canManage = await _courseAccessService.CanUserManageOfferingAsync(userId, request.OfferingId, ct);
        if (!canManage)
        {
            return (false, "Only the assigned teacher or an administrator can create assignments for this course.", null);
        }

        var offering = await _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Semester)
            .Include(co => co.Section)
            .FirstOrDefaultAsync(co => co.OfferingId == request.OfferingId, ct);

        if (offering == null || !offering.IsActive)
        {
            return (false, "Target course offering is invalid or inactive.", null);
        }

        if (!offering.Semester.IsActive)
        {
            return (false, "Cannot create assignments under an inactive semester.", null);
        }

        if (request.Deadline <= DateTime.UtcNow)
        {
            return (false, "Assignment deadline must be in the future.", null);
        }

        if (request.MaxMarks <= 0)
        {
            return (false, "Maximum marks must be greater than zero.", null);
        }

        // Determine teacherId
        var teacher = await _dbContext.Teachers.FirstOrDefaultAsync(t => t.UserId == userId, ct);
        var teacherId = teacher?.TeacherId ?? offering.PrimaryTeacherId;

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var actorName = user?.FullName ?? "Instructor";
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
        var actorRole = roles.FirstOrDefault() ?? "Teacher";

        var assignment = new Assignment
        {
            OfferingId = request.OfferingId,
            TeacherId = teacherId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Deadline = request.Deadline,
            MaxMarks = request.MaxMarks,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Assignments.Add(assignment);
        await _dbContext.SaveChangesAsync(ct);

        // Audit Log
        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: actorName,
            actorRole: actorRole,
            action: "AssignmentCreated",
            category: "Assignment",
            entityType: "Assignment",
            entityId: assignment.AssignmentId.ToString(),
            target: $"{offering.Course.CourseCode} - {offering.Section.SectionName}",
            details: $"Created assignment '{assignment.Title}' (Deadline: {assignment.Deadline:yyyy-MM-dd HH:mm} UTC, MaxMarks: {assignment.MaxMarks}).",
            ct: ct);

        // Notify enrolled students
        var enrolledStudentUserIds = await _dbContext.CourseEnrollments
            .Where(ce => ce.OfferingId == request.OfferingId && ce.Status == "Enrolled")
            .Select(ce => ce.Student.UserId)
            .Distinct()
            .ToListAsync(ct);

        if (enrolledStudentUserIds.Any())
        {
            await _notificationService.CreateBulkNotificationsAsync(
                userIds: enrolledStudentUserIds,
                title: $"New Assignment: {assignment.Title}",
                message: $"A new assignment '{assignment.Title}' was published for {offering.Course.CourseCode}. Deadline: {assignment.Deadline:yyyy-MM-dd HH:mm}.",
                type: "info",
                category: "Assignment",
                relatedEntityType: "Assignment",
                relatedEntityId: assignment.AssignmentId.ToString(),
                ct: ct);
        }

        var dto = new AssignmentDto
        {
            AssignmentId = assignment.AssignmentId,
            OfferingId = assignment.OfferingId,
            CourseCode = offering.Course.CourseCode,
            CourseTitle = offering.Course.CourseTitle,
            TeacherId = assignment.TeacherId,
            TeacherName = actorName,
            Title = assignment.Title,
            Description = assignment.Description,
            Deadline = assignment.Deadline,
            MaxMarks = assignment.MaxMarks,
            CreatedAt = assignment.CreatedAt,
            IsPastDeadline = false,
            EffectiveDeadline = assignment.Deadline
        };

        return (true, "Assignment created successfully.", dto);
    }

    public async Task<(bool Success, string Message, AssignmentDto? Assignment)> UpdateAssignmentAsync(int assignmentId, string title, string? description, DateTime deadline, decimal maxMarks, int userId, CancellationToken ct = default)
    {
        var assignment = await _dbContext.Assignments
            .Include(a => a.CourseOffering)
                .ThenInclude(co => co.Course)
            .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId, ct);

        if (assignment == null) return (false, "Assignment not found.", null);

        var canManage = await _courseAccessService.CanUserManageOfferingAsync(userId, assignment.OfferingId, ct);
        if (!canManage)
        {
            return (false, "Unauthorized: Only the assigned teacher or an administrator can update this assignment.", null);
        }

        if (maxMarks <= 0) return (false, "Maximum marks must be greater than zero.", null);

        assignment.Title = title.Trim();
        assignment.Description = description?.Trim();
        assignment.Deadline = deadline;
        assignment.MaxMarks = maxMarks;

        await _dbContext.SaveChangesAsync(ct);

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var actorName = user?.FullName ?? "Instructor";
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();

        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: actorName,
            actorRole: roles.FirstOrDefault() ?? "Teacher",
            action: "AssignmentUpdated",
            category: "Assignment",
            entityType: "Assignment",
            entityId: assignment.AssignmentId.ToString(),
            target: assignment.CourseOffering?.Course?.CourseCode,
            details: $"Updated assignment '{assignment.Title}'.",
            ct: ct);

        var dto = new AssignmentDto
        {
            AssignmentId = assignment.AssignmentId,
            OfferingId = assignment.OfferingId,
            CourseCode = assignment.CourseOffering?.Course?.CourseCode ?? string.Empty,
            CourseTitle = assignment.CourseOffering?.Course?.CourseTitle ?? string.Empty,
            TeacherId = assignment.TeacherId,
            TeacherName = actorName,
            Title = assignment.Title,
            Description = assignment.Description,
            Deadline = assignment.Deadline,
            MaxMarks = assignment.MaxMarks,
            CreatedAt = assignment.CreatedAt,
            EffectiveDeadline = assignment.Deadline
        };

        return (true, "Assignment updated successfully.", dto);
    }

    public async Task<(bool Success, string Message)> GrantExtensionAsync(GrantExtensionRequest request, int userId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive) return (false, "User account is invalid or inactive.");

        var roles = await _userManager.GetRolesAsync(user);
        var isAdmin = roles.Contains("Administrator");
        var isTeacher = roles.Contains("Teacher");

        // BR-11: A student must never be able to grant an extension to themselves
        if (!isAdmin && !isTeacher)
        {
            return (false, "Unauthorized: Students cannot grant extensions.");
        }

        var assignment = await _dbContext.Assignments
            .Include(a => a.CourseOffering)
            .FirstOrDefaultAsync(a => a.AssignmentId == request.AssignmentId, ct);

        if (assignment == null) return (false, "Assignment not found.");

        if (!isAdmin)
        {
            var teacher = await _dbContext.Teachers.FirstOrDefaultAsync(t => t.UserId == userId, ct);
            if (teacher == null || assignment.CourseOffering.PrimaryTeacherId != teacher.TeacherId)
            {
                return (false, "Unauthorized: You can only grant extensions for courses you teach.");
            }
        }

        // Validate student is enrolled in the offering
        var isEnrolled = await _dbContext.CourseEnrollments
            .AnyAsync(ce => ce.OfferingId == assignment.OfferingId && ce.StudentId == request.StudentId && ce.Status == "Enrolled", ct);

        if (!isEnrolled)
        {
            return (false, "Student is not enrolled in this course offering.");
        }

        if (request.ExtendedDeadline <= assignment.Deadline)
        {
            return (false, "Extended deadline must be after the original assignment deadline.");
        }

        var teacherProfile = await _dbContext.Teachers.FirstOrDefaultAsync(t => t.UserId == userId, ct);
        var grantingTeacherId = teacherProfile?.TeacherId ?? assignment.TeacherId;

        // Upsert extension (UQ_AssignmentExtensions_Assignment_Student)
        var existingExtension = await _dbContext.AssignmentExtensions
            .FirstOrDefaultAsync(ae => ae.AssignmentId == request.AssignmentId && ae.StudentId == request.StudentId, ct);

        if (existingExtension != null)
        {
            existingExtension.ExtendedDeadline = request.ExtendedDeadline;
            existingExtension.Reason = request.Reason.Trim();
            existingExtension.GrantedByTeacherId = grantingTeacherId;
            existingExtension.GrantedAt = DateTime.UtcNow;
        }
        else
        {
            var extension = new AssignmentExtension
            {
                AssignmentId = request.AssignmentId,
                StudentId = request.StudentId,
                GrantedByTeacherId = grantingTeacherId,
                ExtendedDeadline = request.ExtendedDeadline,
                Reason = request.Reason.Trim(),
                GrantedAt = DateTime.UtcNow
            };
            _dbContext.AssignmentExtensions.Add(extension);
        }

        await _dbContext.SaveChangesAsync(ct);

        // Audit Log
        var actorName = user.FullName ?? "Instructor";
        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: actorName,
            actorRole: isAdmin ? "Administrator" : "Teacher",
            action: "AssignmentExtensionGranted",
            category: "Assignment",
            entityType: "AssignmentExtension",
            entityId: request.AssignmentId.ToString(),
            target: $"StudentId: {request.StudentId}",
            details: $"Granted extension until {request.ExtendedDeadline:yyyy-MM-dd HH:mm} UTC. Reason: {request.Reason}",
            ct: ct);

        // Notify the student
        var student = await _dbContext.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.StudentId == request.StudentId, ct);
        if (student != null)
        {
            await _notificationService.CreateNotificationAsync(
                userId: student.UserId,
                title: $"Extension Granted: {assignment.Title}",
                message: $"You have been granted an extension for '{assignment.Title}' until {request.ExtendedDeadline:yyyy-MM-dd HH:mm} UTC. Reason: {request.Reason}",
                type: "success",
                category: "Assignment",
                relatedEntityType: "Assignment",
                relatedEntityId: assignment.AssignmentId.ToString(),
                ct: ct);
        }

        return (true, "Assignment extension granted successfully.");
    }

    public async Task<List<EligibleExtensionStudentDto>> GetEligibleExtensionStudentsAsync(int assignmentId, int userId, CancellationToken ct = default)
    {
        var assignment = await _dbContext.Assignments
            .Include(a => a.CourseOffering)
            .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId, ct);

        if (assignment == null) return new List<EligibleExtensionStudentDto>();

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("Unauthorized: User account is invalid or inactive.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var isAdmin = roles.Contains("Administrator");
        if (!isAdmin)
        {
            var teacher = await _dbContext.Teachers.FirstOrDefaultAsync(t => t.UserId == userId, ct);
            if (teacher == null || assignment.CourseOffering.PrimaryTeacherId != teacher.TeacherId)
            {
                throw new UnauthorizedAccessException("Unauthorized: You can only view eligible students for assignments in courses you teach.");
            }
        }

        var enrollments = await _dbContext.CourseEnrollments
            .Include(ce => ce.Student)
                .ThenInclude(s => s.User)
            .Where(ce => ce.OfferingId == assignment.OfferingId && ce.Status == "Enrolled")
            .OrderBy(ce => ce.Student.StudentIdNumber)
            .ToListAsync(ct);

        var extensions = await _dbContext.AssignmentExtensions
            .Where(ae => ae.AssignmentId == assignmentId)
            .ToListAsync(ct);

        var extensionLookup = extensions.ToDictionary(ae => ae.StudentId);

        return enrollments.Select(ce =>
        {
            extensionLookup.TryGetValue(ce.StudentId, out var ext);
            return new EligibleExtensionStudentDto
            {
                StudentId = ce.StudentId,
                StudentIdNumber = ce.Student.StudentIdNumber,
                StudentName = ce.Student.User?.FullName ?? "Student",
                StudentEmail = ce.Student.User?.Email,
                HasApprovedExtension = ext != null,
                ExtendedDeadline = ext?.ExtendedDeadline,
                ExtensionReason = ext?.Reason
            };
        }).ToList();
    }
}
