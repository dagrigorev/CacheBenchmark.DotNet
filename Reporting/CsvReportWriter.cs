using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using CacheBenchmarks.Configuration;
using System.Text;

namespace CacheBenchmarks.Reporting;

public sealed class CsvReportWriter : IReportWriter
{
    private readonly BenchmarkOptions _options;
    public CsvReportWriter(IOptions<BenchmarkOptions> options) => _options = options.Value;

    public async Task WriteAsync(BenchmarkRunSummary summary, CancellationToken cancellationToken)
    {
        var path = _options.Output.CsvPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var sb = new StringBuilder();
        sb.AppendLine("serviceName,scenarioName,workloadProfile,payloadSizeBytes,concurrency,operations,successes,failures,elapsedMs,avgLatencyMs,minLatencyMs,maxLatencyMs,medianLatencyMs,p95LatencyMs,p99LatencyMs,opsPerSec,throughputMBps,payloadBytes,estimatedSentBytes,estimatedReceivedBytes,observedSentBytes,observedReceivedBytes,effectiveTotalTrafficBytes,trafficPerOperationBytes,batchSize,repeatIndex,notes");

        foreach (var r in summary.Results)
        {
            sb.AppendLine(string.Join(",",
                Escape(r.ServiceName), Escape(r.ScenarioName), Escape(r.WorkloadProfile), r.PayloadSizeBytes, r.Concurrency, r.Operations, r.Successes, r.Failures,
                r.ElapsedMs.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.AvgLatencyMs.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.MinLatencyMs.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.MaxLatencyMs.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.MedianLatencyMs.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.P95LatencyMs.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.P99LatencyMs.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.OpsPerSec.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.ThroughputMBps.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.PayloadBytes, r.EstimatedSentBytes, r.EstimatedReceivedBytes,
                r.ObservedSentBytes?.ToString() ?? "", r.ObservedReceivedBytes?.ToString() ?? "",
                r.EffectiveTotalTrafficBytes,
                r.TrafficPerOperationBytes.ToString("F6", System.Globalization.CultureInfo.InvariantCulture),
                r.BatchSize?.ToString() ?? "", r.RepeatIndex, Escape(r.Notes)));
        }

        await File.WriteAllTextAsync(path, sb.ToString(), cancellationToken);
    }

    private static string Escape(string? value)
    {
        value ??= string.Empty;
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
