using CacheBenchmarks.Models;

namespace CacheBenchmarks.Abstractions;

public interface IReportWriter
{
    Task WriteAsync(BenchmarkRunSummary summary, CancellationToken cancellationToken);
}
