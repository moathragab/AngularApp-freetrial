using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace AngularApp_freetrial.Server.Common.Caching;

public sealed record CacheResult<T>(T Value, bool IsHit);

public interface ICacheService
{
    Task<CacheResult<T>> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan ttl,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

public sealed class RedisCacheService(
    IDistributedCache cache,
    ILogger<RedisCacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<CacheResult<T>> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan ttl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cachedJson = await cache.GetStringAsync(key, cancellationToken);
            if (!string.IsNullOrEmpty(cachedJson))
            {
                var cachedValue = JsonSerializer.Deserialize<T>(cachedJson, JsonOptions);
                if (cachedValue is not null)
                {
                    logger.LogInformation("Redis cache HIT for {CacheKey}", key);
                    return new CacheResult<T>(cachedValue, IsHit: true);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis cache read failed for {CacheKey}; falling back to database", key);
        }

        logger.LogInformation("Redis cache MISS for {CacheKey}", key);
        var freshValue = await factory(cancellationToken);

        if (freshValue is not null)
        {
            try
            {
                var serialized = JsonSerializer.Serialize(freshValue, JsonOptions);
                await cache.SetStringAsync(
                    key,
                    serialized,
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl },
                    cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Redis cache write failed for {CacheKey}", key);
            }
        }

        return new CacheResult<T>(freshValue, IsHit: false);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.RemoveAsync(key, cancellationToken);
            logger.LogInformation("Redis cache INVALIDATED for {CacheKey}", key);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis cache invalidation failed for {CacheKey}", key);
        }
    }
}
