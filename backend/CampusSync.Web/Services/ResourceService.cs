using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.IO;
using System.Security;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class ResourceService : IResourceService
{
    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<ResourceService> _logger;
    private readonly string _storageRoot;

    public ResourceService(
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        INotificationService notificationService,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment? environment,
        IConfiguration? configuration,
        ILogger<ResourceService> logger)
    {
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _notificationService = notificationService;
        _auditService = auditService;
        _userManager = userManager;
        _logger = logger;

        var configuredPath = configuration?["CampusSync:ResourceStoragePath"] ?? "App_Data/Resources";
        var contentRoot = environment?.ContentRootPath ?? AppContext.BaseDirectory;
        _storageRoot = Path.IsPathRooted(configuredPath)
            ? Path.GetFullPath(configuredPath)
            : Path.GetFullPath(Path.Combine(contentRoot, configuredPath));

        if (!Directory.Exists(_storageRoot))
        {
            Directory.CreateDirectory(_storageRoot);
        }
    }

    public async Task<List<ResourceDto>> GetOfferingResourcesAsync(int offeringId, int userId, CancellationToken ct = default)
    {
        var canAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, offeringId, ct);
        if (!canAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to view resources for this course offering.");
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
        var isAdmin = roles.Contains("Administrator");

        var resources = await _dbContext.CourseResources
            .Include(r => r.CourseOffering)
                .ThenInclude(co => co.Course)
            .Include(r => r.UploadedByUser)
            .Where(r => r.OfferingId == offeringId)
            .OrderByDescending(r => r.UploadedAt)
            .ToListAsync(ct);

        return resources.Select(r =>
        {
            var physicalPath = ResolvePhysicalPath(r.StoragePath);
            var fileExists = !string.IsNullOrEmpty(physicalPath) && File.Exists(physicalPath);

            return new ResourceDto
            {
                ResourceId = r.ResourceId,
                OfferingId = r.OfferingId,
                CourseCode = r.CourseOffering?.Course?.CourseCode ?? string.Empty,
                Title = r.Title,
                Description = r.Description,
                FileType = r.FileType,
                FileSize = r.FileSize,
                StoragePath = r.StoragePath,
                DownloadUrl = $"/Resource/Download?id={r.ResourceId}",
                FileUrl = $"/Resource/Download?id={r.ResourceId}",
                FileExists = fileExists,
                UploadedByUserId = r.UploadedByUserId,
                UploadedByName = r.UploadedByUser?.FullName ?? "Instructor",
                UploadedAt = r.UploadedAt,
                CanEditOrDelete = isAdmin || r.UploadedByUserId == userId
            };
        }).ToList();
    }

    public async Task<ResourceDto?> GetResourceByIdAsync(int resourceId, int userId, CancellationToken ct = default)
    {
        var resource = await _dbContext.CourseResources
            .Include(r => r.CourseOffering)
                .ThenInclude(co => co.Course)
            .Include(r => r.UploadedByUser)
            .FirstOrDefaultAsync(r => r.ResourceId == resourceId, ct);

        if (resource == null) return null;

        var canAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, resource.OfferingId, ct);
        if (!canAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to view this resource.");
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
        var isAdmin = roles.Contains("Administrator");

        var physicalPath = ResolvePhysicalPath(resource.StoragePath);
        var fileExists = !string.IsNullOrEmpty(physicalPath) && File.Exists(physicalPath);

        return new ResourceDto
        {
            ResourceId = resource.ResourceId,
            OfferingId = resource.OfferingId,
            CourseCode = resource.CourseOffering?.Course?.CourseCode ?? string.Empty,
            Title = resource.Title,
            Description = resource.Description,
            FileType = resource.FileType,
            FileSize = resource.FileSize,
            StoragePath = resource.StoragePath,
            DownloadUrl = $"/Resource/Download?id={resource.ResourceId}",
            FileUrl = $"/Resource/Download?id={resource.ResourceId}",
            FileExists = fileExists,
            UploadedByUserId = resource.UploadedByUserId,
            UploadedByName = resource.UploadedByUser?.FullName ?? "Instructor",
            UploadedAt = resource.UploadedAt,
            CanEditOrDelete = isAdmin || resource.UploadedByUserId == userId
        };
    }

    public async Task<(bool Success, string Message, ResourceDto? Resource)> CreateResourceAsync(CreateResourceRequest request, int userId, CancellationToken ct = default)
    {
        var canManage = await _courseAccessService.CanUserManageOfferingAsync(userId, request.OfferingId, ct);
        if (!canManage)
        {
            return (false, "Only the assigned teacher or an administrator can upload resources for this course.", null);
        }

        var offering = await _dbContext.CourseOfferings
            .Include(co => co.Course)
            .Include(co => co.Semester)
            .Include(co => co.Section)
            .FirstOrDefaultAsync(co => co.OfferingId == request.OfferingId, ct);

        if (offering == null || !offering.IsActive || offering.Semester?.IsActive != true)
        {
            return (false, "Target course offering is invalid or under an inactive semester (BR-14).", null);
        }

        string storagePath;
        string fileType;
        string fileSize;
        string? createdPhysicalPath = null;

        if (request.File != null)
        {
            var file = request.File;
            if (file.Length == 0)
            {
                return (false, "Cannot upload an empty file.", null);
            }

            const long maxSizeBytes = 20 * 1024 * 1024; // 20 MB limit
            if (file.Length > maxSizeBytes)
            {
                return (false, "File size exceeds the 20 MB limit.", null);
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".pdf" && extension != ".pptx" && extension != ".zip")
            {
                return (false, "Unsupported file type. Only PDF (.pdf), PowerPoint (.pptx), and ZIP (.zip) files are allowed.", null);
            }

            var (validFile, fileValidationError) = await ValidateFileContentAsync(file, extension, ct);
            if (!validFile)
            {
                return (false, fileValidationError ?? "Invalid or mismatched file content.", null);
            }

            fileType = extension switch
            {
                ".pdf" => "PDF",
                ".pptx" => "PPTX",
                ".zip" => "ZIP",
                _ => "PDF"
            };

            fileSize = FormatFileSize(file.Length);

            // Generate server-controlled safe relative storage path
            var safeFileName = $"{Guid.NewGuid():N}{extension}";
            var relativePath = Path.Combine("offerings", offering.OfferingId.ToString(), safeFileName).Replace('\\', '/');
            var fullPath = Path.GetFullPath(Path.Combine(_storageRoot, relativePath));

            // Prevent path traversal with trailing directory separator check
            var storageRootWithSep = GetStorageRootWithSeparator();
            if (!fullPath.StartsWith(storageRootWithSep, StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Invalid storage path detected.", null);
            }

            var directoryPath = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directoryPath) && !Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            try
            {
                await using (var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await file.CopyToAsync(stream, ct);
                }
                createdPhysicalPath = fullPath;
                storagePath = relativePath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write uploaded file to disk at {Path}", fullPath);
                return (false, "Failed to save file to server storage.", null);
            }
        }
        else
        {
            // Legacy / metadata-only fallback: strictly require a safe relative path confined to _storageRoot
            if (string.IsNullOrWhiteSpace(request.StoragePath))
            {
                return (false, "Please select a file to upload.", null);
            }

            if (!IsSafeRelativeStoragePath(request.StoragePath, out _))
            {
                return (false, "Invalid storage path. Rooted paths and directory traversal are not permitted.", null);
            }

            storagePath = request.StoragePath.Trim();
            fileType = string.IsNullOrWhiteSpace(request.FileType) ? "PDF" : request.FileType.Trim();
            fileSize = string.IsNullOrWhiteSpace(request.FileSize) ? "1.5 MB" : request.FileSize.Trim();
        }

        var uploader = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var uploaderName = uploader?.FullName ?? "Instructor";
        var userRoles = uploader != null ? await _userManager.GetRolesAsync(uploader) : new List<string>();
        var actorRole = userRoles.FirstOrDefault() ?? "Teacher";

        var resource = new CourseResource
        {
            OfferingId = request.OfferingId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            FileType = fileType,
            FileSize = fileSize,
            StoragePath = storagePath,
            UploadedByUserId = userId,
            UploadedAt = DateTime.UtcNow
        };

        try
        {
            _dbContext.CourseResources.Add(resource);
            await _dbContext.SaveChangesAsync(ct);

            // Audit Log
            await _auditService.LogEventAsync(
                actorUserId: userId,
                actorName: uploaderName,
                actorRole: actorRole,
                action: "ResourceUploaded",
                category: "Resource",
                entityType: "CourseResource",
                entityId: resource.ResourceId.ToString(),
                target: $"{offering.Course.CourseCode} - {offering.Section.SectionName}",
                details: $"Uploaded resource '{resource.Title}' ({resource.FileType}, {resource.FileSize}).",
                ct: ct);

            // Notify enrolled students
            var enrolledStudentUserIds = await _dbContext.CourseEnrollments
                .Where(ce => ce.OfferingId == request.OfferingId && ce.Status == "Enrolled")
                .Select(ce => ce.Student.UserId)
                .Distinct()
                .ToListAsync(ct);

            if (enrolledStudentUserIds.Any())
            {
                await _notificationService.CreateBulkNotificationsAsync(
                    userIds: enrolledStudentUserIds,
                    title: $"New Resource: {resource.Title}",
                    message: $"{uploaderName} uploaded a new resource for {offering.Course.CourseCode} ({offering.Course.CourseTitle}).",
                    type: "info",
                    category: "Resource",
                    relatedEntityType: "CourseResource",
                    relatedEntityId: resource.ResourceId.ToString(),
                    ct: ct);
            }
        }
        catch (Exception ex)
        {
            // Clean up newly stored physical file if metadata persistence fails
            if (!string.IsNullOrEmpty(createdPhysicalPath) && File.Exists(createdPhysicalPath))
            {
                try { File.Delete(createdPhysicalPath); }
                catch (Exception cleanupEx) { _logger.LogWarning(cleanupEx, "Failed to delete orphaned file {Path}", createdPhysicalPath); }
            }
            _logger.LogError(ex, "Failed to persist resource metadata for offering {OfferingId}", request.OfferingId);
            throw;
        }

        var dto = new ResourceDto
        {
            ResourceId = resource.ResourceId,
            OfferingId = resource.OfferingId,
            CourseCode = offering.Course.CourseCode,
            Title = resource.Title,
            Description = resource.Description,
            FileType = resource.FileType,
            FileSize = resource.FileSize,
            StoragePath = resource.StoragePath,
            DownloadUrl = $"/Resource/Download?id={resource.ResourceId}",
            FileUrl = $"/Resource/Download?id={resource.ResourceId}",
            FileExists = !string.IsNullOrEmpty(createdPhysicalPath) || File.Exists(ResolvePhysicalPath(resource.StoragePath)),
            UploadedByUserId = resource.UploadedByUserId,
            UploadedByName = uploaderName,
            UploadedAt = resource.UploadedAt,
            CanEditOrDelete = true
        };

        return (true, "Resource uploaded successfully.", dto);
    }

    public async Task<(bool Success, string Message, ResourceDto? Resource)> UpdateResourceAsync(UpdateResourceRequest request, int userId, CancellationToken ct = default)
    {
        var resource = await _dbContext.CourseResources
            .Include(r => r.CourseOffering)
                .ThenInclude(co => co.Course)
            .FirstOrDefaultAsync(r => r.ResourceId == request.ResourceId, ct);

        if (resource == null)
        {
            return (false, "Resource not found.", null);
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
        var isAdmin = roles.Contains("Administrator");

        // BR-12: Only uploading teacher or Administrator can update/replace a resource
        if (!isAdmin && resource.UploadedByUserId != userId)
        {
            return (false, "Unauthorized: Only the uploading teacher or an administrator can update this resource.", null);
        }

        if (string.IsNullOrWhiteSpace(request.StoragePath))
        {
            return (false, "Resource storage path cannot be empty.", null);
        }

        if (!IsSafeRelativeStoragePath(request.StoragePath, out _))
        {
            return (false, "Invalid storage path. Rooted paths and directory traversal are not permitted.", null);
        }

        resource.Title = request.Title.Trim();
        resource.Description = request.Description?.Trim();
        resource.FileType = string.IsNullOrWhiteSpace(request.FileType) ? resource.FileType : request.FileType.Trim();
        resource.FileSize = string.IsNullOrWhiteSpace(request.FileSize) ? resource.FileSize : request.FileSize.Trim();
        resource.StoragePath = request.StoragePath.Trim();

        await _dbContext.SaveChangesAsync(ct);

        var actorName = user?.FullName ?? "User";
        var actorRole = roles.FirstOrDefault() ?? "Teacher";

        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: actorName,
            actorRole: actorRole,
            action: "ResourceUpdated",
            category: "Resource",
            entityType: "CourseResource",
            entityId: resource.ResourceId.ToString(),
            target: resource.CourseOffering?.Course?.CourseCode,
            details: $"Updated resource '{resource.Title}'.",
            ct: ct);

        var physicalPath = ResolvePhysicalPath(resource.StoragePath);
        var fileExists = !string.IsNullOrEmpty(physicalPath) && File.Exists(physicalPath);

        var dto = new ResourceDto
        {
            ResourceId = resource.ResourceId,
            OfferingId = resource.OfferingId,
            CourseCode = resource.CourseOffering?.Course?.CourseCode ?? string.Empty,
            Title = resource.Title,
            Description = resource.Description,
            FileType = resource.FileType,
            FileSize = resource.FileSize,
            StoragePath = resource.StoragePath,
            DownloadUrl = $"/Resource/Download?id={resource.ResourceId}",
            FileUrl = $"/Resource/Download?id={resource.ResourceId}",
            FileExists = fileExists,
            UploadedByUserId = resource.UploadedByUserId,
            UploadedByName = actorName,
            UploadedAt = resource.UploadedAt,
            CanEditOrDelete = true
        };

        return (true, "Resource updated successfully.", dto);
    }

    public async Task<(bool Success, string Message)> DeleteResourceAsync(int resourceId, int userId, CancellationToken ct = default)
    {
        var resource = await _dbContext.CourseResources
            .Include(r => r.CourseOffering)
                .ThenInclude(co => co.Course)
            .FirstOrDefaultAsync(r => r.ResourceId == resourceId, ct);

        if (resource == null)
        {
            return (false, "Resource not found.");
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string>();
        var isAdmin = roles.Contains("Administrator");

        // BR-12: Only the uploading teacher or Administrator can delete a resource
        if (!isAdmin && resource.UploadedByUserId != userId)
        {
            return (false, "Unauthorized: Only the uploading teacher or an administrator can delete this resource.");
        }

        var physicalPath = ResolvePhysicalPath(resource.StoragePath);
        var deletedStoragePath = resource.StoragePath;

        _dbContext.CourseResources.Remove(resource);
        await _dbContext.SaveChangesAsync(ct);

        // Ensure replacement/deletion never destroys a file still referenced by another resource record
        var stillReferenced = await _dbContext.CourseResources
            .AnyAsync(r => r.StoragePath == deletedStoragePath, ct);

        if (!stillReferenced && !string.IsNullOrEmpty(physicalPath) && File.Exists(physicalPath))
        {
            try
            {
                File.Delete(physicalPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete physical file {Path} for resource {ResourceId}", physicalPath, resourceId);
            }
        }

        var actorName = user?.FullName ?? "User";
        var actorRole = roles.FirstOrDefault() ?? "Teacher";

        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: actorName,
            actorRole: actorRole,
            action: "ResourceDeleted",
            category: "Resource",
            entityType: "CourseResource",
            entityId: resourceId.ToString(),
            target: resource.CourseOffering?.Course?.CourseCode,
            details: $"Deleted resource '{resource.Title}'.",
            ct: ct);

        return (true, "Resource deleted successfully.");
    }

    private static async Task<(bool IsValid, string? Error)> ValidateFileContentAsync(
        Microsoft.AspNetCore.Http.IFormFile file,
        string extension,
        CancellationToken ct)
    {
        var contentType = (file.ContentType ?? string.Empty).Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(contentType) && contentType != "application/octet-stream")
        {
            var mimeAllowed = extension switch
            {
                ".pdf" => contentType == "application/pdf",
                ".pptx" => contentType == "application/vnd.openxmlformats-officedocument.presentationml.presentation" ||
                           contentType == "application/zip",
                ".zip" => contentType == "application/zip" ||
                          contentType == "application/x-zip-compressed" ||
                          contentType == "multipart/x-zip",
                _ => false
            };

            if (!mimeAllowed)
            {
                return (false, $"File MIME type '{file.ContentType}' does not match extension '{extension}'.");
            }
        }

        byte[] header = new byte[4];
        int bytesRead;
        await using (var stream = file.OpenReadStream())
        {
            bytesRead = await stream.ReadAsync(header.AsMemory(0, 4), ct);
        }

        if (bytesRead < 4)
        {
            return (false, "Uploaded file is too small or corrupted.");
        }

        // Reject Windows PE executables (MZ) regardless of filename
        if (header[0] == 0x4D && header[1] == 0x5A)
        {
            return (false, "Executable files are strictly prohibited.");
        }

        var signatureValid = extension switch
        {
            ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46, // %PDF
            ".pptx" or ".zip" => header[0] == 0x50 && header[1] == 0x4B &&
                                 ((header[2] == 0x03 && header[3] == 0x04) || (header[2] == 0x05 && header[3] == 0x06)), // PK\x03\x04 or PK\x05\x06
            _ => false
        };

        if (!signatureValid)
        {
            return (false, $"Uploaded file content does not match the expected '{extension}' file signature.");
        }

        return (true, null);
    }

    public static string FormatFileSize(long bytes)
    {
        if (bytes >= 1024 * 1024)
        {
            return $"{(bytes / (1024.0 * 1024.0)):F1} MB";
        }
        if (bytes >= 1024)
        {
            return $"{(bytes / 1024.0):F1} KB";
        }
        return $"{bytes} B";
    }

    public static string GetContentType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            ".zip" => "application/zip",
            _ => "application/octet-stream"
        };
    }

    public static string GetSafeDownloadFileName(string title, string fileType, string storagePath)
    {
        var ext = Path.GetExtension(storagePath);
        if (string.IsNullOrWhiteSpace(ext))
        {
            ext = fileType.ToUpperInvariant() switch
            {
                "PDF" => ".pdf",
                "PPTX" => ".pptx",
                "ZIP" => ".zip",
                _ => ".bin"
            };
        }

        var baseName = Path.GetFileNameWithoutExtension(title);
        if (string.IsNullOrWhiteSpace(baseName)) baseName = "course-resource";

        foreach (var c in Path.GetInvalidFileNameChars())
        {
            baseName = baseName.Replace(c, '_');
        }

        return $"{baseName}{ext}";
    }

    private string GetStorageRootWithSeparator()
    {
        var fullRoot = Path.GetFullPath(_storageRoot);
        return fullRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
    }

    public bool IsSafeRelativeStoragePath(string? storagePath, out string normalizedRelativePath)
    {
        normalizedRelativePath = string.Empty;
        if (string.IsNullOrWhiteSpace(storagePath)) return false;

        var trimmed = storagePath.Trim();

        // Reject UNC paths (\\server\share or //server/share) and drive-qualified paths (C:\... or C:foo)
        if (trimmed.StartsWith("\\\\", StringComparison.Ordinal) ||
            trimmed.StartsWith("//", StringComparison.Ordinal) ||
            (trimmed.Length >= 2 && trimmed[1] == ':'))
        {
            return false;
        }

        // Allow legacy virtual relative paths like "/uploads/..." by stripping leading '/' or '\',
        // while strictly confining the resolved path inside _storageRootWithSep.
        var cleaned = trimmed.TrimStart('/', '\\');
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return false;
        }

        var segments = cleaned.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(s => s == "." || s == ".."))
        {
            return false;
        }

        var storageRootWithSep = GetStorageRootWithSeparator();
        var fullPath = Path.GetFullPath(Path.Combine(_storageRoot, cleaned));
        if (!fullPath.StartsWith(storageRootWithSep, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        normalizedRelativePath = cleaned.Replace('\\', '/');
        return true;
    }

    public string? ResolvePhysicalPath(string storagePath)
    {
        if (!IsSafeRelativeStoragePath(storagePath, out var normalized))
        {
            return null;
        }

        var fullPath = Path.GetFullPath(Path.Combine(_storageRoot, normalized));
        return File.Exists(fullPath) ? fullPath : null;
    }

    public async Task<(bool Success, string Message, string? FilePath, string? ContentType, string? DownloadName)> GetResourceFileForDownloadAsync(
        int resourceId,
        int userId,
        CancellationToken ct = default)
    {
        var resource = await _dbContext.CourseResources
            .Include(r => r.CourseOffering).ThenInclude(co => co.Course)
            .FirstOrDefaultAsync(r => r.ResourceId == resourceId, ct);

        if (resource == null)
        {
            return (false, "Resource not found.", null, null, null);
        }

        var canAccess = await _courseAccessService.CanUserAccessOfferingAsync(userId, resource.OfferingId, ct);
        if (!canAccess)
        {
            throw new UnauthorizedAccessException("You are not authorized to download resources for this course offering.");
        }

        var physicalPath = ResolvePhysicalPath(resource.StoragePath);
        if (string.IsNullOrEmpty(physicalPath) || !File.Exists(physicalPath))
        {
            return (false, "The requested resource file is unavailable on the server.", null, null, null);
        }

        var extension = Path.GetExtension(physicalPath);
        var contentType = GetContentType(extension);
        var downloadName = GetSafeDownloadFileName(resource.Title, resource.FileType, physicalPath);

        return (true, "Success", physicalPath, contentType, downloadName);
    }
}
