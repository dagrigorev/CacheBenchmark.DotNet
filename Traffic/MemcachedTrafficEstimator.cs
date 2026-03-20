using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Models;
using System.Text;

namespace CacheBenchmarks.Traffic;

public sealed class MemcachedTrafficEstimator : ITrafficEstimator
{
    public string Technology => "Memcached";
    public string Notes => "Estimated wire bytes are text protocol approximations for get/set/delete commands and responses.";

    public TrafficEstimate EstimateSet(string key, int payloadSizeBytes, int valueCount = 1)
    {
        var keyBytes = Encoding.UTF8.GetByteCount(key);
        var payload = keyBytes + payloadSizeBytes;
        var sent = Encoding.ASCII.GetByteCount($"set {key} 0 600 {payloadSizeBytes}") + payloadSizeBytes + 2;
        var received = Encoding.ASCII.GetByteCount("STORED");
        return new TrafficEstimate(payload, sent, received);
    }

    public TrafficEstimate EstimateGet(string key, int payloadSizeBytes, bool hit, int valueCount = 1)
    {
        var keyBytes = Encoding.UTF8.GetByteCount(key);
        var payload = hit ? keyBytes + payloadSizeBytes : keyBytes;
        var sent = Encoding.ASCII.GetByteCount($"get {key}");
        var received = hit
            ? Encoding.ASCII.GetByteCount($"VALUE {key} 0 {payloadSizeBytes}") + payloadSizeBytes + 2 + Encoding.ASCII.GetByteCount("END")
            : Encoding.ASCII.GetByteCount("END");
        return new TrafficEstimate(payload, sent, received);
    }

    public TrafficEstimate EstimateDelete(string key, int valueCount = 1)
    {
        var payload = Encoding.UTF8.GetByteCount(key);
        var sent = Encoding.ASCII.GetByteCount($"delete {key}");
        var received = Encoding.ASCII.GetByteCount("DELETED");
        return new TrafficEstimate(payload, sent, received);
    }
}
