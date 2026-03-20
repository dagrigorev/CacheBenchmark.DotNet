using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Utilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CacheBenchmarks.Services;

public sealed class DatasetManager
{
    private readonly BenchmarkOptions _options;
    private readonly DataGenerator _dataGenerator;
    private readonly ILogger<DatasetManager> _logger;

    public DatasetManager(IOptions<BenchmarkOptions> options, DataGenerator dataGenerator, ILogger<DatasetManager> logger)
    {
        _options = options.Value;
        _dataGenerator = dataGenerator;
        _logger = logger;
    }

    public async Task PreloadAsync(ICacheClient client, string scope, int count, int payloadSizeBytes, CancellationToken cancellationToken)
    {
        var ttl = TimeSpan.FromSeconds(_options.TtlSeconds);
        var pairs = _dataGenerator.CreatePairs(scope, count, payloadSizeBytes);
        foreach (var chunk in Chunk(pairs, 500))
        {
            if (client.SupportsBatchSet) await client.SetManyAsync(chunk, ttl, cancellationToken);
            else foreach (var pair in chunk) await client.SetAsync(pair.Key, pair.Value, ttl, cancellationToken);
        }
        _logger.LogInformation("Preloaded {Count} items into {ServiceName} for scope {Scope}", count, client.ServiceName, scope);
    }

    public async Task CleanupAsync(ICacheClient client, string scope, int count, CancellationToken cancellationToken)
    {
        var keys = _dataGenerator.GenerateKeys(scope, count);
        foreach (var chunk in Chunk(keys, 500))
        {
            await client.RemoveManyAsync(chunk, cancellationToken);
        }
        _logger.LogInformation("Cleanup completed for {ServiceName}, scope {Scope}", client.ServiceName, scope);
    }

    private static List<T[]> Chunk<T>(IReadOnlyList<T> source, int size)
    {
        var result = new List<T[]>();
        for (var i = 0; i < source.Count; i += size)
        {
            var len = Math.Min(size, source.Count - i);
            var chunk = new T[len];
            for (var j = 0; j < len; j++) chunk[j] = source[i + j];
            result.Add(chunk);
        }
        return result;
    }
}
