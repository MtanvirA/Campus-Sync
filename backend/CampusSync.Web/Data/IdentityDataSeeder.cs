using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using CampusSync.Web.Models.Entities;

namespace CampusSync.Web.Data;

public static class IdentityDataSeeder
{
    public static readonly string[] Roles = new[]
    {
        "Administrator",
        "Teacher",
        "Student",
        "ClassRepresentative"
    };

    public static readonly (string Email, string FullName, string Role, string? Initials)[] DemoAccounts = new (string Email, string FullName, string Role, string? Initials)[]
    {
        ("tanvir@admin.pstu.ac.bd", "Tanvir", "Administrator", "TA"),
        ("muradul.bashir@pstu.ac.bd", "Golam Md. Muradul Bashir", "Teacher", "GMB"),
        ("2302002@student.pstu.ac.bd", "SAJIB AHMED", "Student", "SA"),
        ("2302014@student.pstu.ac.bd", "KAZI TANVIR AHAMED", "ClassRepresentative", "KTA")
    };

    /// <summary>
    /// Returns true only when the stored password hash is one of the known SQL-seed PrototypeHash placeholders.
    /// </summary>
    public static bool IsKnownPlaceholderPasswordHash(string? passwordHash) =>
        !string.IsNullOrEmpty(passwordHash) &&
        passwordHash.Contains("PrototypeHash", StringComparison.Ordinal);

    private static string MapDatabaseRoleColumn(string identityRole) =>
        identityRole switch
        {
            "Administrator" => "admin",
            "Teacher" => "teacher",
            "ClassRepresentative" => "cr",
            _ => "student"
        };

