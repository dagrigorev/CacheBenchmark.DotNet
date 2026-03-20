using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace CacheBenchmarks.Clients;

public sealed class RedisCompatibleCacheClient : ICacheClient
{
    private readonly RedisServiceOptions _options;
    private readonly ILogger<RedisCompatibleCacheClient> _logger;
    private ConnectionMultiplexer? _connection;
    private IDatabase? _db;

    public RedisCompatibleCacheClient(string serviceName, RedisServiceOptions options, ILogger<RedisCompatibleCacheClient> logger)
    {
        ServiceName = serviceName;
        _options = options;
        _logger = logger;
    }

    public string ServiceName { get; }
    public string Technology => "RedisProtocol";
    public bool SupportsBatchSet => true;
    public bool SupportsBatchGet => true;
    public bool SupportsPipelining => true;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        if (_connection is not null)
        {
            return;
        }

        var config = ConfigurationOptions.Parse(_options.Endpoint, true);
        config.AbortOnConnectFail = _options.AbortOnConnectFail;
        config.ConnectTimeout = _options.ConnectTimeoutMs;
        config.SyncTimeout = _options.SyncTimeoutMs;
        config.AsyncTimeout = _options.AsyncTimeoutMs;
        config.Ssl = _options.Ssl;

        if (!string.IsNullOrWhiteSpace(_options.Password))
        {
            config.Password = _options.Password;
        }

        if (!string.IsNullOrWhiteSpace(_options.User))
        {
            config.User = _options.User;
        }

        try
        {
            _connection = await ConnectionMultiplexer.ConnectAsync(config);
            _db = _connection.GetDatabase(_options.Database);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to {ServiceName} at {Endpoint}", ServiceName, _options.Endpoint);
            throw;
        }
    }

    public async Task<bool> PingAsync(CancellationToken cancellationToken)
    {
        if (_db is null) throw new InvalidOperationException("Client is not initialized.");
        var latency = await _db.PingAsync();
        return latency >= TimeSpan.Zero;
    }

    public async Task<bool> SetAsync(string key, byte[] value, TimeSpan? ttl, CancellationToken cancellationToken)
    {
        if (_db is null) throw new InvalidOperationException("Client is not initialized.");
        return await _db.StringSetAsync(key, value, ttl);
    }

    public async Task<byte[]?> GetAsync(string key, CancellationToken cancellationToken)
    {
        if (_db is null) throw new InvalidOperationException("Client is not initialized.");
        var value = await _db.StringGetAsync(key);
        if (value.IsNull)
        {
            return null;
        }

        return (byte[])value!;
    }

    public async Task<int> SetManyAsync(IReadOnlyList<KeyValuePair<string, byte[]>> pairs, TimeSpan? ttl, CancellationToken cancellationToken)
    {
        if (_db is null) throw new InvalidOperationException("Client is not initialized.");

        var redisPairs = new KeyValuePair<RedisKey, RedisValue>[pairs.Count];
        for (var i = 0; i < pairs.Count; i++)
        {
            redisPairs[i] = new KeyValuePair<RedisKey, RedisValue>(pairs[i].Key, pairs[i].Value);
        }

        var allSucceeded = await _db.StringSetAsync(redisPairs);
        if (ttl.HasValue)
        {
            var tasks = new Task[pairs.Count];
            for (var i = 0; i < pairs.Count; i++)
            {
                tasks[i] = _db.KeyExpireAsync(pairs[i].Key, ttl);
            }

            await Task.WhenAll(tasks);
        }

        return allSucceeded ? pairs.Count : 0;
    }

    public async Task<Dictionary<string, byte[]?>> GetManyAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken)
    {
        if (_db is null) throw new InvalidOperationException("Client is not initialized.");

        var redisKeys = new RedisKey[keys.Count];
        for (var i = 0; i < keys.Count; i++)
        {
            redisKeys[i] = keys[i];
        }

        var values = await _db.StringGetAsync(redisKeys);
        var result = new Dictionary<string, byte[]?>(keys.Count, StringComparer.Ordinal);
        for (var i = 0; i < keys.Count; i++)
        {
            result[keys[i]] = values[i].IsNull ? null : (byte[])values[i]!;
        }

        return result;
    }

    public async Task<bool> RemoveAsync(string key, CancellationToken cancellationToken)
    {
        if (_db is null) throw new InvalidOperationException("Client is not initialized.");
        return await _db.KeyDeleteAsync(key);
    }

    public async Task<int> RemoveManyAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken)
    {
        if (_db is null) throw new InvalidOperationException("Client is not initialized.");
        var redisKeys = keys.Select(k => (RedisKey)k).ToArray();
        return (int)await _db.KeyDeleteAsync(redisKeys);
    }

    public string? GetCapabilityNotes()
        => "Uses StackExchange.Redis. Batch operations map to MGET/multi-key StringSet where applicable; pipelining is supported by the client model.";

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync();
            _connection.Dispose();
        }
    }
}
