using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize(Roles = "Teacher,Administrator")]
public class ReservationController : Controller
{
    private readonly IReservationService _reservationService;
    private readonly IConflictDetectionService _conflictService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<ReservationController> _logger;

    public ReservationController(
        IReservationService reservationService,
        IConflictDetectionService conflictService,
        ICurrentUserService currentUserService,
        ILogger<ReservationController> logger)
    {
        _reservationService = reservationService;
        _conflictService = conflictService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> AvailableSlots([FromQuery] string? date, CancellationToken ct)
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

        var slots = await _reservationService.GetAvailableReleasedSlotsAsync(parsedDate, ct);
        return Json(slots);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckConflicts([FromBody] ConflictCheckRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid conflict check parameters." });
        }

        var isAdmin = User.IsInRole("Administrator");
        int? teacherId = isAdmin ? request.ReservingTeacherId : null;
        if (!teacherId.HasValue)
        {
            teacherId = await _currentUserService.GetTeacherIdAsync(ct);
        }

        if (!teacherId.HasValue)
        {
            return Forbid();
        }

        var result = new ConflictCheckResult { HasConflict = false };

        if (request.RoomId.HasValue)
        {
            result = await _conflictService.CheckAllConflictsAsync(
                teacherId.Value,
                request.RoomId.Value,
                request.ClassDate,
                request.StartTime,
                request.EndTime,
                request.ExcludeScheduleId,
                request.ExcludeReservationId,
                ct);
        }
        else
        {
            result = await _conflictService.CheckTeacherConflictAsync(
                teacherId.Value,
                request.ClassDate,
                request.StartTime,
                request.EndTime,
                request.ExcludeScheduleId,
                request.ExcludeReservationId,
                ct);
        }

        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reserve([FromBody] CreateReservationRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid reservation request." });
        }

        var userId = _currentUserService.UserId;
        if (!userId.HasValue)
        {
            return Unauthorized(new { success = false, message = "User is not authenticated." });
        }

        var (success, error, reservation) = await _reservationService.CreateReservationAsync(request, userId.Value, ct);

        if (!success)
        {
            return MapReservationFailure(error);
        }

        return Ok(new { success = true, message = "Slot successfully reserved.", reservation });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel([FromForm] int? reservationId, [FromQuery] int? qReservationId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue)
        {
            return Unauthorized(new { success = false, message = "User is not authenticated." });
        }

        var targetId = reservationId ?? qReservationId ?? 0;
        if (targetId <= 0 && Request.HasFormContentType && int.TryParse(Request.Form["reservationId"], out var fId))
        {
            targetId = fId;
        }

        if (targetId <= 0)
        {
            return BadRequest(new { success = false, message = "Invalid reservation ID." });
        }

        var (success, error) = await _reservationService.CancelReservationAsync(targetId, userId.Value, ct);

        if (!success)
        {
            if (!string.IsNullOrWhiteSpace(error) && error.Contains("not authorized", StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = error });
            }
            return BadRequest(new { success = false, message = error });
        }

        return Ok(new { success = true, message = "Reservation cancelled successfully." });
    }

    private IActionResult MapReservationFailure(string? error)
    {
        var msg = error ?? "Unable to reserve slot.";
        if (msg.Contains("not registered as a teacher", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("Inactive teacher", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("not eligible", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("not authorized", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = msg });
        }

        if (msg.Contains("conflict", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("already been reserved", StringComparison.OrdinalIgnoreCase) ||
            msg.Contains("not been released", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new { success = false, message = msg });
        }

        return BadRequest(new { success = false, message = msg });
    }

    [HttpGet]
    public async Task<IActionResult> MyReservations(CancellationToken ct)
    {
        var teacherId = await _currentUserService.GetTeacherIdAsync(ct);
        if (!teacherId.HasValue)
        {
            return Forbid();
        }

        var reservations = await _reservationService.GetTeacherReservationsAsync(teacherId.Value, ct);
        return Json(reservations);
    }
}
