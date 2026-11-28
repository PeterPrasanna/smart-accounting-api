
using Accounting.Infrastructure.Identity;
using Accounting.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Testcontainers.MsSql;
using Xunit;

namespace Accounting.IntegrationTests.Infrastructure;

public class AccountingApiFactory
    : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail =
        "admin@integration.test";

    public const string AdminPassword =
        "IntegrationTest_Admin123!";

    private readonly MsSqlContainer _container =
        new MsSqlBuilder()
            .WithImage(
                "mcr.microsoft.com/mssql/server:2022-latest")
            .Build();

    private Dictionary<string, string?> GetTestSettings()
    {
        return new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                _container.GetConnectionString(),

            ["Jwt:Issuer"] =
                "SmartAccountingTests",

            ["Jwt:Audience"] =
                "SmartAccountingTestsApi",

            ["Jwt:SecretKey"] =
                "IntegrationTestsOnly_SecretKey_1234567890",

            ["Jwt:ExpirationMinutes"] = "60",

            ["Database:SeedDemoData"] = "false",

            ["Database:SeedIdentity"] = "false",

            ["SeedAdmin:Email"] = AdminEmail,

            ["SeedAdmin:Password"] = AdminPassword
        };
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config =>
        {
            config.AddInMemoryCollection(GetTestSettings());
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(GetTestSettings());
        });
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AccountingDbContext>();

        await context.Database.MigrateAsync();

        var seeder = scope.ServiceProvider
            .GetRequiredService<IdentitySeeder>();

        await seeder.SeedAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            await _container.DisposeAsync();
        }
    }
}
