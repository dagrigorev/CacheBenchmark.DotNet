using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Metrics;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace CacheBenchmarks.Benchmarks;

public sealed class ConcurrencyBenchmarkScenario : IBenchmarkScenario
{
    private readonly BenchmarkOptions _options;
    public ConcurrencyBenchmarkScenario(IOptions<BenchmarkOptions> options) => _options = options.Value;
    public string Name => "concurrency";
    public bool IsEnabled(BenchmarkOptionsLike options) => options.EnabledScenarios.Contains(Name, StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<BenchmarkResult>> RunAsync(BenchmarkContext context, CancellationToken cancellationToken)
    {
        var results = new List<BenchmarkResult>();
        var payloadSize = _options.PayloadSizesBytes[1];
        var ttl = TimeSpan.FromSeconds(_options.TtlSeconds);

        foreach (var client in context.Clients)
        {
            var estimator = context.TrafficEstimators.Resolve(client.Technology);
            var pairs = context.DataGenerator.CreatePairs(Name, _options.DefaultOperationCount, payloadSize);
            foreach (var concurrency in _options.ConcurrencyLevels)
            {
                for (var repeat = 0; repeat < _options.RepeatCount; repeat++)
                {
                    var collector = new MetricsCollector();
                    var sw = Stopwatch.StartNew();
                    await Parallel.ForEachAsync(pairs, new ParallelOptions { MaxDegreeOfParallelism = concurrency, CancellationToken = cancellationToken }, async (pair, ct) =>
                    {
                        var opSw = Stopwatch.StartNew();
                        var success = false;
                        try { success = await client.SetAsync(pair.Key, pair.Value, ttl, ct); } catch { }
                        opSw.Stop();
                        var estimate = estimator.EstimateSet(pair.Key, pair.Value.Length);
                        lock (collector)
                        {
                            collector.Add(new OperationOutcome(success, opSw.Elapsed.TotalMilliseconds, estimate.PayloadBytes, estimate.EstimatedSentBytes, estimate.EstimatedReceivedBytes, null, null, "observed bytes unavailable; concurrency benchmark"));
                        }
                    });
                    sw.Stop();
                    results.Add(collector.Build(client.ServiceName, "write.concurrency", null, payloadSize, concurrency, _options.DefaultOperationCount, repeat, sw.Elapsed.TotalMilliseconds));
                }
            }
        }
        return results;
    }
}
