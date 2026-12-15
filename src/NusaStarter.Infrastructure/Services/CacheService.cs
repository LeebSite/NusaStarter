using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using NusaStarter.Application.Common.Interfaces;

namespace NusaStarter.Infrastructure.Services;

// Cache di atas IDistributedCache. Tanpa Redis, DI memasang
// distributed memory cache. Bila ConnectionStrings:Redis diisi,
// implementasi yang sama berjalan di atas Redis.
public class CacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ConcurrentDictionary<string, byte> _knownKeys = new();

    public CacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<T?> GetOrCreateAsync<T>(
        string key, Func<CancellationToken, Task<T>> factory,
        TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetStringAsync(key, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cached))
        {
            return JsonSerializer.Deserialize<T>(cached);
        }

        var value = await factory(cancellationToken);
        if (value is not null)
        {
            _knownKeys[key] = 0;
            await _cache.SetStringAsync(
                key, JsonSerializer.Serialize(value),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiration },
                cancellationToken);
        }

        return value;
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        // Daftar key yang pernah dibuat proses ini. Cukup untuk
        // invalidasi daftar Products pada satu instance aplikasi.
        foreach (var key in _knownKeys.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
        {
            _knownKeys.TryRemove(key, out _);
            await _cache.RemoveAsync(key, cancellationToken);
        }
    }
}
