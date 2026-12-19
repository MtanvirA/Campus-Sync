namespace CampusSync.Web.Models.Entities;

public class Course
{
    public int CourseId { get; set; }
    public int DepartmentId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public decimal Credits { get; set; }
    public byte SemesterNumber { get; set; }
    public string CourseType { get; set; } = "Theory";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Department Department { get; set; } = null!;
    public ICollection<CourseOffering> CourseOfferings { get; set; } = new List<CourseOffering>();
}
