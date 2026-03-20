using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Metrics;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace CacheBenchmarks.Benchmarks;

public sealed class BatchPipelineBenchmarkScenario : IBenchmarkScenario
{
    private readonly BenchmarkOptions _options;
    public BatchPipelineBenchmarkScenario(IOptions<BenchmarkOptions> options) => _options = options.Value;
    public string Name => "batch-pipeline";
    public bool IsEnabled(BenchmarkOptionsLike options) => options.EnabledScenarios.Contains(Name, StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<BenchmarkResult>> RunAsync(BenchmarkContext context, CancellationToken cancellationToken)
    {
        var results = new List<BenchmarkResult>();
        var payloadSize = _options.PayloadSizesBytes[1];
        var ttl = TimeSpan.FromSeconds(_options.TtlSeconds);

        foreach (var client in context.Clients)
        {
            var estimator = context.TrafficEstimators.Resolve(client.Technology);
            foreach (var batchSize in _options.BatchSizes)
            {
                for (var repeat = 0; repeat < _options.RepeatCount; repeat++)
                {
                    var collector = new MetricsCollector();
                    var pairs = context.DataGenerator.CreatePairs($"{Name}:{batchSize}:{repeat}", _options.DefaultOperationCount, payloadSize);
                    var note = client.SupportsPipelining ? "client supports pipelined/conveyor-belt execution semantics" : "pipeline parity unavailable; batch behavior emulated with repeated async calls";
                    var sw = Stopwatch.StartNew();
                    for (var i = 0; i < pairs.Count; i += batchSize)
                    {
                        var batch = pairs.Skip(i).Take(Math.Min(batchSize, pairs.Count - i)).ToArray();
                        var opSw = Stopwatch.StartNew();
                        int successCount;
                        try { successCount = await client.SetManyAsync(batch, ttl, cancellationToken); } catch { successCount = 0; }
                        opSw.Stop();
                        foreach (var pair in batch)
                        {
                            var estimate = estimator.EstimateSet(pair.Key, pair.Value.Length);
                            collector.Add(new OperationOutcome(successCount > 0, opSw.Elapsed.TotalMilliseconds / batch.Length, estimate.PayloadBytes, estimate.EstimatedSentBytes, estimate.EstimatedReceivedBytes, null, null, note));
                        }
                    }
                    sw.Stop();
                    results.Add(collector.Build(client.ServiceName, "write.batch-pipeline", null, payloadSize, 1, _options.DefaultOperationCount, repeat, sw.Elapsed.TotalMilliseconds, batchSize));
                }
            }
        }
        return results;
    }
}
