using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;

namespace CampusSync.Tests;

/// <summary>
/// Deterministic test-only Identity initializer for CampusSyncTestDB.
/// Ensures accounts required by integration tests have valid PBKDF2 hashes
/// matching TestConfiguration.GetDemoPassword() without weakening production
/// IdentityDataSeeder guardrails.
/// </summary>
public static class TestIdentityInitializer
{
    private static readonly (string Email, string[] Roles)[] RequiredTestAccounts =
    {
        ("tanvir@admin.pstu.ac.bd", new[] { "Administrator" }),
        ("muradul.bashir@pstu.ac.bd", new[] { "Teacher" }),
        ("samsuzzaman@pstu.ac.bd", new[] { "Teacher" }),
        ("2302002@student.pstu.ac.bd", new[] { "Student" }),
        ("2302014@student.pstu.ac.bd", new[] { "ClassRepresentative", "Student" })
    };

    public static async Task EnsureTestAccountsInitializedAsync()
    {
        // Strictly enforce CampusSyncTestDB via TestConfiguration
        var effectiveConn = TestConfiguration.GetTestConnectionString();

        var demoPassword = TestConfiguration.GetDemoPassword();
        if (string.IsNullOrWhiteSpace(demoPassword))
        {
            throw new InvalidOperationException("TestConfiguration.GetDemoPassword() returned an empty password.");
        }

        var options = new DbContextOptionsBuilder<CampusSyncDbContext>()
            .UseSqlServer(effectiveConn)
            .Options;

        await using var context = new CampusSyncDbContext(options);
        var hasher = new PasswordHasher<ApplicationUser>();

        // Ensure all 4 canonical roles exist
        var existingRoles = await context.Roles.ToListAsync();
        foreach (var roleName in IdentityDataSeeder.Roles)
        {
            if (!existingRoles.Any(r => string.Equals(r.Name, roleName, StringComparison.OrdinalIgnoreCase)))
            {
                var role = new ApplicationRole(roleName);
                context.Roles.Add(role);
                existingRoles.Add(role);
            }
        }
        await context.SaveChangesAsync();

        var roleMap = existingRoles.ToDictionary(r => r.Name!, r => r.Id, StringComparer.OrdinalIgnoreCase);

        foreach (var (email, roles) in RequiredTestAccounts)
        {
            var user = await context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                continue;
            }

            if (string.IsNullOrEmpty(user.UserName))
            {
                user.UserName = email;
            }
            if (string.IsNullOrEmpty(user.NormalizedUserName))
            {
                user.NormalizedUserName = email.ToUpperInvariant();
            }
            if (string.IsNullOrEmpty(user.NormalizedEmail))
            {
                user.NormalizedEmail = email.ToUpperInvariant();
            }
            if (string.IsNullOrEmpty(user.SecurityStamp))
            {
                user.SecurityStamp = Guid.NewGuid().ToString();
            }
            if (string.IsNullOrEmpty(user.ConcurrencyStamp))
            {
                user.ConcurrencyStamp = Guid.NewGuid().ToString();
            }

            bool needsHashReset = string.IsNullOrEmpty(user.PasswordHash) ||
                                  IdentityDataSeeder.IsKnownPlaceholderPasswordHash(user.PasswordHash);

            if (!needsHashReset)
            {
                try
                {
                    var verify = hasher.VerifyHashedPassword(user, user.PasswordHash!, demoPassword);
                    if (verify == PasswordVerificationResult.Failed)
                    {
                        needsHashReset = true;
                    }
                }
                catch (FormatException)
                {
                    needsHashReset = true;
                }
            }

            if (needsHashReset)
            {
                user.PasswordHash = hasher.HashPassword(user, demoPassword);
            }

            await context.SaveChangesAsync();

            foreach (var roleName in roles)
            {
                if (roleMap.TryGetValue(roleName, out var roleId))
                {
                    var hasRole = await context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && ur.RoleId == roleId);
                    if (!hasRole)
                    {
                        context.UserRoles.Add(new IdentityUserRole<int> { UserId = user.Id, RoleId = roleId });
                        await context.SaveChangesAsync();
                    }
                }
            }
        }
    }
}
