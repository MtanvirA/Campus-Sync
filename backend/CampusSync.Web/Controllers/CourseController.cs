using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize]
public class CourseController : Controller
{
    private readonly ICourseWorkspaceService _workspaceService;
    private readonly ICurrentUserService _currentUserService;

    public CourseController(ICourseWorkspaceService workspaceService, ICurrentUserService currentUserService)
    {
        _workspaceService = workspaceService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> MyCourses(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var courses = await _workspaceService.GetMyCoursesAsync(userId.Value, ct);
        return Json(courses);
    }

    [HttpGet]
    public async Task<IActionResult> Workspace([FromQuery] int offeringId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (offeringId <= 0)
        {
            return BadRequest(new { success = false, message = "Invalid offering ID." });
        }

        try
        {
            var workspace = await _workspaceService.GetCourseWorkspaceAsync(offeringId, userId.Value, ct);
            return Json(workspace);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromQuery] int id, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (id <= 0)
        {
            return BadRequest(new { success = false, message = "Invalid course ID." });
        }

        try
        {
            var details = await _workspaceService.GetCourseDetailsAsync(id, userId.Value, ct);
            return Json(details);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }
}
