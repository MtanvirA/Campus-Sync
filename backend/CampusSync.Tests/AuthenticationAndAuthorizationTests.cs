using System.Net;
using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text.Encodings.Web;
using CampusSync.Web.Controllers;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;
using CampusSync.Web.Services;
using CampusSync.Web.ViewModels;

namespace CampusSync.Tests;

public class AuthenticationAndAuthorizationTests : IClassFixture<CampusSyncTestWebApplicationFactory>
{
    private readonly CampusSyncTestWebApplicationFactory _factory;
    private static readonly string ConnectionString = TestConfiguration.GetTestConnectionString();

    public AuthenticationAndAuthorizationTests(CampusSyncTestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/Admin/Dashboard")]
    [InlineData("/Teacher/Dashboard")]
    [InlineData("/Student/Dashboard")]
    [InlineData("/CR/Dashboard")]
    public async Task AnonymousUser_IsRedirectedToLogin_WhenAccessingProtectedEndpoints(string protectedUrl)
    {
        // Arrange
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act
        var response = await client.GetAsync(protectedUrl);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/Account/Login", response.Headers.Location.AbsolutePath);
        Assert.Contains(WebUtility.UrlEncode(protectedUrl), response.Headers.Location.Query);
    }

    [Fact]
    public async Task AccessDenied_Returns_Http403Forbidden()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/Account/AccessDenied");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("403", content);
        Assert.Contains("Access Forbidden", content);
    }

    [Fact]
    public void Controllers_HaveCorrectAuthorizeAttributes_AndCanonicalRoles()
    {
        // 1. AdminController
        var adminAttr = typeof(AdminController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(adminAttr);
        Assert.Equal("Administrator", adminAttr.Roles);

        // 2. TeacherController
        var teacherAttr = typeof(TeacherController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(teacherAttr);
        Assert.Equal("Teacher", teacherAttr.Roles);

        // 3. StudentController
        var studentAttr = typeof(StudentController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(studentAttr);
        Assert.Equal("Student", studentAttr.Roles);

        // 4. CRController
        var crAttr = typeof(CRController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(crAttr);
        Assert.Equal("ClassRepresentative", crAttr.Roles);
    }

    [Fact]
    public async Task Database_ContainsAllFourCanonicalRoles()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<CampusSyncDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        using var context = new CampusSyncDbContext(options);

        // Act
        var roles = await context.Roles.Select(r => r.Name).ToListAsync();

        // Assert
        Assert.Contains("Administrator", roles);
        Assert.Contains("Teacher", roles);
        Assert.Contains("Student", roles);
        Assert.Contains("ClassRepresentative", roles);
    }

    [Fact]
    public async Task Database_SeedUsers_HaveIdentityPasswordHashesAndRoles()
    {
        // Arrange
        await TestIdentityInitializer.EnsureTestAccountsInitializedAsync();
        var options = new DbContextOptionsBuilder<CampusSyncDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        using var context = new CampusSyncDbContext(options);
        var passwordHasher = new PasswordHasher<ApplicationUser>();

        var testAccounts = new[]
        {
            ("tanvir@admin.pstu.ac.bd", "Administrator"),
            ("muradul.bashir@pstu.ac.bd", "Teacher"),
            ("samsuzzaman@pstu.ac.bd", "Teacher"),
            ("2302002@student.pstu.ac.bd", "Student"),
            ("2302014@student.pstu.ac.bd", "ClassRepresentative")
        };

        foreach (var (email, expectedRole) in testAccounts)
        {
            var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email);
            Assert.NotNull(user);
            Assert.True(user.IsActive);
            Assert.False(string.IsNullOrEmpty(user.PasswordHash));

            // Verify development password against PBKDF2 hash
            var demoPassword = TestConfiguration.GetDemoPassword() ?? string.Empty;
            var verifyResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, demoPassword);
            Assert.True(verifyResult != PasswordVerificationResult.Failed,
                $"Password hash verification failed for {email}");

            // Verify role mapping in AspNetUserRoles
            var roleId = await context.Roles.Where(r => r.Name == expectedRole).Select(r => r.Id).FirstAsync();
            var userRoleExists = await context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == roleId);
            Assert.True(userRoleExists, $"User {email} is not mapped to role {expectedRole} in AspNetUserRoles.");
        }
    }

    [Fact]
    public async Task CurrentUserService_ResolvesAcademicProfiles_Correctly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<CampusSyncDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        using var context = new CampusSyncDbContext(options);