    /// <summary>
    /// Seeds canonical Identity roles idempotently without modifying any user credentials.
    /// </summary>
    public static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager, ILogger logger)
    {
        foreach (var roleName in Roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var role = new ApplicationRole(roleName);
                var result = await roleManager.CreateAsync(role);
                if (result.Succeeded)
                {
                    logger.LogInformation("IdentityDataSeeder: Created canonical role {RoleName}.", roleName);
                }
                else
                {
                    logger.LogError("IdentityDataSeeder: Failed to create role {RoleName}: {Errors}",
                        roleName, string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
    }

    /// <summary>
    /// Executes startup Identity seeding: ensures canonical roles, normalizes existing user metadata safely,
    /// and conditionally creates demo accounts only when explicitly enabled in non-production environments.
    /// Existing user passwords and security stamps are NEVER silently overwritten.
    /// </summary>
    public static async Task SeedAsync(IServiceProvider serviceProvider, ILogger? logger = null)
    {
        using var scope = serviceProvider.CreateScope();
        var sp = scope.ServiceProvider;
        var roleManager = sp.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var dbContext = sp.GetRequiredService<CampusSyncDbContext>();
        var configuration = sp.GetRequiredService<IConfiguration>();
        var environment = sp.GetService<IHostEnvironment>();
        var effectiveLogger = logger ?? sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentityDataSeeder));

        // 1. Seed Canonical Roles (Idempotent, credential-agnostic)
        await SeedRolesAsync(roleManager, effectiveLogger);

        // 2. Normalize metadata on existing users and safely inspect password hashes
        await NormalizeAndInspectExistingUsersAsync(dbContext, userManager, effectiveLogger);

        // 3. Ensure canonical role assignments for existing database users
        await EnsureUserRoleAssignmentsAsync(dbContext, userManager, roleManager, effectiveLogger);

        // 4. Seed Demo Accounts only if explicitly enabled in non-production environment
        await SeedDemoAccountsAsync(dbContext, userManager, configuration, environment, effectiveLogger);
    }

    /// <summary>
    /// Safely normalizes existing database users without modifying passwords or existing security stamps.
    /// Reports accounts with missing or invalid password hashes without silently replacing them.
    /// </summary>
    public static async Task NormalizeAndInspectExistingUsersAsync(
        CampusSyncDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ILogger logger)
    {
        var rawUsers = await dbContext.Users.ToListAsync();
        bool modified = false;

        foreach (var u in rawUsers)
        {
            // Requirement 6: Missing or invalid password hashes must not be silently overwritten.
            // Report the condition safely and require an explicit administrator or password recovery action.
            if (string.IsNullOrEmpty(u.PasswordHash) || IsKnownPlaceholderPasswordHash(u.PasswordHash))
            {
                logger.LogWarning("IdentityDataSeeder: User '{Email}' (UserId: {UserId}) has a missing or invalid password hash. Passwords must not be silently replaced at startup. An administrator or password-recovery process is required.",
                    u.Email, u.Id);
            }

            if (string.IsNullOrEmpty(u.NormalizedEmail) && !string.IsNullOrEmpty(u.Email))
            {
                u.NormalizedEmail = userManager.NormalizeEmail(u.Email);
                modified = true;
            }
            if (string.IsNullOrEmpty(u.NormalizedUserName))
            {
                u.NormalizedUserName = userManager.NormalizeName(u.UserName ?? u.Email ?? string.Empty);
                modified = true;
            }
            if (string.IsNullOrEmpty(u.UserName) && !string.IsNullOrEmpty(u.Email))
            {
                u.UserName = u.Email;
                modified = true;
            }
            if (string.IsNullOrEmpty(u.ConcurrencyStamp))
            {
                u.ConcurrencyStamp = Guid.NewGuid().ToString();
                modified = true;
            }
            // Only set security stamp if completely missing; NEVER reset an existing stamp
            if (string.IsNullOrEmpty(u.SecurityStamp))
            {
                u.SecurityStamp = Guid.NewGuid().ToString();
                modified = true;
            }
        }

        if (modified)
        {
            await dbContext.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Maps existing database users to their canonical ASP.NET Core Identity roles.
    /// Modifies only role memberships; credentials and security stamps remain intact.
    /// </summary>
    public static async Task EnsureUserRoleAssignmentsAsync(
        CampusSyncDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ILogger logger)
    {
        var allUsers = await dbContext.Users.ToListAsync();
        var existingUserRoles = await dbContext.UserRoles.ToListAsync();
        var roles = await roleManager.Roles.ToListAsync();
        var roleMap = roles.ToDictionary(r => r.Name!, r => r.Id, StringComparer.OrdinalIgnoreCase);

        foreach (var u in allUsers)
        {
            string targetRole = u.Role?.ToLowerInvariant() switch
            {
                "admin" or "administrator" => "Administrator",
                "teacher" => "Teacher",
                "cr" => "ClassRepresentative",
                _ => "Student"
            };

            if (roleMap.TryGetValue(targetRole, out var targetRoleId))
            {
                if (!existingUserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == targetRoleId))
                {
                    var result = await userManager.AddToRoleAsync(u, targetRole);
                    if (result.Succeeded)
                    {
                        existingUserRoles.Add(new IdentityUserRole<int> { UserId = u.Id, RoleId = targetRoleId });
                    }
                    else
                    {
                        logger.LogError("IdentityDataSeeder: Failed to assign role {Role} to {Email}: {Errors}",
                            targetRole, u.Email, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
            }

            // Class representatives also receive baseline Student role
            if (targetRole == "ClassRepresentative" && roleMap.TryGetValue("Student", out var studentRoleId))
            {
                if (!existingUserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == studentRoleId))
                {
                    var result = await userManager.AddToRoleAsync(u, "Student");
                    if (result.Succeeded)
                    {
                        existingUserRoles.Add(new IdentityUserRole<int> { UserId = u.Id, RoleId = studentRoleId });
                    }
                    else
                    {
                        logger.LogError("IdentityDataSeeder: Failed to assign secondary Student role to {Email}: {Errors}",
                            u.Email, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
            }
        }
    }

    /// <summary>
    /// Creates predefined demo accounts and/or repairs known PrototypeHash placeholder credentials
    /// ONLY when explicitly enabled in the Development environment with a password supplied via
    /// .NET User Secrets or environment variables. Existing valid user credentials and security stamps
    /// are NEVER overwritten.
    /// </summary>
    public static async Task SeedDemoAccountsAsync(
        CampusSyncDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        IHostEnvironment? environment,
        ILogger logger)
    {
        // Guard 1: Prohibited in Production and restricted strictly to Development
        if (environment != null && environment.IsProduction())
        {
            logger.LogInformation("IdentityDataSeeder: Production environment detected. Demo account creation and placeholder password reset are prohibited in Production.");
            return;
        }

        if (environment == null || !environment.IsDevelopment())
        {
            logger.LogInformation("IdentityDataSeeder: Non-Development environment detected ({EnvironmentName}). Demo account initialization and placeholder password reset are restricted to Development.",
                environment?.EnvironmentName ?? "Unknown");
            return;
        }

        // Guard 2: Disabled by default; must be explicitly enabled via configuration
        var seedEnabled = configuration.GetValue<bool>("CampusSync:SeedDemoAccounts", false)
            || configuration.GetValue<bool>("SeedDemoAccounts", false);
        var resetPlaceholdersEnabled = configuration.GetValue<bool>("CampusSync:ResetPlaceholderDemoPasswords", false)
            || configuration.GetValue<bool>("ResetPlaceholderDemoPasswords", false);

        if (!seedEnabled && !resetPlaceholdersEnabled)
        {
            logger.LogInformation("IdentityDataSeeder: Demo account creation is disabled by configuration.");
            return;
        }

        // Guard 3: Must have demo password configured via User Secrets or environment variable
        var demoPassword = configuration["CampusSync:DemoPassword"]
            ?? configuration["CampusSync:DefaultDevPassword"]
            ?? configuration["CampusSyncDemoPassword"]
            ?? configuration["DemoPassword"]
            ?? Environment.GetEnvironmentVariable("CAMPUSSYNC_DEMO_PASSWORD")
            ?? Environment.GetEnvironmentVariable("CampusSync__DemoPassword");

        if (string.IsNullOrWhiteSpace(demoPassword))
        {
            logger.LogWarning("IdentityDataSeeder: Demo account creation or placeholder reset is enabled, but no development demo password is configured. Configure 'CampusSync:DemoPassword' via .NET User Secrets or the CAMPUSSYNC_DEMO_PASSWORD environment variable. Skipping demo account initialization.");
            return;
        }

        foreach (var account in DemoAccounts)
        {
            var user = await userManager.FindByEmailAsync(account.Email)
                ?? await dbContext.Users.FirstOrDefaultAsync(u => u.Email == account.Email);

            if (user == null)
            {
                if (!seedEnabled)
                {
                    logger.LogInformation("IdentityDataSeeder: Demo account {Email} does not exist and SeedDemoAccounts is disabled. Skipping creation.", account.Email);
                    continue;
                }

                user = new ApplicationUser
                {
                    UserName = account.Email,
                    Email = account.Email,
                    NormalizedEmail = userManager.NormalizeEmail(account.Email),
                    NormalizedUserName = userManager.NormalizeName(account.Email),
                    FullName = account.FullName,
                    Initials = account.Initials,
                    Role = MapDatabaseRoleColumn(account.Role),
                    EmailConfirmed = true,
                    IsActive = true,
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(user, demoPassword);
                if (createResult.Succeeded)
                {
                    logger.LogInformation("IdentityDataSeeder: Created demo account {Email} (UserId: {UserId}).", account.Email, user.Id);
                }
                else
                {
                    logger.LogError("IdentityDataSeeder: Failed to create demo account {Email}: {Errors}",
                        account.Email, string.Join(", ", createResult.Errors.Select(e => e.Description)));
                    continue;
                }
            }
            else if (resetPlaceholdersEnabled && IsKnownPlaceholderPasswordHash(user.PasswordHash))
            {
                // Repair ONLY known PrototypeHash placeholders on predefined demo accounts in Development
                var resetToken = await userManager.GeneratePasswordResetTokenAsync(user);
                var resetResult = await userManager.ResetPasswordAsync(user, resetToken, demoPassword);
                if (resetResult.Succeeded)
                {
                    logger.LogInformation("IdentityDataSeeder: Repaired placeholder credential for demo account {Email} (UserId: {UserId}).",
                        account.Email, user.Id);
                }
                else
                {
                    logger.LogError("IdentityDataSeeder: Failed to repair placeholder credential for demo account {Email} (UserId: {UserId}): {Errors}",
                        account.Email, user.Id, string.Join(", ", resetResult.Errors.Select(e => e.Description)));
                    continue;
                }
            }
            else
            {
                // Never overwrite existing valid credentials or security stamps
                logger.LogInformation("IdentityDataSeeder: Demo account {Email} already exists with a non-placeholder credential. Preserving existing credentials.", account.Email);
            }

            // Ensure canonical primary role assignment
            if (!await userManager.IsInRoleAsync(user, account.Role))
            {
                var roleResult = await userManager.AddToRoleAsync(user, account.Role);
                if (roleResult.Succeeded)
                {
                    logger.LogInformation("IdentityDataSeeder: Assigned user {Email} to role {Role}.", account.Email, account.Role);
                }
                else
                {
                    logger.LogError("IdentityDataSeeder: Failed to assign role {Role} to {Email}: {Errors}",
                        account.Role, account.Email, string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }

            // Preserve CR + Student dual-role design
            if (account.Role == "ClassRepresentative" && !await userManager.IsInRoleAsync(user, "Student"))
            {
                var studentRoleResult = await userManager.AddToRoleAsync(user, "Student");
                if (studentRoleResult.Succeeded)
                {
                    logger.LogInformation("IdentityDataSeeder: Assigned secondary Student role to CR {Email}.", account.Email);
                }
                else
                {
                    logger.LogError("IdentityDataSeeder: Failed to assign secondary Student role to {Email}: {Errors}",
                        account.Email, string.Join(", ", studentRoleResult.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
