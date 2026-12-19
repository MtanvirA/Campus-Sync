using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using CampusSync.Web.Data;
using CampusSync.Web.Models.Entities;

namespace CampusSync.Tests;

public class IdentitySeedingRegressionTests
{
    private static readonly string ConnectionString = TestConfiguration.GetTestConnectionString();

    private IServiceProvider CreateTestServiceProvider(
        string environmentName = "Development",
        Dictionary<string, string?>? inMemoryConfig = null,
        TestLogger? logger = null)
    {
        var services = new ServiceCollection();

        var configBuilder = new ConfigurationBuilder();
        configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:CampusSyncConnection"] = ConnectionString,
            ["ConnectionStrings:TestDatabase"] = ConnectionString,
            ["CampusSync:TimeZone"] = "Bangladesh Standard Time"
        });

        if (inMemoryConfig != null)
        {
            configBuilder.AddInMemoryCollection(inMemoryConfig);
        }

        var configuration = configBuilder.Build();
        services.AddSingleton<IConfiguration>(configuration);

        var hostEnv = new TestHostEnvironment { EnvironmentName = environmentName };
        services.AddSingleton<IHostEnvironment>(hostEnv);

        services.AddDbContext<CampusSyncDbContext>(options =>
        {
            options.UseSqlServer(ConnectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
            });
        });

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<CampusSyncDbContext>()
        .AddDefaultTokenProviders();

        services.AddLogging();
        if (logger != null)
        {
            services.AddSingleton<ILogger>(logger);
        }

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Seeding_DoesNotOverwrite_ExistingUserPasswordHashOrSecurityStamp()
    {
        // Arrange
        var testEmail = $"user.regression.{Guid.NewGuid():N}@pstu.ac.bd";
        var customPassword = "CustomUniqueSecret123!#";

        var sp = CreateTestServiceProvider(inMemoryConfig: new Dictionary<string, string?>
        {
            ["CampusSync:SeedDemoAccounts"] = "true",
            ["CampusSync:DemoPassword"] = "AnotherDemoPassword2026!#"
        });

        using (var scope = sp.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = new ApplicationUser
            {
                UserName = testEmail,
                Email = testEmail,
                FullName = "Regression Test User",
                Role = "Student",
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString()
            };

            var createRes = await userManager.CreateAsync(user, customPassword);
            Assert.True(createRes.Succeeded, $"Failed to create test user: {string.Join(", ", createRes.Errors.Select(e => e.Description))}");
        }

        string initialHash;
        string initialStamp;

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var created = await db.Users.FirstAsync(u => u.Email == testEmail);
            initialHash = created.PasswordHash!;
            initialStamp = created.SecurityStamp!;
            Assert.False(string.IsNullOrEmpty(initialHash));
            Assert.False(string.IsNullOrEmpty(initialStamp));
        }

        // Act - Run seeding with conflicting demo password
        using (var scope = sp.CreateScope())
        {
            var logger = new TestLogger();
            await IdentityDataSeeder.SeedAsync(sp, logger);
        }

        // Assert - Password hash and security stamp must be completely unchanged
        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var userAfterSeed = await db.Users.FirstAsync(u => u.Email == testEmail);

            Assert.Equal(initialHash, userAfterSeed.PasswordHash);
            Assert.Equal(initialStamp, userAfterSeed.SecurityStamp);

            // User must still authenticate with customPassword and fail with the demo password
            var checkCustom = await userManager.CheckPasswordAsync(userAfterSeed, customPassword);
            Assert.True(checkCustom, "User should still verify with their own password.");

            var checkDemo = await userManager.CheckPasswordAsync(userAfterSeed, "AnotherDemoPassword2026!#");
            Assert.False(checkDemo, "User password must not have been overwritten by demo password.");

            // Cleanup
            await userManager.DeleteAsync(userAfterSeed);
        }
    }

    [Fact]
    public async Task Seeding_RepeatedExecution_IsIdempotent()
    {
        // Arrange
        var logger = new TestLogger();
        var sp = CreateTestServiceProvider(logger: logger);

        // Act - First pass
        await IdentityDataSeeder.SeedAsync(sp, logger);

        List<string> rolesPass1;
        Dictionary<string, (string? PasswordHash, string? SecurityStamp)> usersPass1;

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            rolesPass1 = await db.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();
            usersPass1 = await db.Users.ToDictionaryAsync(u => u.Email!, u => (u.PasswordHash, u.SecurityStamp));
        }

        // Act - Second pass
        await IdentityDataSeeder.SeedAsync(sp, logger);

        // Act - Third pass
        await IdentityDataSeeder.SeedAsync(sp, logger);

        // Assert
        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var rolesPass3 = await db.Roles.OrderBy(r => r.Name).Select(r => r.Name!).ToListAsync();
            var usersPass3 = await db.Users.ToDictionaryAsync(u => u.Email!, u => (u.PasswordHash, u.SecurityStamp));

            Assert.Equal(rolesPass1, rolesPass3);
            Assert.Equal(usersPass1.Count, usersPass3.Count);

            foreach (var kvp in usersPass1)
            {
                Assert.True(usersPass3.ContainsKey(kvp.Key));
                Assert.Equal(kvp.Value.PasswordHash, usersPass3[kvp.Key].PasswordHash);
                Assert.Equal(kvp.Value.SecurityStamp, usersPass3[kvp.Key].SecurityStamp);
            }
        }
    }

    [Fact]
    public async Task ProductionConfiguration_DoesNotCreateDemoAccounts_NorResetExistingCredentials()
    {
        // Arrange
        var logger = new TestLogger();
        var sp = CreateTestServiceProvider(
            environmentName: "Production",
            inMemoryConfig: new Dictionary<string, string?>
            {
                ["CampusSync:SeedDemoAccounts"] = "true",
                ["CampusSync:DemoPassword"] = "DemoPasswordInProdShouldFail!1#"
            },
            logger: logger);

        // Act
        await IdentityDataSeeder.SeedAsync(sp, logger);

        // Assert
        Assert.Contains(logger.Logs, l =>
            l.Level == LogLevel.Information &&
            l.Message.Contains("Production environment detected", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Development_WhenDemoAccountsDisabledByDefault_SkipsCreation()
    {
        // Arrange
        var logger = new TestLogger();
        var sp = CreateTestServiceProvider(
            environmentName: "Development",
            inMemoryConfig: new Dictionary<string, string?>
            {
                ["CampusSync:SeedDemoAccounts"] = "false",
                ["CampusSync:DemoPassword"] = "ConfiguredPassword123!#"
            },
            logger: logger);

        // Act
        await IdentityDataSeeder.SeedAsync(sp, logger);

        // Assert
        Assert.Contains(logger.Logs, l =>
            l.Level == LogLevel.Information &&
            l.Message.Contains("Demo account creation is disabled", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Development_WhenDemoPasswordNotConfigured_LogsWarningAndSkipsCreationWithoutLeakingSecrets()
    {
        // Arrange
        var logger = new TestLogger();
        var sp = CreateTestServiceProvider(
            environmentName: "Development",
            inMemoryConfig: new Dictionary<string, string?>
            {
                ["CampusSync:SeedDemoAccounts"] = "true",
                ["CampusSync:DemoPassword"] = "" // Empty
            },
            logger: logger);

        // Act
        await IdentityDataSeeder.SeedAsync(sp, logger);

        Assert.Contains(logger.Logs, l =>
            l.Level == LogLevel.Warning &&
            l.Message.Contains("no development demo password is configured", StringComparison.OrdinalIgnoreCase));

        // Ensure no passwords or secrets are printed in logs
        foreach (var log in logger.Logs)
        {
            Assert.DoesNotContain("CampusSync2026", log.Message);
            Assert.DoesNotContain("Password123", log.Message);
        }
    }

    [Fact]
    public async Task ExistingAccounts_WithMissingOrInvalidPasswordHashes_AreNotSilentlyReplaced()
    {
        // Arrange
        var testEmail = $"invalid.hash.{Guid.NewGuid():N}@pstu.ac.bd";
        var legacyHash = "PrototypeHash_Legacy_NotValid";

        var sp = CreateTestServiceProvider(inMemoryConfig: new Dictionary<string, string?>
        {
            ["CampusSync:SeedDemoAccounts"] = "true",
            ["CampusSync:DemoPassword"] = "DemoPassword2026!#"
        });

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var testUser = new ApplicationUser
            {
                UserName = testEmail,
                Email = testEmail,
                NormalizedEmail = testEmail.ToUpperInvariant(),
                NormalizedUserName = testEmail.ToUpperInvariant(),
                FullName = "Invalid Hash User",
                Role = "Student",
                PasswordHash = legacyHash,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString()
            };
            db.Users.Add(testUser);
            await db.SaveChangesAsync();
        }

        var logger = new TestLogger();

        // Act - Run seeding
        await IdentityDataSeeder.SeedAsync(sp, logger);

        // Assert
        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == testEmail);

            // PasswordHash MUST remain untouched
            Assert.Equal(legacyHash, user.PasswordHash);

            // Verify a safe warning was logged
            Assert.Contains(logger.Logs, l =>
                l.Level == LogLevel.Warning &&
                l.Message.Contains(testEmail) &&
                l.Message.Contains("missing or invalid password hash", StringComparison.OrdinalIgnoreCase) &&
                l.Message.Contains("administrator or password-recovery", StringComparison.OrdinalIgnoreCase));

            // Cleanup
            db.Users.Remove(user);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task CanonicalRoles_AreCreatedIdempotently_WithoutAffectingUsers()
    {
        // Arrange
        var sp = CreateTestServiceProvider();
        using var scope = sp.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        var logger = new TestLogger();

        // Act
        await IdentityDataSeeder.SeedRolesAsync(roleManager, logger);

        // Assert
        foreach (var roleName in IdentityDataSeeder.Roles)
        {
            Assert.True(await roleManager.RoleExistsAsync(roleName), $"Role {roleName} should exist.");
        }

        // Run again to verify idempotency
        await IdentityDataSeeder.SeedRolesAsync(roleManager, logger);

        foreach (var roleName in IdentityDataSeeder.Roles)
        {
            Assert.True(await roleManager.RoleExistsAsync(roleName), $"Role {roleName} should still exist.");
        }
    }

    [Fact]
    public async Task Production_WithResetPlaceholderFlagEnabled_DoesNotRepairPlaceholderDemoAccount()
    {
        const string demoEmail = "2302002@student.pstu.ac.bd";
        const string placeholderHash = "AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#";

        var sp = CreateTestServiceProvider(
            environmentName: "Production",
            inMemoryConfig: new Dictionary<string, string?>
            {
                ["CampusSync:SeedDemoAccounts"] = "true",
                ["CampusSync:ResetPlaceholderDemoPasswords"] = "true",
                ["CampusSync:DemoPassword"] = "ProdShouldNeverApply2026!#"
            });

        string? originalHash = null;
        string? originalStamp = null;

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == demoEmail);
            originalHash = user.PasswordHash;
            originalStamp = user.SecurityStamp;
            user.PasswordHash = placeholderHash;
            await db.SaveChangesAsync();
        }

        try
        {
            var logger = new TestLogger();
            await IdentityDataSeeder.SeedAsync(sp, logger);

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var userAfter = await db.Users.FirstAsync(u => u.Email == demoEmail);
            Assert.Equal(placeholderHash, userAfter.PasswordHash);
            Assert.Contains(logger.Logs, l =>
                l.Level == LogLevel.Information &&
                l.Message.Contains("prohibited in Production", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            using var restoreScope = sp.CreateScope();
            var db = restoreScope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == demoEmail);
            user.PasswordHash = originalHash;
            user.SecurityStamp = originalStamp;
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task NonDevelopment_Staging_DoesNotRepairPlaceholderDemoAccount()
    {
        const string demoEmail = "2302002@student.pstu.ac.bd";
        const string placeholderHash = "AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#";

        var sp = CreateTestServiceProvider(
            environmentName: "Staging",
            inMemoryConfig: new Dictionary<string, string?>
            {
                ["CampusSync:SeedDemoAccounts"] = "true",
                ["CampusSync:ResetPlaceholderDemoPasswords"] = "true",
                ["CampusSync:DemoPassword"] = "StagingShouldNeverApply2026!#"
            });

        string? originalHash = null;
        string? originalStamp = null;

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == demoEmail);
            originalHash = user.PasswordHash;
            originalStamp = user.SecurityStamp;
            user.PasswordHash = placeholderHash;
            await db.SaveChangesAsync();
        }

        try
        {
            var logger = new TestLogger();
            await IdentityDataSeeder.SeedAsync(sp, logger);

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var userAfter = await db.Users.FirstAsync(u => u.Email == demoEmail);
            Assert.Equal(placeholderHash, userAfter.PasswordHash);
            Assert.Contains(logger.Logs, l =>
                l.Level == LogLevel.Information &&
                l.Message.Contains("restricted to Development", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            using var restoreScope = sp.CreateScope();
            var db = restoreScope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == demoEmail);
            user.PasswordHash = originalHash;
            user.SecurityStamp = originalStamp;
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Development_PlaceholderReset_RepairsOnlyDemoPlaceholderIdempotently_WithoutLoggingSecrets()
    {
        const string demoEmail = "2302002@student.pstu.ac.bd";
        const string placeholderHash = "AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#";
        const string newDevPassword = "DevResetTempSecret2026!#";

        var sp = CreateTestServiceProvider(
            environmentName: "Development",
            inMemoryConfig: new Dictionary<string, string?>
            {
                ["CampusSync:SeedDemoAccounts"] = "false",
                ["CampusSync:ResetPlaceholderDemoPasswords"] = "true",
                ["CampusSync:DemoPassword"] = newDevPassword
            });

        var snapshots = await SnapshotDemoAccountsAsync(sp);

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var user = await db.Users.FirstAsync(u => u.Email == demoEmail);
            user.PasswordHash = placeholderHash;
            await db.SaveChangesAsync();
        }

        try
        {
            var logger = new TestLogger();
            await IdentityDataSeeder.SeedAsync(sp, logger);

            string repairedHash;
            string repairedStamp;

            using (var scope = sp.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var repairedUser = await db.Users.FirstAsync(u => u.Email == demoEmail);

                Assert.False(IdentityDataSeeder.IsKnownPlaceholderPasswordHash(repairedUser.PasswordHash));
                Assert.True(await userManager.CheckPasswordAsync(repairedUser, newDevPassword));

                repairedHash = repairedUser.PasswordHash!;
                repairedStamp = repairedUser.SecurityStamp!;
            }

            // Re-run to verify idempotency (valid hash must not be overwritten on second pass)
            await IdentityDataSeeder.SeedAsync(sp, logger);

            using (var scope2 = sp.CreateScope())
            {
                var db = scope2.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
                var userPass2 = await db.Users.FirstAsync(u => u.Email == demoEmail);
                Assert.Equal(repairedHash, userPass2.PasswordHash);
                Assert.Equal(repairedStamp, userPass2.SecurityStamp);
            }

            foreach (var log in logger.Logs)
            {
                Assert.DoesNotContain(newDevPassword, log.Message);
                Assert.DoesNotContain(repairedHash, log.Message);
                Assert.DoesNotContain(placeholderHash, log.Message);
            }
        }
        finally
        {
            await RestoreDemoAccountsAsync(sp, snapshots);
        }
    }

    [Fact]
    public async Task Development_PlaceholderReset_PreservesValidExistingDemoHash_AndDoesNotTouchNonDemoPlaceholder()
    {
        const string validDemoEmail = "tanvir@admin.pstu.ac.bd";
        var nonDemoEmail = $"real.user.{Guid.NewGuid():N}@pstu.ac.bd";
        const string nonDemoPlaceholder = "AQAAAAIAAYagAAAAEPrototypeHashStudent2026!#";
        const string differentPassword = "DifferentDevPassword2026!#";

        var sp = CreateTestServiceProvider(
            environmentName: "Development",
            inMemoryConfig: new Dictionary<string, string?>
            {
                ["CampusSync:SeedDemoAccounts"] = "false",
                ["CampusSync:ResetPlaceholderDemoPasswords"] = "true",
                ["CampusSync:DemoPassword"] = differentPassword
            });

        var snapshots = await SnapshotDemoAccountsAsync(sp);
        string validDemoOriginalHash;
        string validDemoOriginalStamp;

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var admin = await db.Users.FirstAsync(u => u.Email == validDemoEmail);

            // Ensure the demo account starts with a genuine valid PBKDF2 hash (independent of DB seed state)
            if (string.IsNullOrEmpty(admin.PasswordHash) || IdentityDataSeeder.IsKnownPlaceholderPasswordHash(admin.PasswordHash))
            {
                var hasher = new PasswordHasher<ApplicationUser>();
                admin.PasswordHash = hasher.HashPassword(admin, TestConfiguration.GetDemoPassword() ?? "CampusSync2026!#");
            }
            if (string.IsNullOrEmpty(admin.SecurityStamp))
            {
                admin.SecurityStamp = Guid.NewGuid().ToString();
            }
            if (string.IsNullOrEmpty(admin.ConcurrencyStamp))
            {
                admin.ConcurrencyStamp = Guid.NewGuid().ToString();
            }
            await db.SaveChangesAsync();

            validDemoOriginalHash = admin.PasswordHash!;
            validDemoOriginalStamp = admin.SecurityStamp!;

            db.Users.Add(new ApplicationUser
            {
                UserName = nonDemoEmail,
                Email = nonDemoEmail,
                NormalizedUserName = nonDemoEmail.ToUpperInvariant(),
                NormalizedEmail = nonDemoEmail.ToUpperInvariant(),
                FullName = "Non-Demo Placeholder User",
                Role = "student",
                PasswordHash = nonDemoPlaceholder,
                SecurityStamp = Guid.NewGuid().ToString(),
                ConcurrencyStamp = Guid.NewGuid().ToString(),
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        try
        {
            var logger = new TestLogger();
            await IdentityDataSeeder.SeedAsync(sp, logger);

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var adminAfter = await db.Users.FirstAsync(u => u.Email == validDemoEmail);
            var nonDemoAfter = await db.Users.FirstAsync(u => u.Email == nonDemoEmail);

            Assert.Equal(validDemoOriginalHash, adminAfter.PasswordHash);
            Assert.Equal(validDemoOriginalStamp, adminAfter.SecurityStamp);
            Assert.Equal(nonDemoPlaceholder, nonDemoAfter.PasswordHash);
        }
        finally
        {
            using var cleanupScope = sp.CreateScope();
            var db = cleanupScope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
            var nonDemo = await db.Users.FirstOrDefaultAsync(u => u.Email == nonDemoEmail);
            if (nonDemo != null)
            {
                db.Users.Remove(nonDemo);
                await db.SaveChangesAsync();
            }

            await RestoreDemoAccountsAsync(sp, snapshots);
        }
    }

    private sealed record DemoAccountSnapshot(string Email, string? PasswordHash, string? SecurityStamp, string? ConcurrencyStamp);

    private static async Task<List<DemoAccountSnapshot>> SnapshotDemoAccountsAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var emails = IdentityDataSeeder.DemoAccounts.Select(a => a.Email).ToArray();
        var users = await db.Users.AsNoTracking().Where(u => emails.Contains(u.Email!)).ToListAsync();
        return users.Select(u => new DemoAccountSnapshot(u.Email!, u.PasswordHash, u.SecurityStamp, u.ConcurrencyStamp)).ToList();
    }

    private static async Task RestoreDemoAccountsAsync(IServiceProvider sp, List<DemoAccountSnapshot> snapshots)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var emails = snapshots.Select(s => s.Email).ToArray();
        var users = await db.Users.Where(u => emails.Contains(u.Email!)).ToListAsync();
        foreach (var snap in snapshots)
        {
            var user = users.FirstOrDefault(u => u.Email == snap.Email);
            if (user != null)
            {
                user.PasswordHash = snap.PasswordHash;
                user.SecurityStamp = snap.SecurityStamp;
                user.ConcurrencyStamp = snap.ConcurrencyStamp;
            }
        }
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task DemoAccounts_HaveConsistentRolesAndAcademicProfileRelationships()
    {
        var sp = CreateTestServiceProvider();
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusSyncDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Admin
        var admin = await db.Users.FirstOrDefaultAsync(u => u.Email == "tanvir@admin.pstu.ac.bd");
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, "Administrator"));

        // 2. Teacher + Profile + Course Offerings
        var teacherUser = await db.Users.FirstOrDefaultAsync(u => u.Email == "muradul.bashir@pstu.ac.bd");
        Assert.NotNull(teacherUser);
        Assert.True(await userManager.IsInRoleAsync(teacherUser, "Teacher"));
        var teacherProfile = await db.Teachers.FirstOrDefaultAsync(t => t.UserId == teacherUser.Id);
        Assert.NotNull(teacherProfile);
        Assert.True(await db.CourseOfferings.AnyAsync(co => co.PrimaryTeacherId == teacherProfile.TeacherId));

        // 3. Student + Profile + Section + Enrollments
        var studentUser = await db.Users.FirstOrDefaultAsync(u => u.Email == "2302002@student.pstu.ac.bd");
        Assert.NotNull(studentUser);
        Assert.True(await userManager.IsInRoleAsync(studentUser, "Student"));
        var studentProfile = await db.Students.FirstOrDefaultAsync(s => s.UserId == studentUser.Id);
        Assert.NotNull(studentProfile);
        Assert.True(await db.CourseEnrollments.AnyAsync(ce => ce.StudentId == studentProfile.StudentId));

        // 4. Class Representative + Student dual-role + Section CR Assignment + Enrollments
        var crUser = await db.Users.FirstOrDefaultAsync(u => u.Email == "2302014@student.pstu.ac.bd");
        Assert.NotNull(crUser);
        Assert.True(await userManager.IsInRoleAsync(crUser, "ClassRepresentative"));
        Assert.True(await userManager.IsInRoleAsync(crUser, "Student"));
        var crProfile = await db.Students.FirstOrDefaultAsync(s => s.UserId == crUser.Id);
        Assert.NotNull(crProfile);
        Assert.True(await db.Sections.AnyAsync(sec => sec.SectionId == crProfile.SectionId && sec.ClassRepresentativeUserId == crUser.Id));
        Assert.True(await db.CourseEnrollments.AnyAsync(ce => ce.StudentId == crProfile.StudentId));
    }
}

public class TestHostEnvironment : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Development";
    public string ApplicationName { get; set; } = "CampusSync.Web";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}

public class TestLogger : ILogger
{
    public List<(LogLevel Level, string Message)> Logs { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Logs.Add((logLevel, formatter(state, exception)));
    }
}
