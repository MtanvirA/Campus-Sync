using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using CampusSync.Web.Data;

namespace CampusSync.Tests;

public class CampusSyncTestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        TestIdentityInitializer.EnsureTestAccountsInitializedAsync().GetAwaiter().GetResult();
        return host;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var testConn = TestConfiguration.GetTestConnectionString();

        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, configBuilder) =>
        {
            // Override the primary connection string to route all application DbContext instances to CampusSyncTestDB
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:CampusSyncConnection"] = testConn,
                ["ConnectionStrings:TestDatabase"] = testConn
            });
        });

        builder.ConfigureServices(services =>
        {
            // Replace DbContextOptions with Test DB options
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<CampusSyncDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<CampusSyncDbContext>(options =>
            {
                options.UseSqlServer(testConn, sqlOptions =>
                {
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                });
            });
        });
    }
}
