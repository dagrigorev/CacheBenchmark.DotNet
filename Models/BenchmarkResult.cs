namespace CacheBenchmarks.Models;

public sealed class BenchmarkResult
{
    public required string ServiceName { get; init; }
    public required string ScenarioName { get; init; }
    public string? WorkloadProfile { get; init; }
    public int PayloadSizeBytes { get; init; }
    public int Concurrency { get; init; }
    public int Operations { get; init; }
    public int Successes { get; init; }
    public int Failures { get; init; }
    public double ElapsedMs { get; init; }
    public double AvgLatencyMs { get; init; }
    public double MinLatencyMs { get; init; }
    public double MaxLatencyMs { get; init; }
    public double MedianLatencyMs { get; init; }
    public double P95LatencyMs { get; init; }
    public double P99LatencyMs { get; init; }
    public double OpsPerSec { get; init; }
    public double ThroughputMBps { get; init; }
    public long PayloadBytes { get; init; }
    public long EstimatedSentBytes { get; init; }
    public long EstimatedReceivedBytes { get; init; }
    public long? ObservedSentBytes { get; init; }
    public long? ObservedReceivedBytes { get; init; }
    public long EffectiveTotalTrafficBytes { get; init; }
    public double TrafficPerOperationBytes { get; init; }
    public string? Notes { get; init; }
    public int RepeatIndex { get; init; }
    public int? BatchSize { get; init; }
    public DateTimeOffset TimestampUtc { get; init; } = DateTimeOffset.UtcNow;
}
