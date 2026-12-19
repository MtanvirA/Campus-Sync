namespace CampusSync.Web.Models.Entities;

public class Student
{
    public int StudentId { get; set; }
    public int UserId { get; set; }
    public string StudentIdNumber { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public int SemesterId { get; set; }
    public int SectionId { get; set; }
    public string EnrollmentSession { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ApplicationUser User { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Semester Semester { get; set; } = null!;
    public Section Section { get; set; } = null!;
    public ICollection<CourseEnrollment> Enrollments { get; set; } = new List<CourseEnrollment>();
    public ICollection<AssignmentExtension> Extensions { get; set; } = new List<AssignmentExtension>();
    public ICollection<AssignmentSubmission> Submissions { get; set; } = new List<AssignmentSubmission>();
}
