using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Services;

public class AssignmentSubmissionService : IAssignmentSubmissionService
{
    private static readonly string[] DefaultAllowedExtensions =
    [
        ".pdf", ".docx", ".pptx", ".xlsx", ".zip", ".txt", ".c", ".cpp", ".h", ".java", ".py", ".cs"
    ];

    private static readonly HashSet<string> DangerousExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".dll", ".bat", ".cmd", ".ps1", ".sh", ".msi", ".vbs", ".js", ".jse", ".wsf",
        ".php", ".aspx", ".jsp", ".html", ".htm", ".svg", ".scr", ".com", ".pif", ".jar"
    };

    private static readonly HashSet<string> TextSourceExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".c", ".cpp", ".h", ".java", ".py", ".cs"
    };

    private readonly CampusSyncDbContext _dbContext;
    private readonly ICourseAccessService _courseAccessService;
    private readonly INotificationService _notificationService;
    private readonly IAuditService _auditService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AssignmentSubmissionService> _logger;
    private readonly string _storageRoot;
    private readonly long _maxFileSizeBytes;
    private readonly HashSet<string> _allowedExtensions;

    public AssignmentSubmissionService(
        CampusSyncDbContext dbContext,
        ICourseAccessService courseAccessService,
        INotificationService notificationService,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        ILogger<AssignmentSubmissionService> logger,
        IWebHostEnvironment? environment = null,
        IConfiguration? configuration = null)
    {
        _dbContext = dbContext;
        _courseAccessService = courseAccessService;
        _notificationService = notificationService;
        _auditService = auditService;
        _userManager = userManager;
        _logger = logger;

        var configuredPath = configuration?["CampusSync:SubmissionUploads:StoragePath"] ?? "App_Data/Submissions";
        var contentRoot = environment?.ContentRootPath ?? AppContext.BaseDirectory;
        _storageRoot = Path.IsPathRooted(configuredPath)
            ? Path.GetFullPath(configuredPath)
            : Path.GetFullPath(Path.Combine(contentRoot, configuredPath));

        if (!Directory.Exists(_storageRoot))
        {
            Directory.CreateDirectory(_storageRoot);
        }

        _maxFileSizeBytes = configuration?.GetValue<long?>("CampusSync:SubmissionUploads:MaxFileSizeBytes") ?? (15L * 1024 * 1024);
        if (_maxFileSizeBytes <= 0)
        {
            _maxFileSizeBytes = 15L * 1024 * 1024;
        }

        var configuredExts = configuration?
            .GetSection("CampusSync:SubmissionUploads:AllowedExtensions")
            .GetChildren()
            .Select(c => c.Value?.Trim().ToLowerInvariant())
            .Where(v => !string.IsNullOrWhiteSpace(v) && v!.StartsWith('.'))
            .Cast<string>()
            .ToList();

        _allowedExtensions = configuredExts != null && configuredExts.Count > 0
            ? new HashSet<string>(configuredExts, StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(DefaultAllowedExtensions, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<(bool Success, string Message, AssignmentSubmissionDto? Submission)> SubmitAssignmentAsync(
        SubmitAssignmentRequest request,
        int userId,
        DateTime? submissionTimeUtc = null,
        CancellationToken ct = default)
    {
        var student = await _dbContext.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId, ct);

        if (student == null)
        {
            return (false, "Only enrolled students can submit assignments.", null);
        }

        var assignment = await _dbContext.Assignments
            .Include(a => a.CourseOffering)
                .ThenInclude(co => co.Course)
            .Include(a => a.CourseOffering)
                .ThenInclude(co => co.Semester)
            .FirstOrDefaultAsync(a => a.AssignmentId == request.AssignmentId, ct);

        if (assignment == null)
        {
            return (false, "Assignment not found.", null);
        }

        if (!assignment.CourseOffering.IsActive || assignment.CourseOffering.Semester?.IsActive != true)
        {
            return (false, "Submissions are closed for inactive offerings or semesters (BR-14).", null);
        }

        if (request.File == null && !IsSafeAttachmentPath(request.AttachmentPath))
        {
            return (false, "Invalid attachment path or unsupported URI scheme.", null);
        }

        // Validate enrollment (BR-09)
        var isEnrolled = await _dbContext.CourseEnrollments
            .AnyAsync(ce => ce.OfferingId == assignment.OfferingId && ce.StudentId == student.StudentId && ce.Status == "Enrolled", ct);

        if (!isEnrolled)
        {
            return (false, "You are not enrolled in the course offering for this assignment.", null);
        }

        var submissionTime = submissionTimeUtc ?? DateTime.UtcNow;

        // BR-11: Deadline & Extension validation
        int? extensionId = null;
        var isLate = false;

        if (submissionTime > assignment.Deadline)
        {
            var extension = await _dbContext.AssignmentExtensions
                .FirstOrDefaultAsync(ae => ae.AssignmentId == request.AssignmentId && ae.StudentId == student.StudentId, ct);

            if (extension == null || submissionTime > extension.ExtendedDeadline)
            {
                return (false, "Submission rejected: The assignment deadline has passed and you do not have a valid extension.", null);
            }

            // Valid extension granted
            extensionId = extension.ExtensionId;
            isLate = false;
        }

        string? newStoredRelativePath = null;
        string? newStoredPhysicalPath = null;

        if (request.File != null)
        {
            var (isValidFile, validationErr, safeOriginalFileName) = await ValidateSubmissionFileAsync(request.File, ct);
            if (!isValidFile)
            {
                return (false, validationErr ?? "Uploaded submission file failed security validation.", null);
            }

            // Malware scanning integration point: no AV scanner is configured in local deployment.

            var relativePath = Path.Combine(
                "submissions",
                request.AssignmentId.ToString(),
                student.StudentId.ToString(),
                $"{Guid.NewGuid():N}_{safeOriginalFileName}").Replace('\\', '/');

            var fullPath = Path.GetFullPath(Path.Combine(_storageRoot, relativePath));
            if (!fullPath.StartsWith(GetStorageRootWithSeparator(), StringComparison.OrdinalIgnoreCase))
            {
                return (false, "Invalid submission storage path.", null);
            }

            var directoryPath = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directoryPath) && !Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            try
            {
                await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await request.File.CopyToAsync(fs, ct);
                }
                newStoredRelativePath = relativePath;
                newStoredPhysicalPath = fullPath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to write submission attachment to {Path}", fullPath);
                return (false, "Failed to store submission file on the server. No submission was recorded.", null);
            }
        }

        // Upsert submission (UQ_AssignmentSubmissions_Assignment_Student)
        var existingSubmission = await _dbContext.AssignmentSubmissions
            .FirstOrDefaultAsync(asub => asub.AssignmentId == request.AssignmentId && asub.StudentId == student.StudentId, ct);

        string? oldStoredRelativePath = null;

        if (existingSubmission != null)
        {
            if (newStoredRelativePath != null && IsStoredSubmissionPath(existingSubmission.AttachmentPath))
            {
                oldStoredRelativePath = existingSubmission.AttachmentPath;
            }

            existingSubmission.SubmittedAt = submissionTime;
            existingSubmission.ContentNotes = request.ContentNotes?.Trim();
            existingSubmission.AttachmentPath = newStoredRelativePath ?? request.AttachmentPath?.Trim() ?? existingSubmission.AttachmentPath;
            existingSubmission.ExtensionId = extensionId;
            existingSubmission.IsLate = isLate;
            existingSubmission.Status = "Submitted";
            existingSubmission.MarksAwarded = null;
            existingSubmission.Feedback = null;
        }
        else
        {
            var submission = new AssignmentSubmission
            {
                AssignmentId = request.AssignmentId,
                StudentId = student.StudentId,
                SubmittedAt = submissionTime,
                ContentNotes = request.ContentNotes?.Trim(),
                AttachmentPath = newStoredRelativePath ?? request.AttachmentPath?.Trim(),
                ExtensionId = extensionId,
                IsLate = isLate,
                Status = "Submitted"
            };
            _dbContext.AssignmentSubmissions.Add(submission);
        }

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException dbEx) when (dbEx.InnerException is SqlException { Number: 2601 or 2627 })
        {
            CleanupPhysicalFile(newStoredPhysicalPath);
            _dbContext.ChangeTracker.Clear();
            return (false, "A concurrent submission for this assignment was already received. Please refresh and verify your submission.", null);
        }
        catch
        {
            CleanupPhysicalFile(newStoredPhysicalPath);
            throw;
        }

        // Delete old stored file ONLY after DB commit succeeds and if no other row references it
        if (!string.IsNullOrEmpty(oldStoredRelativePath) &&
            !string.Equals(oldStoredRelativePath, newStoredRelativePath, StringComparison.OrdinalIgnoreCase))
        {
            var stillReferenced = await _dbContext.AssignmentSubmissions
                .AsNoTracking()
                .AnyAsync(s => s.AttachmentPath == oldStoredRelativePath, ct);
            if (!stillReferenced)
            {
                CleanupPhysicalFile(ResolveStoredPhysicalPath(oldStoredRelativePath));
            }
        }

        var savedSubmission = await _dbContext.AssignmentSubmissions
            .Include(asub => asub.Student)
                .ThenInclude(s => s.User)
            .FirstAsync(asub => asub.AssignmentId == request.AssignmentId && asub.StudentId == student.StudentId, ct);

        // Audit Log
        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: student.User.FullName ?? "Student",
            actorRole: "Student",
            action: "AssignmentSubmitted",
            category: "Assignment",
            entityType: "AssignmentSubmission",
            entityId: savedSubmission.SubmissionId.ToString(),
            target: $"{assignment.CourseOffering.Course.CourseCode} - {assignment.Title}",
            details: $"Submitted assignment at {submissionTime:yyyy-MM-dd HH:mm:ss} UTC" + (extensionId.HasValue ? " (with approved extension)." : "."),
            ct: ct);

        // Confirmation notification to student
        await _notificationService.CreateNotificationAsync(
            userId: userId,
            title: $"Submission Received: {assignment.Title}",
            message: $"Your submission for '{assignment.Title}' ({assignment.CourseOffering.Course.CourseCode}) was received successfully at {submissionTime:yyyy-MM-dd HH:mm} UTC.",
            type: "success",
            category: "Assignment",
            relatedEntityType: "AssignmentSubmission",
            relatedEntityId: savedSubmission.SubmissionId.ToString(),
            ct: ct);

        var dto = MapToDto(savedSubmission, assignment.Title, student.User.FullName ?? "Student", student.StudentIdNumber);

        return (true, "Assignment submitted successfully.", dto);
    }

    public async Task<AssignmentSubmissionDto?> GetStudentSubmissionAsync(int assignmentId, int userId, CancellationToken ct = default)
    {
        var student = await _dbContext.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.UserId == userId, ct);

        if (student == null) return null;

        var submission = await _dbContext.AssignmentSubmissions
            .Include(asub => asub.Assignment)
            .Include(asub => asub.Student)
                .ThenInclude(s => s.User)
            .FirstOrDefaultAsync(asub => asub.AssignmentId == assignmentId && asub.StudentId == student.StudentId, ct);

        if (submission == null) return null;

        return MapToDto(submission, submission.Assignment?.Title ?? string.Empty, submission.Student.User.FullName ?? "Student", submission.Student.StudentIdNumber);
    }

    public async Task<List<AssignmentSubmissionDto>> GetAllSubmissionsForAssignmentAsync(int assignmentId, int userId, CancellationToken ct = default)
    {
        var assignment = await _dbContext.Assignments.FindAsync(new object[] { assignmentId }, ct);
        if (assignment == null) return new List<AssignmentSubmissionDto>();

        var canManage = await _courseAccessService.CanUserManageOfferingAsync(userId, assignment.OfferingId, ct);
        if (!canManage)
        {
            throw new UnauthorizedAccessException("Unauthorized: Only the assigned teacher or an administrator can view all assignment submissions.");
        }

        var submissions = await _dbContext.AssignmentSubmissions
            .Include(asub => asub.Assignment)
            .Include(asub => asub.Student)
                .ThenInclude(s => s.User)
            .Where(asub => asub.AssignmentId == assignmentId)
            .OrderByDescending(asub => asub.SubmittedAt)
            .ToListAsync(ct);

        return submissions.Select(s => MapToDto(s, s.Assignment?.Title ?? string.Empty, s.Student.User.FullName ?? "Student", s.Student.StudentIdNumber)).ToList();
    }

    public async Task<(bool Success, string Message, AssignmentSubmissionDto? Submission)> GradeSubmissionAsync(
        GradeSubmissionRequest request,
        int userId,
        CancellationToken ct = default)
    {
        var submission = await _dbContext.AssignmentSubmissions
            .Include(s => s.Assignment)
                .ThenInclude(a => a.CourseOffering)
                    .ThenInclude(co => co.Course)
            .Include(s => s.Student)
                .ThenInclude(st => st.User)
            .FirstOrDefaultAsync(s => s.SubmissionId == request.SubmissionId, ct);

        if (submission == null)
        {
            return (false, "Submission not found.", null);
        }

        var canManage = await _courseAccessService.CanUserManageOfferingAsync(userId, submission.Assignment.OfferingId, ct);
        if (!canManage)
        {
            return (false, "Unauthorized: Only the assigned teacher or an administrator can grade submissions.", null);
        }

        if (request.MarksAwarded < 0 || request.MarksAwarded > submission.Assignment.MaxMarks)
        {
            return (false, $"Marks awarded must be between 0 and {submission.Assignment.MaxMarks}.", null);
        }

        submission.MarksAwarded = request.MarksAwarded;
        submission.Feedback = request.Feedback?.Trim();
        submission.Status = "Graded";

        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            _dbContext.ChangeTracker.Clear();
            return (false, "Unable to save grade due to a database conflict. Please refresh and try again.", null);
        }

        var grader = await _dbContext.Users.FindAsync(new object[] { userId }, ct);
        var roles = grader != null ? await _userManager.GetRolesAsync(grader) : new List<string>();
        var actorRole = roles.FirstOrDefault() ?? "Teacher";

        await _auditService.LogEventAsync(
            actorUserId: userId,
            actorName: grader?.FullName ?? "Instructor",
            actorRole: actorRole,
            action: "AssignmentGraded",
            category: "Assignment",
            entityType: "AssignmentSubmission",
            entityId: submission.SubmissionId.ToString(),
            target: $"{submission.Assignment.CourseOffering.Course.CourseCode} - {submission.Student.StudentIdNumber}",
            details: $"Graded '{submission.Assignment.Title}' with {request.MarksAwarded}/{submission.Assignment.MaxMarks}.",
            ct: ct);

        await _notificationService.CreateNotificationAsync(
            userId: submission.Student.UserId,
            title: $"Assignment Graded: {submission.Assignment.Title}",
            message: $"Your submission for '{submission.Assignment.Title}' ({submission.Assignment.CourseOffering.Course.CourseCode}) was graded: {request.MarksAwarded}/{submission.Assignment.MaxMarks}.",
            type: "success",
            category: "Assignment",
            relatedEntityType: "AssignmentSubmission",
            relatedEntityId: submission.SubmissionId.ToString(),
            ct: ct);

        return (true, "Submission graded successfully.", MapToDto(submission, submission.Assignment.Title, submission.Student.User.FullName ?? "Student", submission.Student.StudentIdNumber));
    }

    public async Task<(bool Success, string Message, string? FilePath, string? ContentType, string? DownloadName)> GetSubmissionFileForDownloadAsync(
        int submissionId,
        int userId,
        CancellationToken ct = default)
    {
        const string deniedMsg = "Submission file not found or access denied.";

        var submission = await _dbContext.AssignmentSubmissions
            .AsNoTracking()
            .Include(s => s.Assignment)
            .Include(s => s.Student)
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId, ct);

        if (submission == null || !IsStoredSubmissionPath(submission.AttachmentPath))
        {
            return (false, deniedMsg, null, null, null);
        }

        var isOwner = submission.Student.UserId == userId;
        var canManage = isOwner || await _courseAccessService.CanUserManageOfferingAsync(userId, submission.Assignment.OfferingId, ct);
        if (!canManage)
        {
            return (false, deniedMsg, null, null, null);
        }

        var physicalPath = ResolveStoredPhysicalPath(submission.AttachmentPath);
        if (string.IsNullOrEmpty(physicalPath) || !File.Exists(physicalPath))
        {
            return (false, deniedMsg, null, null, null);
        }

        var ext = Path.GetExtension(physicalPath).ToLowerInvariant();
        var contentType = GetContentType(ext);
        var downloadName = ExtractOriginalFileName(submission.AttachmentPath) ?? $"submission-{submissionId}{ext}";
        return (true, "Success", physicalPath, contentType, downloadName);
    }

    private AssignmentSubmissionDto MapToDto(AssignmentSubmission s, string assignmentTitle, string studentName, string studentIdNumber)
    {
        var hasStored = IsStoredSubmissionPath(s.AttachmentPath);
        return new AssignmentSubmissionDto
        {
            SubmissionId = s.SubmissionId,
            AssignmentId = s.AssignmentId,
            AssignmentTitle = assignmentTitle,
            StudentId = s.StudentId,
            StudentName = studentName,
            StudentIdNumber = studentIdNumber,
            SubmittedAt = s.SubmittedAt,
            ContentNotes = s.ContentNotes,
            AttachmentPath = hasStored ? $"/AssignmentSubmission/Download?submissionId={s.SubmissionId}" : s.AttachmentPath,
            AttachmentFileName = hasStored ? ExtractOriginalFileName(s.AttachmentPath) : null,
            HasStoredFile = hasStored,
            DownloadUrl = hasStored ? $"/AssignmentSubmission/Download?submissionId={s.SubmissionId}" : null,
            IsLate = s.IsLate,
            ExtensionId = s.ExtensionId,
            MarksAwarded = s.MarksAwarded,
            Feedback = s.Feedback,
            Status = s.Status
        };
    }

    private string GetStorageRootWithSeparator()
    {
        var fullRoot = Path.GetFullPath(_storageRoot);
        return fullRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
    }

    private static bool IsStoredSubmissionPath(string? attachmentPath) =>
        !string.IsNullOrWhiteSpace(attachmentPath) &&
        attachmentPath.StartsWith("submissions/", StringComparison.OrdinalIgnoreCase);

    private string? ResolveStoredPhysicalPath(string? storedRelativePath)
    {
        if (!IsStoredSubmissionPath(storedRelativePath)) return null;
        var cleaned = storedRelativePath!.Trim();
        var segments = cleaned.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 4 || segments.Any(s => s == "." || s == "..")) return null;

        var fullPath = Path.GetFullPath(Path.Combine(_storageRoot, cleaned));
        return fullPath.StartsWith(GetStorageRootWithSeparator(), StringComparison.OrdinalIgnoreCase) ? fullPath : null;
    }

    private static string? ExtractOriginalFileName(string? storedRelativePath)
    {
        if (!IsStoredSubmissionPath(storedRelativePath)) return null;
        var fileName = Path.GetFileName(storedRelativePath!);
        var underscore = fileName.IndexOf('_');
        return underscore > 0 && underscore < fileName.Length - 1 ? fileName[(underscore + 1)..] : fileName;
    }

    private void CleanupPhysicalFile(string? physicalPath)
    {
        if (string.IsNullOrWhiteSpace(physicalPath)) return;
        try
        {
            if (File.Exists(physicalPath)) File.Delete(physicalPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to clean up submission file {Path}", physicalPath);
        }
    }

    private async Task<(bool IsValid, string? Error, string SafeFileName)> ValidateSubmissionFileAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0)
        {
            return (false, "Cannot upload an empty submission file.", string.Empty);
        }

        if (file.Length > _maxFileSizeBytes)
        {
            var maxMb = _maxFileSizeBytes / (1024.0 * 1024.0);
            return (false, $"Submission file exceeds the maximum allowed size ({maxMb:F0} MB).", string.Empty);
        }

        var rawName = file.FileName ?? string.Empty;
        if (rawName.Contains('\0'))
        {
            return (false, "Invalid filename detected.", string.Empty);
        }

        var baseFileName = Path.GetFileName(rawName.Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(baseFileName))
        {
            return (false, "Invalid submission filename.", string.Empty);
        }

        var extension = Path.GetExtension(baseFileName).ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(extension) || !_allowedExtensions.Contains(extension))
        {
            return (false, $"Unsupported file type '{extension}'. Allowed formats: {string.Join(", ", _allowedExtensions.OrderBy(e => e))}.", string.Empty);
        }

        // Prevent double-extension tricks such as report.exe.pdf or payload.ps1.txt
        var nameWithoutExt = Path.GetFileNameWithoutExtension(baseFileName);
        var innerExt = Path.GetExtension(nameWithoutExt);
        if (!string.IsNullOrWhiteSpace(innerExt) && DangerousExtensions.Contains(innerExt))
        {
            return (false, "Double-extension executable filenames are not permitted.", string.Empty);
        }

        // Validate declared ContentType when present and not generic octet-stream
        var contentType = (file.ContentType ?? string.Empty).Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(contentType) && contentType != "application/octet-stream")
        {
            var mimeValid = extension switch
            {
                ".pdf" => contentType == "application/pdf",
                ".docx" => contentType == "application/vnd.openxmlformats-officedocument.wordprocessingml.document" || contentType == "application/zip",
                ".pptx" => contentType == "application/vnd.openxmlformats-officedocument.presentationml.presentation" || contentType == "application/zip",
                ".xlsx" => contentType == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" || contentType == "application/zip",
                ".zip" => contentType == "application/zip" || contentType == "application/x-zip-compressed" || contentType == "multipart/x-zip",
                _ => contentType.StartsWith("text/", StringComparison.Ordinal) || contentType == "application/json" || contentType == "application/xml"
            };

            if (!mimeValid)
            {
                return (false, $"Declared MIME type '{file.ContentType}' does not match '{extension}'.", string.Empty);
            }
        }

        // Content / signature validation
        await using var stream = file.OpenReadStream();
        var probeLen = (int)Math.Min(65536, file.Length);
        var buffer = new byte[probeLen];
        var totalRead = 0;
        while (totalRead < probeLen)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(totalRead, probeLen - totalRead), ct);
            if (read == 0) break;
            totalRead += read;
        }

        if (totalRead >= 2 && buffer[0] == 0x4D && buffer[1] == 0x5A) // MZ executable
        {
            return (false, "Executable files are strictly prohibited.", string.Empty);
        }
        if (totalRead >= 4 && buffer[0] == 0x7F && buffer[1] == 0x45 && buffer[2] == 0x4C && buffer[3] == 0x46) // ELF
        {
            return (false, "Executable binaries are strictly prohibited.", string.Empty);
        }

        if (extension == ".pdf")
        {
            if (totalRead < 4 || buffer[0] != 0x25 || buffer[1] != 0x50 || buffer[2] != 0x44 || buffer[3] != 0x46)
            {
                return (false, "File content does not match a valid PDF signature (%PDF).", string.Empty);
            }
        }
        else if (extension is ".docx" or ".pptx" or ".xlsx")
        {
            if (totalRead < 4 || buffer[0] != 0x50 || buffer[1] != 0x4B || buffer[2] != 0x03 || buffer[3] != 0x04)
            {
                return (false, $"File content is not a valid Open XML ({extension}) package.", string.Empty);
            }

            stream.Position = 0;
            try
            {
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
                var hasContentTypes = archive.Entries.Any(e => string.Equals(e.FullName, "[Content_Types].xml", StringComparison.OrdinalIgnoreCase));
                var expectedPrefix = extension switch
                {
                    ".docx" => "word/",
                    ".pptx" => "ppt/",
                    ".xlsx" => "xl/",
                    _ => string.Empty
                };
                var hasPartDir = archive.Entries.Any(e => e.FullName.StartsWith(expectedPrefix, StringComparison.OrdinalIgnoreCase));
                if (!hasContentTypes || !hasPartDir)
                {
                    return (false, $"Archive structure does not match a valid '{extension}' Office document.", string.Empty);
                }
            }
            catch
            {
                return (false, $"Uploaded '{extension}' document is corrupted or invalid.", string.Empty);
            }
        }
        else if (extension == ".zip")
        {
            if (totalRead < 4 || buffer[0] != 0x50 || buffer[1] != 0x4B ||
                !((buffer[2] == 0x03 && buffer[3] == 0x04) || (buffer[2] == 0x05 && buffer[3] == 0x06)))
            {
                return (false, "File content does not match a valid ZIP signature.", string.Empty);
            }

            stream.Position = 0;
            try
            {
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
                if (archive.Entries.Any(e => DangerousExtensions.Contains(Path.GetExtension(e.FullName))))
                {
                    return (false, "ZIP archive contains prohibited executable or script files.", string.Empty);
                }
            }
            catch
            {
                return (false, "Uploaded ZIP archive is corrupted or invalid.", string.Empty);
            }
        }
        else if (TextSourceExtensions.Contains(extension))
        {
            for (var i = 0; i < totalRead; i++)
            {
                if (buffer[i] == 0x00)
                {
                    return (false, $"Binary content is not permitted in '{extension}' source/text files.", string.Empty);
                }
            }
        }

        var cleanStem = Regex.Replace(nameWithoutExt, @"[^A-Za-z0-9._-]+", "_").Trim('_', '.');
        if (string.IsNullOrWhiteSpace(cleanStem)) cleanStem = "submission";
        if (cleanStem.Length > 64) cleanStem = cleanStem[..64];
        return (true, null, $"{cleanStem}{extension}");
    }

    private static string GetContentType(string extension) => extension switch
    {
        ".pdf" => "application/pdf",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".zip" => "application/zip",
        ".txt" or ".c" or ".cpp" or ".h" or ".java" or ".py" or ".cs" => "text/plain; charset=utf-8",
        _ => "application/octet-stream"
    };

    private static bool IsSafeAttachmentPath(string? attachmentPath)
    {
        if (string.IsNullOrWhiteSpace(attachmentPath)) return true;
        var trimmed = attachmentPath.Trim();
        if (trimmed.Contains("..", StringComparison.Ordinal)) return false;
        if (trimmed.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("vbscript:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        return true;
    }
}
