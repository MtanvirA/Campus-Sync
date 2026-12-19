using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace CampusSync.Tests;

public static class TestConfiguration
{
    private static string? _testConnectionString;

    public static string GetTestConnectionString()
    {
        if (_testConnectionString != null)
        {
            return _testConnectionString;
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Test.json", optional: true)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("TestDatabase")
            ?? configuration["ConnectionStrings:TestDatabase"]
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__TestDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "FAIL FAST: Dedicated test connection string 'ConnectionStrings:TestDatabase' was not found. " +
                "Integration tests require an isolated test database (CampusSyncTestDB) and must never run against " +
                "the development database (CampusSyncDB). Please ensure 'ConnectionStrings:TestDatabase' is configured.");
        }

        // Parse connection string and strictly allowlist CampusSyncTestDB only
        var sqlBuilder = new SqlConnectionStringBuilder(connectionString);
        if (!string.Equals(sqlBuilder.InitialCatalog, "CampusSyncTestDB", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"FAIL FAST: 'ConnectionStrings:TestDatabase' targets '{sqlBuilder.InitialCatalog}' instead of 'CampusSyncTestDB'! " +
                "Integration tests MUST target the dedicated 'CampusSyncTestDB' database only.");
        }

        _testConnectionString = connectionString;
        return _testConnectionString;
    }

    public static string? GetDemoPassword()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Test.json", optional: true)
            .AddJsonFile("appsettings.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        return configuration["CampusSync:DemoPassword"]
            ?? configuration["CampusSync:DefaultDevPassword"]
            ?? configuration["CampusSyncDemoPassword"]
            ?? configuration["DemoPassword"]
            ?? Environment.GetEnvironmentVariable("CAMPUSSYNC_DEMO_PASSWORD")
            ?? Environment.GetEnvironmentVariable("CampusSync__DemoPassword")
            ?? "CampusSync2026!#";
    }
}
