using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Models;

namespace CacheBenchmarks.Reporting;

public sealed class ConsoleReportWriter : IReportWriter
{
    public Task WriteAsync(BenchmarkRunSummary summary, CancellationToken cancellationToken)
    {
        Console.WriteLine();
        Console.WriteLine("=== BENCHMARK RESULTS ===");
        Console.WriteLine($"Started : {summary.StartedAtUtc:O}");
        Console.WriteLine($"Finished: {summary.FinishedAtUtc:O}");
        Console.WriteLine();

        Console.WriteLine($"{Pad("Service", 12)}{Pad("Scenario", 24)}{Pad("Payload", 10)}{Pad("Conc", 6)}{Pad("Ops", 8)}{Pad("Succ", 8)}{Pad("Fail", 8)}{Pad("Avg ms", 10)}{Pad("P95 ms", 10)}{Pad("P99 ms", 10)}{Pad("Ops/s", 12)}{Pad("MB/s", 10)}");
        Console.WriteLine(new string('-', 128));

        foreach (var r in summary.Results.OrderBy(x => x.ServiceName).ThenBy(x => x.ScenarioName).ThenBy(x => x.PayloadSizeBytes).ThenBy(x => x.Concurrency))
        {
            Console.WriteLine($"{Pad(r.ServiceName, 12)}{Pad(r.ScenarioName, 24)}{Pad(r.PayloadSizeBytes.ToString(), 10)}{Pad(r.Concurrency.ToString(), 6)}{Pad(r.Operations.ToString(), 8)}{Pad(r.Successes.ToString(), 8)}{Pad(r.Failures.ToString(), 8)}{Pad(r.AvgLatencyMs.ToString("F3"), 10)}{Pad(r.P95LatencyMs.ToString("F3"), 10)}{Pad(r.P99LatencyMs.ToString("F3"), 10)}{Pad(r.OpsPerSec.ToString("F1"), 12)}{Pad(r.ThroughputMBps.ToString("F2"), 10)}");
        }

        Console.WriteLine();
        return Task.CompletedTask;
    }

    private static string Pad(string value, int width) => value.Length >= width ? value[..width] : value.PadRight(width);
}
