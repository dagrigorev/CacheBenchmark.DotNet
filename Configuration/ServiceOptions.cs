namespace CacheBenchmarks.Configuration;

public sealed class RedisServiceOptions
{
    public string Endpoint { get; set; } = "localhost:6379";
    public string? Password { get; set; }
    public string? User { get; set; }
    public int Database { get; set; } = 0;
    public int ConnectTimeoutMs { get; set; } = 5000;
    public int SyncTimeoutMs { get; set; } = 5000;
    public int AsyncTimeoutMs { get; set; } = 5000;
    public bool Ssl { get; set; } = false;
    public bool AbortOnConnectFail { get; set; } = false;
}

public sealed class MemcachedServiceOptions
{
    public string Endpoint { get; set; } = "localhost:11211";
    public int ConnectTimeoutMs { get; set; } = 5000;
    public string ServiceName { get; set; } = "Memcached";
}
