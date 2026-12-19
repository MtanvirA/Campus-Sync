using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize(Roles = "Teacher,Administrator")]
public class ScheduleController : Controller
{
    private readonly IScheduleConfirmationService _confirmationService;
    private readonly IScheduleReleaseService _releaseService;
    private readonly ICampusCalendarService _calendarService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<ScheduleController> _logger;

    public ScheduleController(
        IScheduleConfirmationService confirmationService,
        IScheduleReleaseService releaseService,
        ICampusCalendarService calendarService,
        ICurrentUserService currentUserService,
        ILogger<ScheduleController> logger)
    {
        _confirmationService = confirmationService;
        _releaseService = releaseService;
        _calendarService = calendarService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> NextTeachingDay([FromQuery] string? date, CancellationToken ct)
    {
        var teacherId = await _currentUserService.GetTeacherIdAsync(ct);
        if (!teacherId.HasValue)
        {
            return Forbid();
        }

        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParse(date, out var d))
            {
                return BadRequest(new { success = false, message = "Invalid date format. Expected YYYY-MM-DD." });
            }
            parsedDate = d;
        }

        var result = await _confirmationService.GetTeacherNextTeachingDayScheduleAsync(teacherId.Value, parsedDate, null, ct);
        return Json(result);
    }

    [HttpGet]
    public IActionResult DeadlineStatus([FromQuery] string? date)
    {
        var targetDate = _calendarService.GetNextTeachingDate();
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParse(date, out var d))
            {
                return BadRequest(new { success = false, message = "Invalid date format. Expected YYYY-MM-DD." });
            }
            targetDate = d;
        }

        var status = _calendarService.GetDeadlineStatus(targetDate);
        return Json(status);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm([FromBody] ConfirmClassRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid request parameters." });
        }

        var userId = _currentUserService.UserId;
        if (!userId.HasValue)
        {
            return Unauthorized(new { success = false, message = "User is not authenticated." });
        }

        var (success, error) = await _confirmationService.ConfirmClassAsync(
            request.ScheduleId,
            userId.Value,
            request.ClassDate,
            request.Remarks,
            null,
            ct);

        if (!success)
        {
            return MapConfirmationFailure(error);
        }

        return Ok(new { success = true, message = "Class confirmed successfully." });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decline([FromBody] DeclineClassRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid request parameters." });
        }

        var userId = _currentUserService.UserId;
        if (!userId.HasValue)
        {
            return Unauthorized(new { success = false, message = "User is not authenticated." });
        }

        var (success, error) = await _confirmationService.DeclineClassAsync(
            request.ScheduleId,
            userId.Value,
            request.Remarks,
            request.ClassDate,
            null,
            ct);

        if (!success)
        {
            return MapConfirmationFailure(error);
        }

        return Ok(new { success = true, message = "Class declined and slot released to inventory." });
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TriggerAutoRelease([FromQuery] string? date, [FromQuery] bool force = false, CancellationToken ct = default)
    {
        DateOnly? parsedDate = null;
        if (!string.IsNullOrWhiteSpace(date))
        {
            if (!DateOnly.TryParse(date, out var d))
            {
                return BadRequest(new { success = false, message = "Invalid date format. Expected YYYY-MM-DD." });
            }
            parsedDate = d;
        }

        var result = await _releaseService.ExecuteAutomaticReleaseAsync(parsedDate, force, null, ct);
        return Json(result);
    }

    private IActionResult MapConfirmationFailure(string? error)
    {
        var msg = error ?? "Unable to process schedule confirmation.";
        if (msg.Contains("not authorized", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = msg });
        }

        if (msg.Contains("already been", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("conflicting confirmation", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new { success = false, message = msg });
        }

        return BadRequest(new { success = false, message = msg });
    }
}
