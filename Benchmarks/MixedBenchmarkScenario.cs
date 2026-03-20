using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Metrics;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace CacheBenchmarks.Benchmarks;

public sealed class MixedBenchmarkScenario : IBenchmarkScenario
{
    private readonly BenchmarkOptions _options;
    public MixedBenchmarkScenario(IOptions<BenchmarkOptions> options) => _options = options.Value;
    public string Name => "mixed";
    public bool IsEnabled(BenchmarkOptionsLike options) => options.EnabledScenarios.Contains(Name, StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<BenchmarkResult>> RunAsync(BenchmarkContext context, CancellationToken cancellationToken)
    {
        var results = new List<BenchmarkResult>();
        var payloadSize = _options.PayloadSizesBytes[1];
        var ttl = TimeSpan.FromSeconds(_options.TtlSeconds);

        foreach (var client in context.Clients)
        {
            var estimator = context.TrafficEstimators.Resolve(client.Technology);
            var scope = $"{Name}:dataset";
            await context.DatasetManager.PreloadAsync(client, scope, _options.DatasetSizeForPreload, payloadSize, cancellationToken);
            var keys = context.DataGenerator.GenerateKeys(scope, _options.DatasetSizeForPreload);
            var payloads = context.DataGenerator.GeneratePayloads(_options.DefaultOperationCount, payloadSize);

            foreach (var readPercent in _options.Workloads.MixedReadWriteRatios)
            {
                for (var repeat = 0; repeat < _options.RepeatCount; repeat++)
                {
                    var collector = new MetricsCollector();
                    var random = new Random(_options.RandomSeed + readPercent + repeat);
                    var sw = Stopwatch.StartNew();
                    for (var i = 0; i < _options.DefaultOperationCount; i++)
                    {
                        var key = keys[i % keys.Count];
                        var isRead = random.Next(100) < readPercent;
                        var opSw = Stopwatch.StartNew();
                        if (isRead)
                        {
                            byte[]? value = null;
                            try { value = await client.GetAsync(key, cancellationToken); } catch { }
                            opSw.Stop();
                            var estimate = estimator.EstimateGet(key, payloadSize, value is not null);
                            collector.Add(new OperationOutcome(value is not null, opSw.Elapsed.TotalMilliseconds, estimate.PayloadBytes, estimate.EstimatedSentBytes, estimate.EstimatedReceivedBytes, null, null, "observed bytes unavailable; effective traffic falls back to estimated"));
                        }
                        else
                        {
                            var success = false;
                            try { success = await client.SetAsync(key, payloads[i], ttl, cancellationToken); } catch { }
                            opSw.Stop();
                            var estimate = estimator.EstimateSet(key, payloadSize);
                            collector.Add(new OperationOutcome(success, opSw.Elapsed.TotalMilliseconds, estimate.PayloadBytes, estimate.EstimatedSentBytes, estimate.EstimatedReceivedBytes, null, null, "observed bytes unavailable; effective traffic falls back to estimated"));
                        }
                    }
                    sw.Stop();
                    results.Add(collector.Build(client.ServiceName, "mixed.read-write", $"{readPercent}/{100 - readPercent}", payloadSize, 1, _options.DefaultOperationCount, repeat, sw.Elapsed.TotalMilliseconds));
                }
            }

            if (_options.CleanupAfterRun) await context.DatasetManager.CleanupAsync(client, scope, _options.DatasetSizeForPreload, cancellationToken);
        }

        return results;
    }
}
