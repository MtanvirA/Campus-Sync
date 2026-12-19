using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CampusSync.Web.ViewModels;

public class CourseWorkspaceViewModel
{
    public int OfferingId { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public string CourseType { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public byte SemesterNumber { get; set; }
    public string Batch { get; set; } = string.Empty;
    public int SectionId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public int PrimaryTeacherId { get; set; }
    public string PrimaryTeacherName { get; set; } = string.Empty;
    public string? TeacherOfficeRoom { get; set; }
    public bool UserIsTeacher { get; set; }
    public bool UserIsStudent { get; set; }
    public bool UserIsCR { get; set; }
    public bool UserIsAdmin { get; set; }

    public List<ResourceDto> Resources { get; set; } = new();
    public List<NoticeDto> Notices { get; set; } = new();
    public List<AssignmentDto> Assignments { get; set; } = new();
}

public class MyCourseItemDto
{
    public int OfferingId { get; set; }
    public int CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public string CourseType { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string SectionName { get; set; } = string.Empty;
    public string TeacherName { get; set; } = string.Empty;
    public string RoleContext { get; set; } = string.Empty; // "Enrolled", "PrimaryTeacher", "SectionCR", "Admin"
    public int ActiveAssignmentsCount { get; set; }
    public int ResourcesCount { get; set; }
}

public class ResourceDto
{
    public int ResourceId { get; set; }
    public int OfferingId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileType { get; set; } = "PDF";
    public string FileSize { get; set; } = "1.5 MB";
    public string StoragePath { get; set; } = string.Empty;
    public string DownloadUrl { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public bool FileExists { get; set; } = true;
    public int UploadedByUserId { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    public bool CanEditOrDelete { get; set; }
}

public class CreateResourceRequest
{
    [Required]
    public int OfferingId { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(20)]
    public string FileType { get; set; } = "PDF";

    [StringLength(30)]
    public string FileSize { get; set; } = "1.5 MB";

    [StringLength(500)]
    public string StoragePath { get; set; } = string.Empty;

    public IFormFile? File { get; set; }
}

public class UpdateResourceRequest
{
    [Required]
    public int ResourceId { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(20)]
    public string FileType { get; set; } = "PDF";

    [StringLength(30)]
    public string FileSize { get; set; } = "1.5 MB";

    [Required, StringLength(500)]
    public string StoragePath { get; set; } = string.Empty;
}

public class NoticeDto
{
    public int NoticeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string AudienceScope { get; set; } = "All"; // All, Department, Semester, Section
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? SemesterId { get; set; }
    public string? SemesterBatch { get; set; }
    public int? SectionId { get; set; }
    public string? SectionName { get; set; }
    public int AuthorUserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorRole { get; set; } = "teacher";
    public DateTime PublishedAt { get; set; }
    public bool IsActive { get; set; }
    public bool CanEditOrDelete { get; set; }
}

public class CreateNoticeRequest
{
    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    [Required]
    public string AudienceScope { get; set; } = "Section"; // 'All', 'Department', 'Semester', 'Section'

    public int? DepartmentId { get; set; }
    public int? SemesterId { get; set; }
    public int? SectionId { get; set; }
}

public class AssignmentDto
{
    public int AssignmentId { get; set; }
    public int OfferingId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int TeacherId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime Deadline { get; set; }
    public decimal MaxMarks { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsPastDeadline { get; set; }
    public bool HasApprovedExtension { get; set; }
    public DateTime EffectiveDeadline { get; set; }
    public string? ExtensionReason { get; set; }
    public bool HasSubmitted { get; set; }
    public string? SubmissionStatus { get; set; }
    public decimal? MarksAwarded { get; set; }
    public int SubmissionsCount { get; set; }
}

public class CreateAssignmentRequest
{
    [Required]
    public int OfferingId { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required]
    public DateTime Deadline { get; set; }

    [Range(1.0, 1000.0)]
    public decimal MaxMarks { get; set; } = 20.00m;
}

public class GrantExtensionRequest
{
    [Required]
    public int AssignmentId { get; set; }

    [Required]
    public int StudentId { get; set; }

    [Required]
    public DateTime ExtendedDeadline { get; set; }

    [Required, StringLength(255, MinimumLength = 3)]
    public string Reason { get; set; } = string.Empty;
}

public class SubmitAssignmentRequest
{
    [Required]
    public int AssignmentId { get; set; }

    [StringLength(2000)]
    public string? ContentNotes { get; set; }

    [StringLength(500)]
    public string? AttachmentPath { get; set; }

    public Microsoft.AspNetCore.Http.IFormFile? File { get; set; }
}

public class GradeSubmissionRequest
{
    [Required]
    public int SubmissionId { get; set; }

    [Range(0.0, 1000.0)]
    public decimal MarksAwarded { get; set; }

    [StringLength(2000)]
    public string? Feedback { get; set; }
}

public class AssignmentSubmissionDto
{
    public int SubmissionId { get; set; }
    public int AssignmentId { get; set; }
    public string AssignmentTitle { get; set; } = string.Empty;
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentIdNumber { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string? ContentNotes { get; set; }
    public string? AttachmentPath { get; set; }
    public string? AttachmentFileName { get; set; }
    public bool HasStoredFile { get; set; }
    public string? DownloadUrl { get; set; }
    public bool IsLate { get; set; }
    public int? ExtensionId { get; set; }
    public decimal? MarksAwarded { get; set; }
    public string? Feedback { get; set; }
    public string Status { get; set; } = "Submitted";
}

public class EligibleExtensionStudentDto
{
    public int StudentId { get; set; }
    public string StudentIdNumber { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string? StudentEmail { get; set; }
    public bool HasApprovedExtension { get; set; }
    public DateTime? ExtendedDeadline { get; set; }
    public string? ExtensionReason { get; set; }
}

public class CourseDiscussionDto
{
    public int DiscussionId { get; set; }
    public int OfferingId { get; set; }
    public int? ParentDiscussionId { get; set; }
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public int AuthorUserId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string AuthorRole { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsHidden { get; set; }
    public string? HiddenReason { get; set; }
    public DateTime? HiddenAt { get; set; }
    public bool CanModerate { get; set; }
    public List<CourseDiscussionDto> Replies { get; set; } = new();
}

public class CreateDiscussionThreadRequest
{
    [Required]
    public int OfferingId { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(3000, MinimumLength = 2)]
    public string Content { get; set; } = string.Empty;
}

public class CreateDiscussionReplyRequest
{
    [Required]
    public int OfferingId { get; set; }

    [Required]
    public int ParentDiscussionId { get; set; }

    [Required, StringLength(3000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}

public class ModerateDiscussionRequest
{
    [Required]
    public int DiscussionId { get; set; }

    [StringLength(500)]
    public string? Reason { get; set; }
}

