using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Metrics;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace CacheBenchmarks.Benchmarks;

public sealed class ReadBenchmarkScenario : IBenchmarkScenario
{
    private readonly BenchmarkOptions _options;
    public ReadBenchmarkScenario(IOptions<BenchmarkOptions> options) => _options = options.Value;
    public string Name => "read";
    public bool IsEnabled(BenchmarkOptionsLike options) => options.EnabledScenarios.Contains(Name, StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<BenchmarkResult>> RunAsync(BenchmarkContext context, CancellationToken cancellationToken)
    {
        var results = new List<BenchmarkResult>();
        var payloadSize = _options.PayloadSizesBytes[1];
        var count = _options.DatasetSizeForPreload;

        foreach (var client in context.Clients)
        {
            var scope = $"{Name}:preload";
            await context.DatasetManager.PreloadAsync(client, scope, count, payloadSize, cancellationToken);
            var estimator = context.TrafficEstimators.Resolve(client.Technology);
            var keys = context.DataGenerator.GenerateKeys(scope, count);

            for (var repeat = 0; repeat < _options.RepeatCount; repeat++)
            {
                var collector = new MetricsCollector();
                var sw = Stopwatch.StartNew();
                for (var i = 0; i < _options.DefaultOperationCount; i++)
                {
                    var key = keys[i % keys.Count];
                    var opSw = Stopwatch.StartNew();
                    byte[]? value = null;
                    try { value = await client.GetAsync(key, cancellationToken); } catch { }
                    opSw.Stop();
                    var hit = value is not null;
                    var estimate = estimator.EstimateGet(key, payloadSize, hit);
                    collector.Add(new OperationOutcome(hit, opSw.Elapsed.TotalMilliseconds, estimate.PayloadBytes, estimate.EstimatedSentBytes, estimate.EstimatedReceivedBytes, null, null, "observed bytes unavailable; effective traffic falls back to estimated"));
                }
                sw.Stop();
                results.Add(collector.Build(client.ServiceName, "read.single-get", "read-after-preload", payloadSize, 1, _options.DefaultOperationCount, repeat, sw.Elapsed.TotalMilliseconds));
            }

            if (_options.CleanupAfterRun) await context.DatasetManager.CleanupAsync(client, scope, count, cancellationToken);
        }

        return results;
    }
}
