using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Services;
using CacheBenchmarks.Traffic;
using CacheBenchmarks.Utilities;

namespace CacheBenchmarks.Models;

public sealed class BenchmarkContext
{
    public required BenchmarkOptions Options { get; init; }
    public required IReadOnlyList<ICacheClient> Clients { get; init; }
    public required DataGenerator DataGenerator { get; init; }
    public required DatasetManager DatasetManager { get; init; }
    public required TrafficEstimatorResolver TrafficEstimators { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
