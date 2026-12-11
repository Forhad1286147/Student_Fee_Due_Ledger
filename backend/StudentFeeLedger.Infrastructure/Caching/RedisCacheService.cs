using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using StudentFeeLedger.Application.Interfaces.Infrastructure;

namespace StudentFeeLedger.Infrastructure.Caching;

public sealed class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<T> GetOrSetAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan ttl,
        CancellationToken ct = default)
    {
        if (!_redis.IsConnected)
        {
            return await factory(ct);
        }

        try
        {
            var db = _redis.GetDatabase();
            var cached = await db.StringGetAsync(key);
            if (cached.HasValue)
            {
                var deserialized = JsonSerializer.Deserialize<T>(cached.ToString(), JsonOptions);
                if (deserialized is not null)
                {
                    return deserialized;
                }
            }

            var value = await factory(ct);
            var serialized = JsonSerializer.Serialize(value, JsonOptions);
            await db.StringSetAsync(key, serialized, ttl);
            return value;
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis unavailable for cache key {CacheKey}; falling back to database.", key);
            return await factory(ct);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        if (!_redis.IsConnected)
        {
            return;
        }

        try
        {
            var db = _redis.GetDatabase();
            await db.KeyDeleteAsync(key);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Failed to invalidate Redis cache key {CacheKey}.", key);
        }
    }
}
