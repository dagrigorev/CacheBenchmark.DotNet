namespace CacheBenchmarks.Models;

public readonly record struct TrafficEstimate(
    long PayloadBytes,
    long EstimatedSentBytes,
    long EstimatedReceivedBytes
);
