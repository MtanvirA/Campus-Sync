using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<AccountController> _logger;

    private readonly Microsoft.AspNetCore.Antiforgery.IAntiforgery _antiforgery;
    private static readonly System.Text.Json.JsonSerializerOptions CamelCaseJsonOptions = new()
    {
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
    };

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ICurrentUserService currentUserService,
        Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _currentUserService = currentUserService;
        _antiforgery = antiforgery;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult CsrfToken()
    {
        var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
        var json = System.Text.Json.JsonSerializer.Serialize(new { token = tokens.RequestToken, headerName = tokens.HeaderName ?? "X-CSRF-TOKEN" }, CamelCaseJsonOptions);
        return Content(json, "application/json");
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> CurrentUser(CancellationToken ct)
    {
        if (!_currentUserService.IsAuthenticated || !_currentUserService.UserId.HasValue)
        {
            var unauthJson = System.Text.Json.JsonSerializer.Serialize(new CurrentUserViewModel { IsAuthenticated = false }, CamelCaseJsonOptions);
            return Content(unauthJson, "application/json");
        }

        var user = await _userManager.FindByIdAsync(_currentUserService.UserId.Value.ToString());
        var teacherId = await _currentUserService.GetTeacherIdAsync(ct);
        var studentId = await _currentUserService.GetStudentIdAsync(ct);
        var sectionId = await _currentUserService.GetClassRepresentativeSectionIdAsync(ct);

        var primaryRole = ResolvePrimaryRole(_currentUserService.Roles);

        var model = new CurrentUserViewModel
        {
            IsAuthenticated = true,
            UserId = _currentUserService.UserId,
            Email = _currentUserService.Email,
            FullName = _currentUserService.FullName,
            Role = primaryRole,
            Roles = _currentUserService.Roles,
            Initials = user?.Initials ?? (string.IsNullOrEmpty(_currentUserService.FullName) ? "CS" : _currentUserService.FullName.Substring(0, Math.Min(2, _currentUserService.FullName.Length))),
            TeacherId = teacherId,
            StudentId = studentId,
            SectionId = sectionId
        };

        var json = System.Text.Json.JsonSerializer.Serialize(model, CamelCaseJsonOptions);
        return Content(json, "application/json");
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> LoginApi([FromBody] LoginApiRequest model)
    {
        if (!ModelState.IsValid)
        {
            var errJson = System.Text.Json.JsonSerializer.Serialize(new { success = false, message = "Email and password are required." }, CamelCaseJsonOptions);
            return new ContentResult { Content = errJson, ContentType = "application/json", StatusCode = StatusCodes.Status400BadRequest };
        }

        var user = await _userManager.FindByEmailAsync(model.Email)
            ?? await _userManager.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

        if (user == null || !user.IsActive)
        {
            var errJson = System.Text.Json.JsonSerializer.Serialize(new { success = false, message = "Invalid email or password." }, CamelCaseJsonOptions);
            return new ContentResult { Content = errJson, ContentType = "application/json", StatusCode = StatusCodes.Status401Unauthorized };
        }

        // Self-heal normalized fields if missing
        if (string.IsNullOrEmpty(user.NormalizedEmail) || string.IsNullOrEmpty(user.NormalizedUserName))
        {
            user.NormalizedEmail = _userManager.NormalizeEmail(user.Email);
            user.NormalizedUserName = _userManager.NormalizeName(user.UserName ?? user.Email);
            user.UserName ??= user.Email;
            await _userManager.UpdateAsync(user);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName ?? user.Email!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("API: User {Email} logged in successfully.", user.Email);
            var roles = await _userManager.GetRolesAsync(user);
            var primaryRole = ResolvePrimaryRole(roles);
            var redirectUrl = GetDashboardUrlForRole(primaryRole);

            var successJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                success = true,
                message = "Login successful.",
                user = new
                {
                    userId = user.Id,
                    email = user.Email,
                    fullName = user.FullName,
                    role = primaryRole,
                    roles = roles,
                    initials = user.Initials
                },
                redirectUrl
            }, CamelCaseJsonOptions);
            return Content(successJson, "application/json");
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("API: User {Email} account locked out.", user.Email);
            var lockedJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                success = false,
                message = "This account is temporarily locked due to multiple failed login attempts. Please try again later."
            }, CamelCaseJsonOptions);
            return new ContentResult { Content = lockedJson, ContentType = "application/json", StatusCode = StatusCodes.Status423Locked };
        }

        var failJson = System.Text.Json.JsonSerializer.Serialize(new { success = false, message = "Invalid email or password." }, CamelCaseJsonOptions);
        return new ContentResult { Content = failJson, ContentType = "application/json", StatusCode = StatusCodes.Status401Unauthorized };
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> LogoutApi()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var userEmail = User.Identity?.Name;
            await _signInManager.SignOutAsync();
            _logger.LogInformation("API: User {Email} logged out.", userEmail);
        }

        var json = System.Text.Json.JsonSerializer.Serialize(new { success = true, message = "Logged out successfully." }, CamelCaseJsonOptions);
        return Content(json, "application/json");
    }

    private string GetDashboardUrlForRole(string role)
    {
        return role switch
        {
            "Administrator" => "admin/dashboard.html",
            "Teacher" => "teacher/dashboard.html",
            "Student" => "student/dashboard.html",
            "ClassRepresentative" => "cr/dashboard.html",
            _ => "login.html"
        };
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToRoleDashboard();
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email)
            ?? await _userManager.Users.FirstOrDefaultAsync(u => u.Email == model.Email);

        if (user == null || !user.IsActive)
        {
            // Generic security-conscious error: do not disclose account existence
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (string.IsNullOrEmpty(user.NormalizedEmail) || string.IsNullOrEmpty(user.NormalizedUserName))
        {
            user.NormalizedEmail = _userManager.NormalizeEmail(user.Email);
            user.NormalizedUserName = _userManager.NormalizeName(user.UserName ?? user.Email);
            user.UserName ??= user.Email;
            await _userManager.UpdateAsync(user);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName ?? user.Email!,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            _logger.LogInformation("User {Email} logged in successfully.", user.Email);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            var roles = await _userManager.GetRolesAsync(user);
            return RedirectForRoles(roles);
        }

        if (result.IsLockedOut)
        {
            _logger.LogWarning("User {Email} account locked out.", user.Email);
            ModelState.AddModelError(string.Empty, "This account is temporarily locked due to multiple failed login attempts. Please try again later.");
            return View(model);
        }

        // Generic error
        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var userEmail = User.Identity?.Name;
        await _signInManager.SignOutAsync();
        _logger.LogInformation("User {Email} logged out.", userEmail);
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied(string? returnUrl = null)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;

        var model = new AccessDeniedViewModel
        {
            UserEmail = _currentUserService.Email,
            CurrentRole = string.Join(", ", _currentUserService.Roles),
            RequestedUrl = returnUrl ?? Request.Path.Value
        };

        return View(model);
    }

    public static string ResolvePrimaryRole(IEnumerable<string> roles)
    {
        var roleList = roles.ToList();
        if (roleList.Contains("Administrator")) return "Administrator";
        if (roleList.Contains("Teacher")) return "Teacher";
        if (roleList.Contains("ClassRepresentative")) return "ClassRepresentative";
        if (roleList.Contains("Student")) return "Student";
        return roleList.FirstOrDefault() ?? "Student";
    }

    private IActionResult RedirectToRoleDashboard()
    {
        var roles = _currentUserService.Roles;
        return RedirectForRoles(roles);
    }

    private IActionResult RedirectForRoles(IEnumerable<string> roles)
    {
        var primaryRole = ResolvePrimaryRole(roles);
        return primaryRole switch
        {
            "Administrator" => RedirectToAction("Dashboard", "Admin"),
            "Teacher" => RedirectToAction("Dashboard", "Teacher"),
            "ClassRepresentative" => RedirectToAction("Dashboard", "CR"),
            "Student" => RedirectToAction("Dashboard", "Student"),
            _ => RedirectToAction("Index", "Home")
        };
    }
}
