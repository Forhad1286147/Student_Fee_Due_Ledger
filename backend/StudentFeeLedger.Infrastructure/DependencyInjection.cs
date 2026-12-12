using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using StackExchange.Redis;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Application.Interfaces.Repositories;
using StudentFeeLedger.Infrastructure.Caching;
using StudentFeeLedger.Infrastructure.HealthChecks;
using StudentFeeLedger.Infrastructure.Persistence;
using StudentFeeLedger.Infrastructure.Persistence.Repositories;
using StudentFeeLedger.Infrastructure.Time;

namespace StudentFeeLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var resolvedConfig = sp.GetRequiredService<IConfiguration>();
            var postgresConnection = ResolvePostgresConnectionString(resolvedConfig);
            options.UseNpgsql(postgresConnection, npgsql =>
            {
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
            });
        });

        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var resolvedConfig = sp.GetRequiredService<IConfiguration>();
            var redisConnection = ResolveRedisConnectionString(resolvedConfig);
            var options = ConfigurationOptions.Parse(redisConnection);
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IBranchRepository, BranchRepository>();
        services.AddScoped<IProgramRepository, ProgramRepository>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IBranchReceiptCounterRepository, BranchReceiptCounterRepository>();

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ICacheService, RedisCacheService>();
        services.AddSingleton<IIdempotencyService, RedisIdempotencyService>();

        services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgresql")
            .AddCheck<RedisHealthCheck>("redis");

        return services;
    }

    public static string ResolvePostgresConnectionString(IConfiguration configuration)
    {
        var raw = configuration.GetConnectionString("DefaultConnection")
                  ?? configuration["DATABASE_URL"]
                  ?? "Host=localhost;Port=5432;Database=student_fee_ledger;Username=postgres;Password=postgres";

        if (raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(raw);
            var userInfo = uri.UserInfo.Split(':', 2);
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = uri.Host,
                Port = uri.Port > 0 ? uri.Port : 5432,
                Database = uri.AbsolutePath.TrimStart('/'),
                Username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty,
                Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty
            };
            return builder.ConnectionString;
        }

        return raw;
    }

    public static string ResolveRedisConnectionString(IConfiguration configuration)
    {
        var raw = configuration.GetConnectionString("Redis")
                  ?? configuration["REDIS_URL"]
                  ?? "localhost:6379";

        if (raw.StartsWith("redis://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(raw);
            var port = uri.Port > 0 ? uri.Port : 6379;
            return $"{uri.Host}:{port}";
        }

        return raw;
    }
}
