using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;

namespace CampusSync.Web.Services;

public class CourseAccessService : ICourseAccessService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public CourseAccessService(CampusSyncDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<bool> CanUserAccessOfferingAsync(int userId, int offeringId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive) return false;

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains("Administrator")) return true;

        // 1. Check if user is a teacher assigned to offering
        if (roles.Contains("Teacher"))
        {
            var isAssigned = await _dbContext.CourseOfferings
                .AnyAsync(co => co.OfferingId == offeringId && co.PrimaryTeacher.UserId == userId, ct);
            if (isAssigned) return true;
        }

        // 2. Check if user is CR for the offering's section
        if (roles.Contains("ClassRepresentative"))
        {
            var isCr = await _dbContext.CourseOfferings
                .AnyAsync(co => co.OfferingId == offeringId && co.Section.ClassRepresentativeUserId == userId, ct);
            if (isCr) return true;
        }

        // 3. Check if user is enrolled student
        var isEnrolled = await _dbContext.CourseEnrollments
            .AnyAsync(ce => ce.OfferingId == offeringId && ce.Student.UserId == userId && ce.Status == "Enrolled", ct);

        return isEnrolled;
    }

    public async Task<bool> CanUserManageOfferingAsync(int userId, int offeringId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive) return false;

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains("Administrator")) return true;

        if (roles.Contains("Teacher"))
        {
            return await _dbContext.CourseOfferings
                .AnyAsync(co => co.OfferingId == offeringId && co.PrimaryTeacher.UserId == userId, ct);
        }

        return false;
    }

    public async Task<bool> CanStudentAccessOfferingAsync(int studentId, int offeringId, CancellationToken ct = default)
    {
        return await _dbContext.CourseEnrollments
            .AnyAsync(ce => ce.StudentId == studentId && ce.OfferingId == offeringId && ce.Status == "Enrolled", ct);
    }

    public async Task<bool> CanStudentAccessCourseAsync(int studentId, int courseId, CancellationToken ct = default)
    {
        return await _dbContext.CourseEnrollments
            .AnyAsync(ce => ce.StudentId == studentId && ce.CourseOffering.CourseId == courseId && ce.Status == "Enrolled", ct);
    }

    public async Task<bool> CanTeacherManageOfferingAsync(int teacherId, int offeringId, CancellationToken ct = default)
    {
        return await _dbContext.CourseOfferings
            .AnyAsync(co => co.OfferingId == offeringId && co.PrimaryTeacherId == teacherId, ct);
    }

    public async Task<bool> IsUserCrForSectionAsync(int userId, int sectionId, CancellationToken ct = default)
    {
        return await _dbContext.Sections
            .AnyAsync(s => s.SectionId == sectionId && s.ClassRepresentativeUserId == userId && s.IsActive, ct);
    }

    public async Task<int?> GetCrRepresentedSectionIdAsync(int userId, CancellationToken ct = default)
    {
        return await _dbContext.Sections
            .Where(s => s.ClassRepresentativeUserId == userId && s.IsActive)
            .Select(s => (int?)s.SectionId)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<List<int>> GetAccessibleOfferingIdsForUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        if (user == null || !user.IsActive) return new List<int>();

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains("Administrator"))
        {
            return await _dbContext.CourseOfferings
                .Where(co => co.IsActive)
                .Select(co => co.OfferingId)
                .ToListAsync(ct);
        }

        var offeringIds = new HashSet<int>();

        if (roles.Contains("Teacher"))
        {
            var teacherOfferingIds = await _dbContext.CourseOfferings
                .Where(co => co.PrimaryTeacher.UserId == userId && co.IsActive)
                .Select(co => co.OfferingId)
                .ToListAsync(ct);

            foreach (var id in teacherOfferingIds) offeringIds.Add(id);
        }

        if (roles.Contains("ClassRepresentative"))
        {
            var crOfferingIds = await _dbContext.CourseOfferings
                .Where(co => co.Section.ClassRepresentativeUserId == userId && co.IsActive)
                .Select(co => co.OfferingId)
                .ToListAsync(ct);

            foreach (var id in crOfferingIds) offeringIds.Add(id);
        }

        // Student enrollments
        var studentOfferingIds = await _dbContext.CourseEnrollments
            .Where(ce => ce.Student.UserId == userId && ce.Status == "Enrolled" && ce.CourseOffering.IsActive)
            .Select(ce => ce.OfferingId)
            .ToListAsync(ct);

        foreach (var id in studentOfferingIds) offeringIds.Add(id);

        return offeringIds.ToList();
    }
}
