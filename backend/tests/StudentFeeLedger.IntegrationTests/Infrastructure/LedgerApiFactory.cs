using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Infrastructure.Persistence;

namespace StudentFeeLedger.IntegrationTests.Infrastructure;

public sealed class MutableClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class LedgerApiFactory : WebApplicationFactory<Program>
{
    public MutableClock Clock { get; } = new();

    public string PostgresConnectionString { get; } =
        Environment.GetEnvironmentVariable("TEST_POSTGRES_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=student_fee_ledger_test;Username=postgres;Password=1234";

    public string RedisConnectionString { get; } =
        Environment.GetEnvironmentVariable("TEST_REDIS_CONNECTION")
        ?? "localhost:6379";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", PostgresConnectionString);
        builder.UseSetting("ConnectionStrings:Redis", RedisConnectionString);
        builder.UseSetting("Database:AutoMigrate", "true");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = PostgresConnectionString,
                ["ConnectionStrings:Redis"] = RedisConnectionString,
                ["Database:AutoMigrate"] = "true"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(Clock);
        });
    }

    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync("""
            TRUNCATE TABLE
                payment_reversals,
                payments,
                enrollment_courses,
                students,
                branch_receipt_counters,
                branches,
                courses,
                programs
            RESTART IDENTITY CASCADE;
            """);
    }
}
