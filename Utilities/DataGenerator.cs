using CacheBenchmarks.Configuration;
using Microsoft.Extensions.Options;

namespace CacheBenchmarks.Utilities;

public sealed class DataGenerator
{
    private readonly BenchmarkOptions _options;

    public DataGenerator(IOptions<BenchmarkOptions> options)
    {
        _options = options.Value;
    }

    public IReadOnlyList<string> GenerateKeys(string scope, int count)
    {
        var keys = new string[count];
        for (var i = 0; i < count; i++)
        {
            keys[i] = $"{_options.KeyPrefix}:{scope}:{i:D8}";
        }

        return keys;
    }

    public byte[][] GeneratePayloads(int count, int payloadSizeBytes)
    {
        var result = new byte[count][];
        for (var i = 0; i < count; i++)
        {
            result[i] = GeneratePayload(payloadSizeBytes, i);
        }

        return result;
    }

    public byte[] GeneratePayload(int payloadSizeBytes, int seedOffset)
    {
        var bytes = new byte[payloadSizeBytes];
        var random = new Random(_options.RandomSeed + seedOffset * 397);
        random.NextBytes(bytes);
        return bytes;
    }

    public IReadOnlyList<KeyValuePair<string, byte[]>> CreatePairs(string scope, int count, int payloadSizeBytes)
    {
        var keys = GenerateKeys(scope, count);
        var payloads = GeneratePayloads(count, payloadSizeBytes);
        var list = new KeyValuePair<string, byte[]>[count];
        for (var i = 0; i < count; i++)
        {
            list[i] = new KeyValuePair<string, byte[]>(keys[i], payloads[i]);
        }

        return list;
    }
}
