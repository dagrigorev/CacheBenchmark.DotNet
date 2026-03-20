using CacheBenchmarks.Models;

namespace CacheBenchmarks.Abstractions;

public interface IBenchmarkScenario
{
    string Name { get; }
    bool IsEnabled(BenchmarkOptionsLike options);
    Task<IReadOnlyList<BenchmarkResult>> RunAsync(BenchmarkContext context, CancellationToken cancellationToken);
}

public sealed record BenchmarkOptionsLike(
    IReadOnlyCollection<string> EnabledScenarios
);
