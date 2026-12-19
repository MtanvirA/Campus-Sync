using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class CourseWorkspaceService : ICourseWorkspaceService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly IResourceService _resourceService;
    private readonly INoticeService _noticeService;
    private readonly IAssignmentService _assignmentService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CourseWorkspaceService(
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        IResourceService resourceService,
        INoticeService noticeService,
        IAssignmentService assignmentService,
        UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _resourceService = resourceService;
        _noticeService = noticeService;
        _assignmentService = assignmentService;
        _userManager = userManager;
    }

    public async Task<List<MyCourseItemDto>> GetMyCoursesAsync(int userId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive) return new List<MyCourseItemDto>();

        var roles = await _userManager.GetRolesAsync(user);
        var isAdmin = roles.Contains("Administrator");
        var isTeacher = roles.Contains("Teacher");
        var isCR = roles.Contains("ClassRepresentative");

        var results = new List<MyCourseItemDto>();

        if (isAdmin)
        {
            var adminOfferings = await _dbContext.CourseOfferings
                .Include(co => co.Course)
                    .ThenInclude(c => c.Department)
                .Include(co => co.Section)
                .Include(co => co.PrimaryTeacher)
                    .ThenInclude(t => t.User)
                .Include(co => co.Assignments)
                .Include(co => co.Resources)
                .Where(co => co.IsActive)
                .ToListAsync(ct);

            return adminOfferings.Select(co => new MyCourseItemDto
            {
                OfferingId = co.OfferingId,
                CourseId = co.CourseId,
                CourseCode = co.Course.CourseCode,
                CourseTitle = co.Course.CourseTitle,
                Credits = co.Course.Credits,
                CourseType = co.Course.CourseType,
                DepartmentName = co.Course.Department.Name,
                SectionName = co.Section.SectionName,
                TeacherName = co.PrimaryTeacher.User.FullName ?? "Faculty",
                RoleContext = "Admin",
                ActiveAssignmentsCount = co.Assignments.Count(a => a.Deadline > DateTime.UtcNow),
                ResourcesCount = co.Resources.Count
            }).ToList();
        }

        if (isTeacher)
        {
            var teacherOfferings = await _dbContext.CourseOfferings
                .Include(co => co.Course)
                    .ThenInclude(c => c.Department)
                .Include(co => co.Section)
                .Include(co => co.PrimaryTeacher)
                    .ThenInclude(t => t.User)
                .Include(co => co.Assignments)
                .Include(co => co.Resources)
                .Where(co => co.PrimaryTeacher.UserId == userId && co.IsActive)
                .ToListAsync(ct);

            results.AddRange(teacherOfferings.Select(co => new MyCourseItemDto
            {
                OfferingId = co.OfferingId,
                CourseId = co.CourseId,
                CourseCode = co.Course.CourseCode,
                CourseTitle = co.Course.CourseTitle,
                Credits = co.Course.Credits,
                CourseType = co.Course.CourseType,
                DepartmentName = co.Course.Department.Name,
                SectionName = co.Section.SectionName,
                TeacherName = co.PrimaryTeacher.User.FullName ?? "Faculty",
                RoleContext = "PrimaryTeacher",
                ActiveAssignmentsCount = co.Assignments.Count(a => a.Deadline > DateTime.UtcNow),
                ResourcesCount = co.Resources.Count
            }));
        }

        // Student Enrollments
        var studentEnrollments = await _dbContext.CourseEnrollments
            .Include(ce => ce.CourseOffering)
                .ThenInclude(co => co.Course)
                    .ThenInclude(c => c.Department)
            .Include(ce => ce.CourseOffering.Section)
            .Include(ce => ce.CourseOffering.PrimaryTeacher)
                .ThenInclude(t => t.User)
            .Include(ce => ce.CourseOffering.Assignments)
            .Include(ce => ce.CourseOffering.Resources)
            .Where(ce => ce.Student.UserId == userId && ce.Status == "Enrolled" && ce.CourseOffering.IsActive)
            .ToListAsync(ct);

        results.AddRange(studentEnrollments.Select(ce => new MyCourseItemDto
        {
            OfferingId = ce.OfferingId,
            CourseId = ce.CourseOffering.CourseId,
            CourseCode = ce.CourseOffering.Course.CourseCode,
            CourseTitle = ce.CourseOffering.Course.CourseTitle,
            Credits = ce.CourseOffering.Course.Credits,
            CourseType = ce.CourseOffering.Course.CourseType,
            DepartmentName = ce.CourseOffering.Course.Department.Name,
            SectionName = ce.CourseOffering.Section.SectionName,
            TeacherName = ce.CourseOffering.PrimaryTeacher.User.FullName ?? "Faculty",
            RoleContext = isCR ? "SectionCR" : "Enrolled",
            ActiveAssignmentsCount = ce.CourseOffering.Assignments.Count(a => a.Deadline > DateTime.UtcNow),
            ResourcesCount = ce.CourseOffering.Resources.Count
        }));

        return results;
    }

    public async Task<CourseWorkspaceViewModel> GetCourseWorkspaceAsync(int offeringId, int userId, CancellationToken ct = default)
    {
        var canAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, offeringId, ct);
        if (!canAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to access this course offering workspace.");
        }

        var offering = await _dbContext.CourseOfferings
            .Include(co => co.Course)
                .ThenInclude(c => c.Department)
            .Include(co => co.Semester)
            .Include(co => co.Section)
            .Include(co => co.PrimaryTeacher)
                .ThenInclude(t => t.User)
            .FirstOrDefaultAsync(co => co.OfferingId == offeringId, ct);

        if (offering == null)
        {
            throw new KeyNotFoundException($"Course offering with ID {offeringId} not found.");
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();

        var resources = await _resourceService.GetOfferingResourcesAsync(offeringId, userId, ct);
        var assignments = await _assignmentService.GetOfferingAssignmentsAsync(offeringId, userId, ct);

        // Fetch notices relevant to this section
        var allNotices = await _noticeService.GetVisibleNoticesAsync(userId, null, ct);
        var sectionNotices = allNotices
            .Where(n => n.SectionId == offering.SectionId || n.AudienceScope == "All" || (n.DepartmentId == offering.Course.DepartmentId && n.AudienceScope == "Department"))
            .Take(10)
            .ToList();

        return new CourseWorkspaceViewModel
        {
            OfferingId = offering.OfferingId,
            CourseId = offering.CourseId,
            CourseCode = offering.Course.CourseCode,
            CourseTitle = offering.Course.CourseTitle,
            Credits = offering.Course.Credits,
            CourseType = offering.Course.CourseType,
            DepartmentName = offering.Course.Department.Name,
            SemesterNumber = offering.Semester.SemesterNumber,
            Batch = offering.Semester.Batch,
            SectionId = offering.SectionId,
            SectionName = offering.Section.SectionName,
            PrimaryTeacherId = offering.PrimaryTeacherId,
            PrimaryTeacherName = offering.PrimaryTeacher?.User?.FullName ?? "Faculty",
            TeacherOfficeRoom = offering.PrimaryTeacher?.OfficeRoom,
            UserIsTeacher = roles.Contains("Teacher"),
            UserIsStudent = roles.Contains("Student"),
            UserIsCR = roles.Contains("ClassRepresentative"),
            UserIsAdmin = roles.Contains("Administrator"),
            Resources = resources,
            Notices = sectionNotices,
            Assignments = assignments
        };
    }

    public async Task<CourseWorkspaceViewModel> GetCourseDetailsAsync(int courseId, int userId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("User is inactive or not found.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var isAdmin = roles.Contains("Administrator");
        var isTeacher = roles.Contains("Teacher");
        var isStudent = roles.Contains("Student") || roles.Contains("ClassRepresentative");

        CourseOffering? offering = null;

        if (isAdmin)
        {
            offering = await _dbContext.CourseOfferings
                .FirstOrDefaultAsync(co => co.CourseId == courseId && co.IsActive, ct);
        }
        else if (isTeacher)
        {
            offering = await _dbContext.CourseOfferings
                .FirstOrDefaultAsync(co => co.CourseId == courseId && co.PrimaryTeacher.UserId == userId && co.IsActive, ct);
        }
        else if (isStudent)
        {
            // BR-09: Student can only view courses they are enrolled in
            var enrollment = await _dbContext.CourseEnrollments
                .Include(ce => ce.CourseOffering)
                .FirstOrDefaultAsync(ce => ce.CourseOffering.CourseId == courseId && ce.Student.UserId == userId && ce.Status == "Enrolled", ct);

            offering = enrollment?.CourseOffering;
        }

        if (offering == null)
        {
            throw new UnauthorizedAccessException("You are not enrolled in or assigned to any active offering of this course.");
        }

        return await GetCourseWorkspaceAsync(offering.OfferingId, userId, ct);
    }
}
