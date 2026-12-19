using System.ComponentModel.DataAnnotations;

namespace CampusSync.Web.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Institutional Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember this device")]
    public bool RememberMe { get; set; } = false;

    public string? ReturnUrl { get; set; }
}

public class AccessDeniedViewModel
{
    public string? UserEmail { get; set; }
    public string? CurrentRole { get; set; }
    public string? RequiredRole { get; set; }
    public string? RequestedUrl { get; set; }
}

public class LoginApiRequest
{
    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; } = false;
}

public class CurrentUserViewModel
{
    public bool IsAuthenticated { get; set; }
    public int? UserId { get; set; }
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? Role { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public string? Initials { get; set; }
    public int? TeacherId { get; set; }
    public int? StudentId { get; set; }
    public int? SectionId { get; set; }
}
