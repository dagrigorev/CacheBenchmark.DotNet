using CacheBenchmarks.Models;

namespace CacheBenchmarks.Abstractions;

public interface ITrafficEstimator
{
    string Technology { get; }

    TrafficEstimate EstimateSet(string key, int payloadSizeBytes, int valueCount = 1);
    TrafficEstimate EstimateGet(string key, int payloadSizeBytes, bool hit, int valueCount = 1);
    TrafficEstimate EstimateDelete(string key, int valueCount = 1);

    string Notes { get; }
}
