using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize]
public class NoticeController : Controller
{
    private readonly INoticeService _noticeService;
    private readonly ICurrentUserService _currentUserService;

    public NoticeController(INoticeService noticeService, ICurrentUserService currentUserService)
    {
        _noticeService = noticeService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> VisibleNotices([FromQuery] string? scope, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var notices = await _noticeService.GetVisibleNoticesAsync(userId.Value, scope, ct);
        return Json(notices);
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromQuery] int id, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (id <= 0) return BadRequest(new { success = false, message = "Invalid notice ID." });

        var notice = await _noticeService.GetNoticeByIdAsync(id, userId.Value, ct);
        if (notice == null) return NotFound(new { success = false, message = "Notice not found or access denied." });

        return Json(notice);
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator,ClassRepresentative")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] CreateNoticeRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid input data.", errors = ModelState });
        }

        var result = await _noticeService.CreateNoticeAsync(request, userId.Value, ct);
        if (!result.Success)
        {
            return StatusCode(403, new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message, notice = result.Notice });
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator,ClassRepresentative")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate([FromForm] int? id, [FromQuery] int? qId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var targetId = id ?? qId ?? 0;
        if (targetId <= 0 && Request.HasFormContentType && int.TryParse(Request.Form["id"], out var fId))
        {
            targetId = fId;
        }

        if (targetId <= 0) return BadRequest(new { success = false, message = "Invalid notice ID." });

        var result = await _noticeService.DeactivateNoticeAsync(targetId, userId.Value, ct);
        if (!result.Success)
        {
            return StatusCode(403, new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message });
    }
}
