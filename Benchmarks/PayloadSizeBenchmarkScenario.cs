using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Metrics;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace CacheBenchmarks.Benchmarks;

public sealed class PayloadSizeBenchmarkScenario : IBenchmarkScenario
{
    private readonly BenchmarkOptions _options;
    public PayloadSizeBenchmarkScenario(IOptions<BenchmarkOptions> options) => _options = options.Value;
    public string Name => "payload-size";
    public bool IsEnabled(BenchmarkOptionsLike options) => options.EnabledScenarios.Contains(Name, StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<BenchmarkResult>> RunAsync(BenchmarkContext context, CancellationToken cancellationToken)
    {
        var results = new List<BenchmarkResult>();
        var ttl = TimeSpan.FromSeconds(_options.TtlSeconds);

        foreach (var client in context.Clients)
        {
            var estimator = context.TrafficEstimators.Resolve(client.Technology);
            foreach (var payloadSize in _options.PayloadSizesBytes)
            {
                for (var repeat = 0; repeat < _options.RepeatCount; repeat++)
                {
                    var collector = new MetricsCollector();
                    var pairs = context.DataGenerator.CreatePairs($"{Name}:{payloadSize}:{repeat}", _options.DefaultOperationCount, payloadSize);
                    var sw = Stopwatch.StartNew();
                    foreach (var pair in pairs)
                    {
                        var opSw = Stopwatch.StartNew();
                        var success = false;
                        try { success = await client.SetAsync(pair.Key, pair.Value, ttl, cancellationToken); } catch { }
                        opSw.Stop();
                        var estimate = estimator.EstimateSet(pair.Key, payloadSize);
                        collector.Add(new OperationOutcome(success, opSw.Elapsed.TotalMilliseconds, estimate.PayloadBytes, estimate.EstimatedSentBytes, estimate.EstimatedReceivedBytes, null, null, "payload-size benchmark; observed bytes unavailable"));
                    }
                    sw.Stop();
                    results.Add(collector.Build(client.ServiceName, "write.payload-size", null, payloadSize, 1, _options.DefaultOperationCount, repeat, sw.Elapsed.TotalMilliseconds));
                }
            }
        }
        return results;
    }
}
