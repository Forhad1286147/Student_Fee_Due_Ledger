using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using StudentFeeLedger.Application.Interfaces.Infrastructure;
using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Infrastructure.Caching;

public sealed class RedisIdempotencyService : IIdempotencyService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan LockTtl = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ResultTtl = TimeSpan.FromHours(24);

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisIdempotencyService> _logger;

    public RedisIdempotencyService(IConnectionMultiplexer redis, ILogger<RedisIdempotencyService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<T> ExecuteAsync<T>(
        string scope,
        string? idempotencyKey,
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return await action(ct);
        }

        if (!_redis.IsConnected)
        {
            _logger.LogWarning("Redis is disconnected; executing {Scope} without distributed idempotency cache.", scope);
            return await action(ct);
        }

        var trimmedKey = idempotencyKey.Trim();
        var responseKey = $"idemp:resp:{scope}:{trimmedKey}";
        var lockKey = $"idemp:lock:{scope}:{trimmedKey}";
        var lockToken = Guid.NewGuid().ToString("N");

        try
        {
            var db = _redis.GetDatabase();

            var existing = await db.StringGetAsync(responseKey);
            if (existing.HasValue)
            {
                var cached = JsonSerializer.Deserialize<T>(existing.ToString(), JsonOptions);
                if (cached is not null)
                {
                    return cached;
                }
            }

            var acquired = await db.StringSetAsync(lockKey, lockToken, LockTtl, When.NotExists);
            if (!acquired)
            {
                for (var attempt = 0; attempt < 15; attempt++)
                {
                    await Task.Delay(100, ct);
                    existing = await db.StringGetAsync(responseKey);
                    if (existing.HasValue)
                    {
                        var cached = JsonSerializer.Deserialize<T>(existing.ToString(), JsonOptions);
                        if (cached is not null)
                        {
                            return cached;
                        }
                    }
                }

                throw new ConflictException("Duplicate request is already being processed. Please wait.");
            }

            try
            {
                // Re-check response cache after acquiring lock
                existing = await db.StringGetAsync(responseKey);
                if (existing.HasValue)
                {
                    var cached = JsonSerializer.Deserialize<T>(existing.ToString(), JsonOptions);
                    if (cached is not null)
                    {
                        return cached;
                    }
                }

                var result = await action(ct);
                var serialized = JsonSerializer.Serialize(result, JsonOptions);
                await db.StringSetAsync(responseKey, serialized, ResultTtl);
                return result;
            }
            finally
            {
                await db.KeyDeleteAsync(lockKey);
            }
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis error during idempotency check for {Scope}; proceeding with DB transaction.", scope);
            return await action(ct);
        }
    }
}
