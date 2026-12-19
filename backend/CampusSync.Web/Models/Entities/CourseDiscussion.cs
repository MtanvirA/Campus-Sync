namespace CampusSync.Web.Models.Entities;

public class CourseDiscussion
{
    public int DiscussionId { get; set; }
    public int OfferingId { get; set; }
    public int? ParentDiscussionId { get; set; }
    public int AuthorUserId { get; set; }
    public string AuthorRole { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsHidden { get; set; } = false;
    public int? HiddenByUserId { get; set; }
    public string? HiddenReason { get; set; }
    public DateTime? HiddenAt { get; set; }

    // Navigation properties
    public CourseOffering CourseOffering { get; set; } = null!;
    public CourseDiscussion? ParentDiscussion { get; set; }
    public ICollection<CourseDiscussion> Replies { get; set; } = new List<CourseDiscussion>();
    public ApplicationUser AuthorUser { get; set; } = null!;
    public ApplicationUser? HiddenByUser { get; set; }
}
