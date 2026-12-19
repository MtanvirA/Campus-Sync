namespace CampusSync.Web.Models.Entities;

public class CourseResource
{
    public int ResourceId { get; set; }
    public int OfferingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileType { get; set; } = "PDF";
    public string FileSize { get; set; } = "1.5 MB";
    public string StoragePath { get; set; } = string.Empty;
    public int UploadedByUserId { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public CourseOffering CourseOffering { get; set; } = null!;
    public ApplicationUser UploadedByUser { get; set; } = null!;
}
