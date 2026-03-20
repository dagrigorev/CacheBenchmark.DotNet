using CacheBenchmarks.Models;
using CacheBenchmarks.Utilities;

namespace CacheBenchmarks.Metrics;

public sealed class MetricsCollector
{
    private readonly List<double> _latencies = new();
    private readonly List<string> _notes = new();
    private long _payloadBytes;
    private long _estimatedSentBytes;
    private long _estimatedReceivedBytes;
    private long? _observedSentBytes;
    private long? _observedReceivedBytes;
    private int _successes;
    private int _failures;

    public void Add(OperationOutcome outcome)
    {
        _latencies.Add(outcome.LatencyMs);
        if (outcome.Success) _successes++; else _failures++;
        _payloadBytes += outcome.PayloadBytes;
        _estimatedSentBytes += outcome.EstimatedSentBytes;
        _estimatedReceivedBytes += outcome.EstimatedReceivedBytes;
        _observedSentBytes = (_observedSentBytes ?? 0) + (outcome.ObservedSentBytes ?? 0);
        _observedReceivedBytes = (_observedReceivedBytes ?? 0) + (outcome.ObservedReceivedBytes ?? 0);
        if (!string.IsNullOrWhiteSpace(outcome.Note)) _notes.Add(outcome.Note!);
    }

    public BenchmarkResult Build(string serviceName, string scenarioName, string? workloadProfile, int payloadSizeBytes, int concurrency, int operations, int repeatIndex, double elapsedMs, int? batchSize = null)
    {
        var avgLatency = _latencies.Count == 0 ? 0 : _latencies.Average();
        var minLatency = _latencies.Count == 0 ? 0 : _latencies.Min();
        var maxLatency = _latencies.Count == 0 ? 0 : _latencies.Max();
        var median = PercentileCalculator.Percentile(_latencies, 0.50);
        var p95 = PercentileCalculator.Percentile(_latencies, 0.95);
        var p99 = PercentileCalculator.Percentile(_latencies, 0.99);
        var elapsedSeconds = elapsedMs / 1000.0;
        var opsPerSec = elapsedSeconds <= 0 ? 0 : operations / elapsedSeconds;
        var effectiveSent = _observedSentBytes ?? _estimatedSentBytes;
        var effectiveReceived = _observedReceivedBytes ?? _estimatedReceivedBytes;
        var effectiveTotal = effectiveSent + effectiveReceived;
        var throughputMBps = elapsedSeconds <= 0 ? 0 : (effectiveTotal / 1024d / 1024d) / elapsedSeconds;
        var uniqueNotes = string.Join(" | ", _notes.Distinct(StringComparer.Ordinal));

        return new BenchmarkResult
        {
            ServiceName = serviceName,
            ScenarioName = scenarioName,
            WorkloadProfile = workloadProfile,
            PayloadSizeBytes = payloadSizeBytes,
            Concurrency = concurrency,
            Operations = operations,
            Successes = _successes,
            Failures = _failures,
            ElapsedMs = elapsedMs,
            AvgLatencyMs = avgLatency,
            MinLatencyMs = minLatency,
            MaxLatencyMs = maxLatency,
            MedianLatencyMs = median,
            P95LatencyMs = p95,
            P99LatencyMs = p99,
            OpsPerSec = opsPerSec,
            ThroughputMBps = throughputMBps,
            PayloadBytes = _payloadBytes,
            EstimatedSentBytes = _estimatedSentBytes,
            EstimatedReceivedBytes = _estimatedReceivedBytes,
            ObservedSentBytes = _observedSentBytes,
            ObservedReceivedBytes = _observedReceivedBytes,
            EffectiveTotalTrafficBytes = effectiveTotal,
            TrafficPerOperationBytes = operations == 0 ? 0 : (double)effectiveTotal / operations,
            Notes = uniqueNotes,
            RepeatIndex = repeatIndex,
            BatchSize = batchSize
        };
    }
}
