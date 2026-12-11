using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace StudentFeeLedger.Infrastructure.HealthChecks;

public sealed class RedisHealthCheck : IHealthCheck
{
    private readonly IConnectionMultiplexer _redis;

    public RedisHealthCheck(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (!_redis.IsConnected)
            {
                return HealthCheckResult.Degraded("Redis is not connected; running with database fallback.");
            }

            var latency = await _redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"Redis is healthy (ping: {latency.TotalMilliseconds:F1} ms).");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded("Redis ping failed; running with database fallback.", ex);
        }
    }
}
