namespace CacheBenchmarks.Models;

public readonly record struct OperationOutcome(
    bool Success,
    double LatencyMs,
    long PayloadBytes,
    long EstimatedSentBytes,
    long EstimatedReceivedBytes,
    long? ObservedSentBytes,
    long? ObservedReceivedBytes,
    string? Note = null
);
