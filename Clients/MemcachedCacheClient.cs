using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using Enyim.Caching;
using Enyim.Caching.Memcached;
using Microsoft.Extensions.Logging;

namespace CacheBenchmarks.Clients;

public sealed class MemcachedCacheClient : ICacheClient
{
    private readonly IMemcachedClient _client;
    private readonly MemcachedServiceOptions _options;
    private readonly ILogger<MemcachedCacheClient> _logger;

    public MemcachedCacheClient(
        IMemcachedClient client,
        MemcachedServiceOptions options,
        ILogger<MemcachedCacheClient> logger)
    {
        _client = client;
        _options = options;
        _logger = logger;
    }

    public string ServiceName => _options.ServiceName;
    public string Technology => "Memcached";
    public bool SupportsBatchSet => false;
    public bool SupportsBatchGet => false;
    public bool SupportsPipelining => false;

    public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public async Task<bool> PingAsync(CancellationToken cancellationToken)
    {
        // У EnyimMemcachedCore нет StatsAsync в IMemcachedClient,
        // поэтому делаем практичный ping через короткий set/get/delete цикл.
        var pingKey = $"__ping__:{Guid.NewGuid():N}";
        var pingValue = new byte[] { 1, 2, 3, 4 };

        try
        {
            var stored = await _client.StoreAsync(StoreMode.Set, pingKey, pingValue, DateTime.Now.Add(TimeSpan.FromSeconds(5)));
            if (!stored)
            {
                return false;
            }

            var loaded = await _client.GetAsync<byte[]>(pingKey);
            await _client.RemoveAsync(pingKey);

            return loaded is not null && loaded.Value.Length == pingValue.Length;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Memcached ping failed");
            return false;
        }
    }

    public Task<bool> SetAsync(string key, byte[] value, TimeSpan? ttl, CancellationToken cancellationToken)
    {
        var expiration = ToExpiration(ttl);
        return _client.StoreAsync(StoreMode.Set, key, value, expiration);
    }

    public async Task<byte[]?> GetAsync(string key, CancellationToken cancellationToken)
        => (await _client.GetAsync<byte[]>(key))?.Value;

    public async Task<int> SetManyAsync(IReadOnlyList<KeyValuePair<string, byte[]>> pairs, TimeSpan? ttl, CancellationToken cancellationToken)
    {
        var success = 0;

        foreach (var pair in pairs)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await SetAsync(pair.Key, pair.Value, ttl, cancellationToken))
            {
                success++;
            }
        }

        return success;
    }

    public async Task<Dictionary<string, byte[]?>> GetManyAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, byte[]?>(keys.Count, StringComparer.Ordinal);

        foreach (var key in keys)
        {
            cancellationToken.ThrowIfCancellationRequested();
            result[key] = await GetAsync(key, cancellationToken);
        }

        return result;
    }

    public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken)
        => _client.RemoveAsync(key);

    public async Task<int> RemoveManyAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken)
    {
        var removed = 0;

        foreach (var key in keys)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await RemoveAsync(key, cancellationToken))
            {
                removed++;
            }
        }

        return removed;
    }

    public string? GetCapabilityNotes()
        => "Using EnyimMemcachedCore async client. Batch get/set are emulated as repeated async operations; no Redis-equivalent pipeline is exposed through this adapter.";

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static DateTime ToExpiration(TimeSpan? ttl)
    {
        if (ttl is null || ttl.Value <= TimeSpan.Zero)
        {
            return default;
        }

        return DateTime.Now.Add(ttl.Value);
    }
}