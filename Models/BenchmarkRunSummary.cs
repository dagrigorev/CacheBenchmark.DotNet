using CacheBenchmarks.Configuration;

namespace CacheBenchmarks.Models;

public sealed class BenchmarkRunSummary
{
    public required string HostName { get; init; }
    public required DateTimeOffset StartedAtUtc { get; init; }
    public required DateTimeOffset FinishedAtUtc { get; init; }
    public required BenchmarkOptions Options { get; init; }
    public required IReadOnlyList<BenchmarkResult> Results { get; init; }
    public required Dictionary<string, string> Metadata { get; init; }
}
