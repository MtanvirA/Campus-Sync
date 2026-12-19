namespace CampusSync.Web.Models.Entities;

public class AssignmentSubmission
{
    public int SubmissionId { get; set; }
    public int AssignmentId { get; set; }
    public int StudentId { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public string? ContentNotes { get; set; }
    public string? AttachmentPath { get; set; }
    public bool IsLate { get; set; }
    public int? ExtensionId { get; set; }
    public decimal? MarksAwarded { get; set; }
    public string? Feedback { get; set; }
    public string Status { get; set; } = "Submitted";

    // Navigation properties
    public Assignment Assignment { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public AssignmentExtension? Extension { get; set; }
}
