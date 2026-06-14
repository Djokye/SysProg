using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace FileServer;

public class Cache
{
    private readonly IMemoryCache _cache;

    private static readonly ConcurrentDictionary<string, object> _locks = new();

    public Cache()
    {
        _cache = new MemoryCache(new MemoryCacheOptions()
        {
            SizeLimit = 100
        });
    }

    public async Task<byte[]> GetOrAddAsync(string key, Func<Task<byte[]>> valueFactory)
    {
        if (_cache.TryGetValue(key, out byte[]? cached))
        {
            Logger.Info($"CACHE HIT: {key}");
            return cached!;
        }

        object keyLock = _locks.GetOrAdd(key, _ => new object());

        lock (keyLock)
        {
            if (_cache.TryGetValue(key, out cached))
            {
                Logger.Info($"CACHE HIT: {key}");
                return cached!;
            }
        }

        Logger.Info($"CACHE MISS: {key}");

        byte[] value = await valueFactory();

        lock (keyLock)
        {
            if (!_cache.TryGetValue(key, out cached))
            {
                _cache.Set(
                    key,
                    value,
                    new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
                        Size = 1
                    });
            }

            _locks.TryRemove(key, out _);
        }

        return value;
    }
}