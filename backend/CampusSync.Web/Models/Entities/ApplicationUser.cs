using Microsoft.AspNetCore.Identity;

namespace CampusSync.Web.Models.Entities;

public class ApplicationUser : IdentityUser<int>
{
    public string FullName { get; set; } = string.Empty;
    public string? Initials { get; set; }
    public string Role { get; set; } = "Student";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Academic Profile Navigations
    public Teacher? TeacherProfile { get; set; }
    public Student? StudentProfile { get; set; }
    public ICollection<Notice> AuthoredNotices { get; set; } = new List<Notice>();
    public ICollection<CourseResource> UploadedResources { get; set; } = new List<CourseResource>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
