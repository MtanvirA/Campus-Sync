namespace CampusSync.Web.Models.Entities;

public class AssignmentExtension
{
    public int ExtensionId { get; set; }
    public int AssignmentId { get; set; }
    public int StudentId { get; set; }
    public int GrantedByTeacherId { get; set; }
    public DateTime ExtendedDeadline { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Assignment Assignment { get; set; } = null!;
    public Student Student { get; set; } = null!;
    public Teacher GrantedByTeacher { get; set; } = null!;
    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
}
