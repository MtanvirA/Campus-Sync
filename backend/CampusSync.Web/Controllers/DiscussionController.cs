using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize]
public class DiscussionController : Controller
{
    private readonly IDiscussionService _discussionService;
    private readonly ICurrentUserService _currentUserService;

    public DiscussionController(IDiscussionService discussionService, ICurrentUserService currentUserService)
    {
        _discussionService = discussionService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> OfferingDiscussions([FromQuery] int offeringId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (offeringId <= 0)
        {
            return BadRequest(new { success = false, message = "Invalid offering ID." });
        }

        try
        {
            var discussions = await _discussionService.GetOfferingDiscussionsAsync(offeringId, userId.Value, ct);
            return Json(discussions);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateThread([FromBody] CreateDiscussionThreadRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)) });
        }

        try
        {
            var result = await _discussionService.CreateThreadAsync(request, userId.Value, ct);
            return Json(new { success = true, data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReply([FromBody] CreateDiscussionReplyRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)) });
        }

        try
        {
            var result = await _discussionService.CreateReplyAsync(request, userId.Value, ct);
            return Json(new { success = true, data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hide([FromBody] ModerateDiscussionRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (request.DiscussionId <= 0)
        {
            return BadRequest(new { success = false, message = "Invalid discussion ID." });
        }

        try
        {
            var result = await _discussionService.HidePostAsync(request.DiscussionId, request.Reason, userId.Value, ct);
            return Json(new { success = true, data = result });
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

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore([FromBody] ModerateDiscussionRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (request.DiscussionId <= 0)
        {
            return BadRequest(new { success = false, message = "Invalid discussion ID." });
        }

        try
        {
            var result = await _discussionService.RestorePostAsync(request.DiscussionId, userId.Value, ct);
            return Json(new { success = true, data = result });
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
