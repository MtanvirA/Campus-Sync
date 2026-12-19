namespace CampusSync.Web.Models.Entities;

public class Notice
{
    public int NoticeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string AudienceScope { get; set; } = "All";
    public int? DepartmentId { get; set; }
    public int? SemesterId { get; set; }
    public int? SectionId { get; set; }
    public int AuthorUserId { get; set; }
    public string AuthorRole { get; set; } = "teacher";
    public DateTime PublishedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public Department? Department { get; set; }
    public Semester? Semester { get; set; }
    public Section? Section { get; set; }
    public ApplicationUser AuthorUser { get; set; } = null!;
}
