using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

[Authorize]
public class ResourceController : Controller
{
    private readonly IResourceService _resourceService;
    private readonly ICurrentUserService _currentUserService;

    public ResourceController(IResourceService resourceService, ICurrentUserService currentUserService)
    {
        _resourceService = resourceService;
        _currentUserService = currentUserService;
    }

    [HttpGet]
    public async Task<IActionResult> CourseResources([FromQuery] int offeringId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (offeringId <= 0) return BadRequest(new { success = false, message = "Invalid offering ID." });

        try
        {
            var resources = await _resourceService.GetOfferingResourcesAsync(offeringId, userId.Value, ct);
            return Json(resources);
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

        if (id <= 0) return BadRequest(new { success = false, message = "Invalid resource ID." });

        try
        {
            var resource = await _resourceService.GetResourceByIdAsync(id, userId.Value, ct);
            if (resource == null) return NotFound(new { success = false, message = "Resource not found." });
            return Json(resource);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> Create(CreateResourceRequest? request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        request ??= new CreateResourceRequest();

        if (Request?.HasFormContentType == true)
        {
            var form = Request.Form;
            if (int.TryParse(form["offeringId"], out var offId)) request.OfferingId = offId;
            if (form.ContainsKey("title")) request.Title = form["title"].ToString();
            if (form.ContainsKey("description")) request.Description = form["description"].ToString();
            if (form.ContainsKey("fileType")) request.FileType = form["fileType"].ToString();
            if (form.ContainsKey("storagePath")) request.StoragePath = form["storagePath"].ToString();
            if (form.ContainsKey("fileSize")) request.FileSize = form["fileSize"].ToString();

            if (form.Files.Count > 0)
            {
                request.File = form.Files[0];
            }
        }

        if (request.OfferingId <= 0 || string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new { success = false, message = "Offering ID and Title are required." });
        }

        var result = await _resourceService.CreateResourceAsync(request, userId.Value, ct);
        if (!result.Success)
        {
            return BadRequest(new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message, resource = result.Resource });
    }

    [HttpGet]
    public async Task<IActionResult> Download(int? id, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var targetId = id ?? 0;
        if (targetId <= 0) return BadRequest(new { success = false, message = "Invalid resource ID." });

        try
        {
            var downloadResult = await _resourceService.GetResourceFileForDownloadAsync(targetId, userId.Value, ct);
            if (!downloadResult.Success)
            {
                return NotFound(new { success = false, message = downloadResult.Message });
            }

            return PhysicalFile(
                downloadResult.FilePath!,
                downloadResult.ContentType!,
                downloadResult.DownloadName!,
                enableRangeProcessing: true);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(403, new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([FromBody] UpdateResourceRequest request, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid input data.", errors = ModelState });
        }

        var result = await _resourceService.UpdateResourceAsync(request, userId.Value, ct);
        if (!result.Success)
        {
            return StatusCode(403, new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message, resource = result.Resource });
    }

    [HttpPost]
    [Authorize(Roles = "Teacher,Administrator")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromForm] int? id, [FromQuery] int? qId, CancellationToken ct)
    {
        var userId = _currentUserService.UserId;
        if (!userId.HasValue) return Unauthorized();

        var targetId = id ?? qId ?? 0;
        if (targetId <= 0 && Request.HasFormContentType && int.TryParse(Request.Form["id"], out var fId))
        {
            targetId = fId;
        }

        if (targetId <= 0) return BadRequest(new { success = false, message = "Invalid resource ID." });

        var result = await _resourceService.DeleteResourceAsync(targetId, userId.Value, ct);
        if (!result.Success)
        {
            return StatusCode(403, new { success = false, message = result.Message });
        }

        return Json(new { success = true, message = result.Message });
    }
}
