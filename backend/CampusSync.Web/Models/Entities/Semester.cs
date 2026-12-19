namespace CampusSync.Web.Models.Entities;

public class Semester
{
    public int SemesterId { get; set; }
    public byte SemesterNumber { get; set; }
    public string Batch { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Section> Sections { get; set; } = new List<Section>();
    public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
    public ICollection<Notice> Notices { get; set; } = new List<Notice>();
}
