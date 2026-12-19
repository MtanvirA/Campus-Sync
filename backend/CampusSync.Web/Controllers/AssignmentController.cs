using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize]
public class AssignmentController : Controller
{
    private readonly IAssignmentService _assignmentService;
    private readonly ICurrentUserService _currentUserService;

    public AssignmentController(IAssignmentService assignmentService, ICurrentUserService currentUserService)
    {
        _assignmentService = assignmentService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> CourseAssignments([FromQuery] int offeringId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (offeringId <= 0) return BadRequest(new { success = false, message = "Invalid offering ID." });

        try
        {
            var assignments = await _assignmentService.GetOfferingAssignmentsAsync(offeringId, userId.Value, ct);
            return Json(assignments);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromQuery] int id, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (id <= 0) return BadRequest(new { success = false, message = "Invalid assignment ID." });

        try
        {
            var assignment = await _assignmentService.GetAssignmentByIdAsync(id, userId.Value, ct);
            if (assignment == null) return NotFound(new { success = false, message = "Assignment not found." });
            return Json(assignment);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] CreateAssignmentRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid input data.", errors = ModelState });
        }

        var result = await _assignmentService.CreateAssignmentAsync(request, userId.Value, ct);
        if (!result.Success)
        {
            return BadRequest(new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message, assignment = result.Assignment });
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrantExtension([FromBody] GrantExtensionRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid input data.", errors = ModelState });
        }

        var result = await _assignmentService.GrantExtensionAsync(request, userId.Value, ct);
        if (!result.Success)
        {
            return StatusCode(403, new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message });
    }

    [HttpGet]
    [Authorize(Roles = "Teacher,Administrator")]
    public async Task<IActionResult> EligibleExtensionStudents([FromQuery] int assignmentId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (assignmentId <= 0) return BadRequest(new { success = false, message = "Invalid assignment ID." });

        try
        {
            var students = await _assignmentService.GetEligibleExtensionStudentsAsync(assignmentId, userId.Value, ct);
            return Json(students);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
    }
}
