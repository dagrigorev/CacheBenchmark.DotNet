using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Models;
using System.Text;

namespace CacheBenchmarks.Traffic;

public sealed class RedisTrafficEstimator : ITrafficEstimator
{
    public string Technology => "RedisProtocol";
    public string Notes => "Estimated wire bytes are RESP-based approximations for SET/GET/DEL style commands and replies.";

    public TrafficEstimate EstimateSet(string key, int payloadSizeBytes, int valueCount = 1)
    {
        var payload = Encoding.UTF8.GetByteCount(key) + payloadSizeBytes;
        var sent = EstimateRespArrayHeader(3) + EstimateBulk("SET") + EstimateBulk(key) + EstimateBulk(payloadSizeBytes);
        var received = EstimateSimpleString("OK");
        return new TrafficEstimate(payload, sent, received);
    }

    public TrafficEstimate EstimateGet(string key, int payloadSizeBytes, bool hit, int valueCount = 1)
    {
        var payload = hit ? Encoding.UTF8.GetByteCount(key) + payloadSizeBytes : Encoding.UTF8.GetByteCount(key);
        var sent = EstimateRespArrayHeader(2) + EstimateBulk("GET") + EstimateBulk(key);
        var received = hit ? EstimateBulk(payloadSizeBytes) : EstimateNullBulk();
        return new TrafficEstimate(payload, sent, received);
    }

    public TrafficEstimate EstimateDelete(string key, int valueCount = 1)
    {
        var payload = Encoding.UTF8.GetByteCount(key);
        var sent = EstimateRespArrayHeader(2) + EstimateBulk("DEL") + EstimateBulk(key);
        var received = EstimateInteger(1);
        return new TrafficEstimate(payload, sent, received);
    }

    private static int EstimateRespArrayHeader(int elements) => 1 + DigitCount(elements) + 2;
    private static int EstimateBulk(string value) => EstimateBulk(Encoding.UTF8.GetByteCount(value));
    private static int EstimateBulk(int payloadLength) => 1 + DigitCount(payloadLength) + 2 + payloadLength + 2;
    private static int EstimateNullBulk() => 5;
    private static int EstimateSimpleString(string value) => 1 + value.Length + 2;
    private static int EstimateInteger(long value) => 1 + value.ToString().Length + 2;
    private static int DigitCount(int value) => value.ToString().Length;
}
