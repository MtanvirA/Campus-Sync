using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;

namespace CampusSync.Web.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly CampusSyncDbContext _dbContext;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor, CampusSyncDbContext dbContext)
    {
        _httpContextAccessor = httpContextAccessor;
        _dbContext = dbContext;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public int? UserId
    {
        get
        {
            var idClaim = Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(idClaim, out var id) ? id : null;
        }
    }

    public string? Email => Principal?.FindFirst(ClaimTypes.Email)?.Value
                         ?? Principal?.FindFirst(ClaimTypes.Name)?.Value;

    public string? FullName => Principal?.FindFirst("FullName")?.Value ?? Email;

    public IReadOnlyList<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? new List<string>();

    public bool IsInRole(string role) => Principal?.IsInRole(role) ?? false;

    public async Task<int?> GetTeacherIdAsync(CancellationToken ct = default)
    {
        if (UserId is not { } uid) return null;

        return await _dbContext.Teachers
            .Where(t => t.UserId == uid)
            .Select(t => (int?)t.TeacherId)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<int?> GetStudentIdAsync(CancellationToken ct = default)
    {
        if (UserId is not { } uid) return null;

        return await _dbContext.Students
            .Where(s => s.UserId == uid)
            .Select(s => (int?)s.StudentId)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<int?> GetClassRepresentativeSectionIdAsync(CancellationToken ct = default)
    {
        if (UserId is not { } uid) return null;

        return await _dbContext.Sections
            .Where(s => s.ClassRepresentativeUserId == uid)
            .Select(s => (int?)s.SectionId)
            .FirstOrDefaultAsync(ct);
    }
}
