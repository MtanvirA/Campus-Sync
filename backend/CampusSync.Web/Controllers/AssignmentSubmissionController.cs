using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize]
public class AssignmentSubmissionController : Controller
{
    private readonly IAssignmentSubmissionService _submissionService;
    private readonly ICurrentUserService _currentUserService;

    public AssignmentSubmissionController(IAssignmentSubmissionService submissionService, ICurrentUserService currentUserService)
    {
        _submissionService = submissionService;
        _currentUserService = currentUserService;
    }

    [HttpPost]
    [Authorize(Roles = "Student,ClassRepresentative")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<IActionResult> Submit(CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        SubmitAssignmentRequest? request = null;

        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync(ct);
            if (!int.TryParse(form["assignmentId"], out var assignmentId) || assignmentId <= 0)
            {
                return BadRequest(new { success = false, message = "Valid assignmentId is required." });
            }

            // Never accept a browser-supplied AttachmentPath from multipart form submissions
            request = new SubmitAssignmentRequest
            {
                AssignmentId = assignmentId,
                ContentNotes = form["contentNotes"].FirstOrDefault(),
                File = form.Files.GetFile("file") ?? form.Files.FirstOrDefault()
            };
        }
        else
        {
            try
            {
                request = await Request.ReadFromJsonAsync<SubmitAssignmentRequest>(cancellationToken: ct);
            }
            catch
            {
                return BadRequest(new { success = false, message = "Invalid submission payload." });
            }

            if (request == null || !TryValidateModel(request))
            {
                return BadRequest(new { success = false, message = "Invalid input data.", errors = ModelState });
            }
        }

        return await ExecuteSubmitAsync(request, ct);
    }

    [NonAction]
    public Task<IActionResult> Submit(SubmitAssignmentRequest request, CancellationToken ct) =>
        ExecuteSubmitAsync(request, ct);

    private async Task<IActionResult> ExecuteSubmitAsync(SubmitAssignmentRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var result = await _submissionService.SubmitAssignmentAsync(request, userId.Value, null, ct);
        if (!result.Success)
        {
            var msg = result.Message ?? "Submission rejected.";
            if (msg.Contains("deadline", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("not enrolled", StringComparison.OrdinalIgnoreCase) ||
                msg.Contains("Only enrolled students", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(403, new { success = false, message = msg });
            }
            if (msg.Contains("concurrent submission", StringComparison.OrdinalIgnoreCase))
            {
                return Conflict(new { success = false, message = msg });
            }
            return BadRequest(new { success = false, message = msg });
        }

        return Json(new { success = true, message = result.Message, submission = result.Submission });
    }

    [HttpGet]
    public async Task<IActionResult> Download([FromQuery] int submissionId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (submissionId <= 0)
        {
            return NotFound(new { success = false, message = "Submission file not found or access denied." });
        }

        var result = await _submissionService.GetSubmissionFileForDownloadAsync(submissionId, userId.Value, ct);
        if (!result.Success || string.IsNullOrEmpty(result.FilePath))
        {
            return NotFound(new { success = false, message = "Submission file not found or access denied." });
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(result.FilePath, result.ContentType ?? "application/octet-stream", result.DownloadName ?? $"submission-{submissionId}");
    }

    [HttpGet]
    [Authorize(Roles = "Student,ClassRepresentative")]
    public async Task<IActionResult> MySubmission([FromQuery] int assignmentId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (assignmentId <= 0) return BadRequest(new { success = false, message = "Invalid assignment ID." });

        var submission = await _submissionService.GetStudentSubmissionAsync(assignmentId, userId.Value, ct);
        if (submission == null) return NotFound(new { success = false, message = "No submission found for this assignment." });

        return Json(submission);
    }

    [HttpGet]
    [Authorize(Roles = "Teacher,Administrator")]
    public async Task<IActionResult> AllSubmissions([FromQuery] int assignmentId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (assignmentId <= 0) return BadRequest(new { success = false, message = "Invalid assignment ID." });

        try
        {
            var submissions = await _submissionService.GetAllSubmissionsForAssignmentAsync(assignmentId, userId.Value, ct);
            return Json(submissions);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Grade([FromBody] GradeSubmissionRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid grading parameters.", errors = ModelState });
        }

        var result = await _submissionService.GradeSubmissionAsync(request, userId.Value, ct);
        if (!result.Success)
        {
            var statusCode = result.Message.StartsWith("Unauthorized", StringComparison.OrdinalIgnoreCase) ? 403 : 400;
            return StatusCode(statusCode, new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message, submission = result.Submission });
    }
}
