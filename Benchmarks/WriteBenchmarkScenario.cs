using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Metrics;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace CacheBenchmarks.Benchmarks;

public sealed class WriteBenchmarkScenario : IBenchmarkScenario
{
    private readonly BenchmarkOptions _options;
    public WriteBenchmarkScenario(IOptions<BenchmarkOptions> options) => _options = options.Value;
    public string Name => "write";
    public bool IsEnabled(BenchmarkOptionsLike options) => options.EnabledScenarios.Contains(Name, StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<BenchmarkResult>> RunAsync(BenchmarkContext context, CancellationToken cancellationToken)
    {
        var results = new List<BenchmarkResult>();
        var payloadSize = _options.PayloadSizesBytes[1];
        var ttl = TimeSpan.FromSeconds(_options.TtlSeconds);

        foreach (var client in context.Clients)
        {
            var estimator = context.TrafficEstimators.Resolve(client.Technology);
            var keys = context.DataGenerator.GenerateKeys($"{Name}:single", _options.DefaultOperationCount);
            var payloads = context.DataGenerator.GeneratePayloads(_options.DefaultOperationCount, payloadSize);

            for (var repeat = 0; repeat < _options.RepeatCount; repeat++)
            {
                var collector = new MetricsCollector();
                var sw = Stopwatch.StartNew();
                for (var i = 0; i < _options.DefaultOperationCount; i++)
                {
                    var opSw = Stopwatch.StartNew();
                    var success = false;
                    try { success = await client.SetAsync(keys[i], payloads[i], ttl, cancellationToken); } catch { }
                    opSw.Stop();
                    var estimate = estimator.EstimateSet(keys[i], payloads[i].Length);
                    collector.Add(new OperationOutcome(success, opSw.Elapsed.TotalMilliseconds, estimate.PayloadBytes, estimate.EstimatedSentBytes, estimate.EstimatedReceivedBytes, null, null, "observed bytes unavailable; effective traffic falls back to estimated"));
                }
                sw.Stop();
                results.Add(collector.Build(client.ServiceName, "write.single-set", null, payloadSize, 1, _options.DefaultOperationCount, repeat, sw.Elapsed.TotalMilliseconds));
            }
        }
        return results;
    }
}
