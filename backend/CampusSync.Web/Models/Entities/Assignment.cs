namespace CampusSync.Web.Models.Entities;

public class Assignment
{
    public int AssignmentId { get; set; }
    public int OfferingId { get; set; }
    public int TeacherId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime Deadline { get; set; }
    public decimal MaxMarks { get; set; } = 20.00m;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public CourseOffering CourseOffering { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
    public ICollection<AssignmentExtension> Extensions { get; set; } = new List<AssignmentExtension>();
    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
}
