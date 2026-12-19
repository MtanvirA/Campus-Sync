namespace CampusSync.Web.Models.Entities;

public class Section
{
    public int SectionId { get; set; }
    public int DepartmentId { get; set; }
    public int SemesterId { get; set; }
    public string SectionName { get; set; } = string.Empty;
    public int? ClassRepresentativeUserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Department Department { get; set; } = null!;
    public Semester Semester { get; set; } = null!;
    public ApplicationUser? ClassRepresentative { get; set; }
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
    public ICollection<Notice> Notices { get; set; } = new List<Notice>();
}