        // Test Teacher Profile Resolution (Golam Md. Muradul Bashir, UserId 2)
        var teacherUser = await context.Users.FirstAsync(u => u.Email == "muradul.bashir@pstu.ac.bd");
        var teacherPrincipal = CreatePrincipal(teacherUser.Id, teacherUser.Email!, "Teacher", teacherUser.FullName);

        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { User = teacherPrincipal }
        };

        var currentUserService = new CurrentUserService(httpContextAccessor, context);

        Assert.True(currentUserService.IsAuthenticated);
        Assert.Equal(teacherUser.Id, currentUserService.UserId);
        Assert.Equal("Teacher", currentUserService.Roles.First());
        Assert.True(currentUserService.IsInRole("Teacher"));
        Assert.False(currentUserService.IsInRole("Administrator"));

        var teacherId = await currentUserService.GetTeacherIdAsync();
        Assert.NotNull(teacherId);
        Assert.True(teacherId.Value > 0);

        // Test Student Profile Resolution (SAJIB AHMED, UserId 28)
        var studentUser = await context.Users.FirstAsync(u => u.Email == "2302002@student.pstu.ac.bd");
        var studentPrincipal = CreatePrincipal(studentUser.Id, studentUser.Email!, "Student", studentUser.FullName);
        httpContextAccessor.HttpContext.User = studentPrincipal;

        var studentId = await currentUserService.GetStudentIdAsync();
        Assert.NotNull(studentId);
        Assert.True(studentId.Value > 0);

        // Test CR Profile Resolution (KAZI TANVIR AHAMED, UserId 37)
        var crUser = await context.Users.FirstAsync(u => u.Email == "2302014@student.pstu.ac.bd");
        var crPrincipal = CreatePrincipal(crUser.Id, crUser.Email!, "ClassRepresentative", crUser.FullName);
        httpContextAccessor.HttpContext.User = crPrincipal;

        var sectionId = await currentUserService.GetClassRepresentativeSectionIdAsync();
        Assert.NotNull(sectionId);
        Assert.True(sectionId.Value > 0);
    }

    [Fact]
    public async Task SecurityMatrix_UnauthorizedRoles_AreDeniedAccessWithAccessDeniedRedirect()
    {
        // Test 2: Teacher attempting Admin Dashboard
        await AssertAccessDeniedForRole("muradul.bashir@pstu.ac.bd", "Teacher", 2, "/Admin/Dashboard");

        // Test 3: Student attempting Teacher Dashboard
        await AssertAccessDeniedForRole("2302002@student.pstu.ac.bd", "Student", 28, "/Teacher/Dashboard");

        // Test 4: CR attempting Student Dashboard
        await AssertAccessDeniedForRole("2302014@student.pstu.ac.bd", "ClassRepresentative", 37, "/Student/Dashboard");

        // Additional: Student attempting Admin Dashboard
        await AssertAccessDeniedForRole("2302002@student.pstu.ac.bd", "Student", 28, "/Admin/Dashboard");

        // Additional: CR attempting Teacher Dashboard
        await AssertAccessDeniedForRole("2302014@student.pstu.ac.bd", "ClassRepresentative", 37, "/Teacher/Dashboard");
    }

    [Fact]
    public async Task SecurityMatrix_AuthorizedRoles_CanAccessTheirRespectiveDashboards()
    {
        // Test 5: Teacher accessing Teacher Dashboard -> Success
        await AssertAccessAllowedForRole("muradul.bashir@pstu.ac.bd", "Teacher", 2, "/Teacher/Dashboard", "Teacher #");

        // Test 6: Student accessing Student Dashboard -> Success
        await AssertAccessAllowedForRole("2302002@student.pstu.ac.bd", "Student", 28, "/Student/Dashboard", "Student #");

        // Test 7: CR accessing CR Dashboard -> Success
        await AssertAccessAllowedForRole("2302014@student.pstu.ac.bd", "ClassRepresentative", 37, "/CR/Dashboard", "Class Representative");

        // Test 8: Administrator accessing Admin Dashboard -> Success
        await AssertAccessAllowedForRole("tanvir@admin.pstu.ac.bd", "Administrator", 1, "/Admin/Dashboard", "Administrator Portal");
    }

    [Fact]
    public async Task Logout_InvalidatesSession_AndRedirectsToLogin()
    {
        // Arrange
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // Act - Call Logout endpoint
        var logoutResponse = await client.PostAsync("/Account/Logout", new StringContent(string.Empty));

        // Assert - Logout redirects to Login
        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.NotNull(logoutResponse.Headers.Location);
        Assert.Equal("/Account/Login", logoutResponse.Headers.Location.AbsolutePath);

        // Attempting to access protected page anonymously redirects to login
        var protectedResponse = await client.GetAsync("/Admin/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, protectedResponse.StatusCode);
        Assert.NotNull(protectedResponse.Headers.Location);
        Assert.Equal("/Account/Login", protectedResponse.Headers.Location.AbsolutePath);
    }

    private async Task AssertAccessDeniedForRole(string email, string role, int userId, string targetUrl)
    {
        var client = CreateClientForRole(email, role, userId, allowRedirect: false);
        var response = await client.GetAsync(targetUrl);

        // Server-side authorization blocks mismatched role and enforces 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task AssertAccessAllowedForRole(string email, string role, int userId, string targetUrl, string expectedContentSnippet)
    {
        var client = CreateClientForRole(email, role, userId, allowRedirect: true);
        var response = await client.GetAsync(targetUrl);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains(expectedContentSnippet, html);
    }

    private HttpClient CreateClientForRole(string email, string role, int userId, bool allowRedirect = false)
    {
        var customFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = "TestAuth";
                    options.DefaultChallengeScheme = "TestAuth";
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", options => { });
            });
        });

        var client = customFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = allowRedirect
        });

        client.DefaultRequestHeaders.Add("X-Test-Email", email);
        client.DefaultRequestHeaders.Add("X-Test-Role", role);
        client.DefaultRequestHeaders.Add("X-Test-UserId", userId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-FullName", email);

        return client;
    }

    private static ClaimsPrincipal CreatePrincipal(int userId, string email, string role, string fullName)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, email),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, role),
        };

        var identity = new ClaimsIdentity(claims, "TestCookieAuth");
        return new ClaimsPrincipal(identity);
    }

    #region Phase 4A API Integration Tests
    [Fact]
    public async Task CsrfToken_Returns_ValidToken()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/Account/CsrfToken");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("token", json);
        Assert.Contains("X-CSRF-TOKEN", json);
    }

    [Fact]
    public async Task CurrentUser_WhenAnonymous_Returns_Unauthenticated()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/Account/CurrentUser");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"isAuthenticated\":false", json);
    }

    [Fact]
    public async Task CurrentUser_WhenAuthenticated_Returns_ProfileDetails()
    {
        // Arrange
        var client = CreateClientForRole("muradul.bashir@pstu.ac.bd", "Teacher", 2);

        // Act
        var response = await client.GetAsync("/Account/CurrentUser");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"isAuthenticated\":true", json);
        Assert.Contains("Teacher", json);
        Assert.Contains("muradul.bashir@pstu.ac.bd", json);
    }

    [Fact]
    public async Task LoginApi_WithInvalidModel_Returns_BadRequest()
    {
        // Arrange
        var client = _factory.CreateClient();
        var emptyContent = new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json");

        // Act
        var response = await client.PostAsync("/Account/LoginApi", emptyContent);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task LoginApi_WithNonexistentUser_Returns_Unauthorized()
    {
        // Arrange
        var client = _factory.CreateClient();
        var content = new System.Net.Http.StringContent(
            "{\"email\":\"nonexistent@pstu.ac.bd\",\"password\":\"WrongPassword!1\"}",
            System.Text.Encoding.UTF8,
            "application/json");

        // Act
        var response = await client.PostAsync("/Account/LoginApi", content);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LogoutApi_Succeeds()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.PostAsync("/Account/LogoutApi", new System.Net.Http.StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"success\":true", json);
    }

    [Theory]
    [InlineData(new[] { "Student", "ClassRepresentative" }, "ClassRepresentative")]
    [InlineData(new[] { "ClassRepresentative", "Student" }, "ClassRepresentative")]
    [InlineData(new[] { "Student" }, "Student")]
    [InlineData(new[] { "Teacher" }, "Teacher")]
    [InlineData(new[] { "Administrator" }, "Administrator")]
    [InlineData(new[] { "Administrator", "Teacher" }, "Administrator")]
    public void ResolvePrimaryRole_Prioritizes_CorrectLandingRole(string[] roles, string expectedPrimaryRole)
    {
        // Act
        var result = AccountController.ResolvePrimaryRole(roles);

        // Assert
        Assert.Equal(expectedPrimaryRole, result);
    }

    [Fact]
    public async Task LoginApi_MultiRoleCR_Returns_CRDashboardRedirect_And_RetainsBothRoles()
    {
        // Arrange
        var client = _factory.CreateClient();
        var demoPassword = TestConfiguration.GetDemoPassword();
        var content = new System.Net.Http.StringContent(
            System.Text.Json.JsonSerializer.Serialize(new { email = "2302014@student.pstu.ac.bd", password = demoPassword }),
            System.Text.Encoding.UTF8,
            "application/json");

        // Act
        var response = await client.PostAsync("/Account/LoginApi", content);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal("cr/dashboard.html", root.GetProperty("redirectUrl").GetString());
        var userEl = root.GetProperty("user");
        Assert.Equal("ClassRepresentative", userEl.GetProperty("role").GetString());

        var rolesEl = userEl.GetProperty("roles");
        var rolesList = rolesEl.EnumerateArray().Select(r => r.GetString()).ToList();
        Assert.Contains("Student", rolesList);
        Assert.Contains("ClassRepresentative", rolesList);
    }

    [Fact]
    public async Task LoginApi_StudentOnly_Returns_StudentDashboardRedirect()
    {
        // Arrange
        var client = _factory.CreateClient();
        var demoPassword = TestConfiguration.GetDemoPassword();
        var content = new System.Net.Http.StringContent(
            System.Text.Json.JsonSerializer.Serialize(new { email = "2302002@student.pstu.ac.bd", password = demoPassword }),
            System.Text.Encoding.UTF8,
            "application/json");

        // Act
        var response = await client.PostAsync("/Account/LoginApi", content);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal("student/dashboard.html", root.GetProperty("redirectUrl").GetString());
        var userEl = root.GetProperty("user");
        Assert.Equal("Student", userEl.GetProperty("role").GetString());
    }

    [Fact]
    public async Task LoginApi_AdministratorAndTeacher_PreserveExistingRedirects()
    {
        // Arrange
        var client = _factory.CreateClient();
        var demoPassword = TestConfiguration.GetDemoPassword();

        // 1. Admin
        var adminContent = new System.Net.Http.StringContent(
            System.Text.Json.JsonSerializer.Serialize(new { email = "tanvir@admin.pstu.ac.bd", password = demoPassword }),
            System.Text.Encoding.UTF8,
            "application/json");
        var adminRes = await client.PostAsync("/Account/LoginApi", adminContent);
        Assert.Equal(HttpStatusCode.OK, adminRes.StatusCode);
        var adminJson = await adminRes.Content.ReadAsStringAsync();
        using (var doc = System.Text.Json.JsonDocument.Parse(adminJson))
        {
            Assert.Equal("admin/dashboard.html", doc.RootElement.GetProperty("redirectUrl").GetString());
            Assert.Equal("Administrator", doc.RootElement.GetProperty("user").GetProperty("role").GetString());
        }

        // 2. Teacher
        var teacherContent = new System.Net.Http.StringContent(
            System.Text.Json.JsonSerializer.Serialize(new { email = "muradul.bashir@pstu.ac.bd", password = demoPassword }),
            System.Text.Encoding.UTF8,
            "application/json");
        var teacherRes = await client.PostAsync("/Account/LoginApi", teacherContent);
        Assert.Equal(HttpStatusCode.OK, teacherRes.StatusCode);
        var teacherJson = await teacherRes.Content.ReadAsStringAsync();
        using (var doc = System.Text.Json.JsonDocument.Parse(teacherJson))
        {
            Assert.Equal("teacher/dashboard.html", doc.RootElement.GetProperty("redirectUrl").GetString());
            Assert.Equal("Teacher", doc.RootElement.GetProperty("user").GetProperty("role").GetString());
        }
    }

    [Fact]
    public async Task StudentOnlyUser_CannotAccess_CROnlyEndpoints()
    {
        // Arrange: Student-only user (SAJIB AHMED, UserId 28)
        var client = CreateClientForRole("2302002@student.pstu.ac.bd", "Student", 28, allowRedirect: false);

        // Act
        var response = await client.GetAsync("/CR/Dashboard");

        // Assert: Access is forbidden for Student role without ClassRepresentative role
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RootRoute_RedirectsToPublicLandingPage()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/index.html", response.Headers.Location.OriginalString);
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsMinimalPayloadWithoutUserCountsOrExceptions()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("status", body);
        Assert.Contains("database", body);
        Assert.DoesNotContain("\"users\"", body);
    }

    [Fact]
    public async Task HomeStatus_WhenAnonymous_RejectsUnauthenticatedAccess()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/Home/Status");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal("/Account/Login", response.Headers.Location.AbsolutePath);
    }

    [Fact]
    public async Task LogoutApi_GetRequest_IsRejectedWithMethodNotAllowed()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/Account/LogoutApi");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task UnauthenticatedRequests_ToRoleSpecificApis_AreRejected()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var protectedEndpoints = new[]
        {
            "/Admin/Api/Dashboard",
            "/Teacher/DashboardData",
            "/Student/DashboardData",
            "/CR/DashboardData",
            "/Schedule/NextTeachingDay",
            "/Reservation/AvailableSlots",
            "/Notice/VisibleNotices",
            "/Notification/List"
        };

        foreach (var endpoint in protectedEndpoints)
        {
            var response = await client.GetAsync(endpoint);
            Assert.True(
                response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Redirect,
                $"Expected 401 or 302 for anonymous {endpoint}, got {response.StatusCode}");
        }
    }

    [Fact]
    public async Task ClassRepresentative_RetainsStudentCapabilities_ButCannotAccessTeacherOrAdminEndpoints()
    {
        // UserId 37 (2302014@student.pstu.ac.bd) has combined Student + ClassRepresentative roles
        var client = CreateClientForRole("2302014@student.pstu.ac.bd", "Student,ClassRepresentative", 37, allowRedirect: false);

        var studentDash = await client.GetAsync("/Student/DashboardData");
        Assert.Equal(HttpStatusCode.OK, studentDash.StatusCode);

        var crDash = await client.GetAsync("/CR/DashboardData");
        Assert.Equal(HttpStatusCode.OK, crDash.StatusCode);

        var forbiddenEndpoints = new[]
        {
            "/Teacher/DashboardData",
            "/Admin/Api/Dashboard",
            "/AssignmentSubmission/AllSubmissions?assignmentId=1",
            "/Reservation/AvailableSlots"
        };

        foreach (var endpoint in forbiddenEndpoints)
        {
            var resp = await client.GetAsync(endpoint);
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        }
    }

    [Fact]
    public async Task DirectObjectReference_NoticeDetails_DeniesCrossSectionAccess()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();

        // Student UserId 28 belongs to a specific SectionId; find or create a notice for a DIFFERENT active section
        var student = await db.Students.AsNoTracking().FirstAsync(s => s.UserId == 28);
        var otherSection = await db.Sections.AsNoTracking().FirstOrDefaultAsync(s => s.IsActive && s.SectionId != student.SectionId);
        if (otherSection == null)
        {
            return; // Only one active section in fixture
        }

        var otherNotice = new CampusSync.Web.Models.Entities.Notice
        {
            Title = "Other Section Private Notice",
            Body = "Must not be visible to student in different section.",
            AudienceScope = "Section",
            SectionId = otherSection.SectionId,
            AuthorUserId = 1,
            AuthorRole = "admin",
            IsActive = true,
            PublishedAt = DateTime.UtcNow
        };
        db.Notices.Add(otherNotice);
        await db.SaveChangesAsync();

        try
        {
            var client = CreateClientForRole("2302002@student.pstu.ac.bd", "Student", 28, allowRedirect: false);
            var resp = await client.GetAsync($"/Notice/Details?id={otherNotice.NoticeId}");
            Assert.True(
                resp.StatusCode == HttpStatusCode.NotFound || resp.StatusCode == HttpStatusCode.Forbidden,
                $"Expected 404 or 403 for cross-section Notice/Details IDOR, got {resp.StatusCode}");
        }
        finally
        {
            await db.Notices.Where(n => n.NoticeId == otherNotice.NoticeId).ExecuteDeleteAsync();
        }
    }
    #endregion
}

public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Role", out var roleHeader) ||
            string.IsNullOrEmpty(roleHeader))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var role = roleHeader.ToString();
        var email = Request.Headers.TryGetValue("X-Test-Email", out var emailHeader)
            ? emailHeader.ToString() : "test@campussync.local";
        var userId = Request.Headers.TryGetValue("X-Test-UserId", out var idHeader)
            ? idHeader.ToString() : "1";
        var fullName = Request.Headers.TryGetValue("X-Test-FullName", out var fnHeader)
            ? fnHeader.ToString() : "Test User";

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, email),
            new(ClaimTypes.Email, email),
            new("FullName", fullName)
        };

        foreach (var singleRole in role.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            claims.Add(new Claim(ClaimTypes.Role, singleRole));
        }

        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, "TestAuth");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
