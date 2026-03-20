namespace CacheBenchmarks.Abstractions;

public interface ICacheClient : IAsyncDisposable
{
    string ServiceName { get; }
    string Technology { get; }

    Task InitializeAsync(CancellationToken cancellationToken);
    Task<bool> PingAsync(CancellationToken cancellationToken);

    Task<bool> SetAsync(string key, byte[] value, TimeSpan? ttl, CancellationToken cancellationToken);
    Task<byte[]?> GetAsync(string key, CancellationToken cancellationToken);

    Task<int> SetManyAsync(IReadOnlyList<KeyValuePair<string, byte[]>> pairs, TimeSpan? ttl, CancellationToken cancellationToken);
    Task<Dictionary<string, byte[]?>> GetManyAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken);

    Task<bool> RemoveAsync(string key, CancellationToken cancellationToken);
    Task<int> RemoveManyAsync(IReadOnlyList<string> keys, CancellationToken cancellationToken);

    bool SupportsBatchSet { get; }
    bool SupportsBatchGet { get; }
    bool SupportsPipelining { get; }

    string? GetCapabilityNotes();
}
