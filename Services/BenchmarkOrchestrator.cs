using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Models;
using CacheBenchmarks.Traffic;
using CacheBenchmarks.Utilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CacheBenchmarks.Services;

public sealed class BenchmarkOrchestrator
{
    private readonly IEnumerable<ICacheClient> _clients;
    private readonly IEnumerable<IBenchmarkScenario> _scenarios;
    private readonly IEnumerable<IReportWriter> _reportWriters;
    private readonly BenchmarkOptions _options;
    private readonly DataGenerator _dataGenerator;
    private readonly DatasetManager _datasetManager;
    private readonly TrafficEstimatorResolver _trafficEstimators;
    private readonly ILogger<BenchmarkOrchestrator> _logger;

    public BenchmarkOrchestrator(IEnumerable<ICacheClient> clients, IEnumerable<IBenchmarkScenario> scenarios, IEnumerable<IReportWriter> reportWriters, IOptions<BenchmarkOptions> options, DataGenerator dataGenerator, DatasetManager datasetManager, TrafficEstimatorResolver trafficEstimators, ILogger<BenchmarkOrchestrator> logger)
    {
        _clients = clients;
        _scenarios = scenarios;
        _reportWriters = reportWriters;
        _options = options.Value;
        _dataGenerator = dataGenerator;
        _datasetManager = datasetManager;
        _trafficEstimators = trafficEstimators;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var started = DateTimeOffset.UtcNow;
        foreach (var client in _clients)
        {
            _logger.LogInformation("Initializing client {ServiceName}", client.ServiceName);
            await client.InitializeAsync(cancellationToken);
            var pingOk = await client.PingAsync(cancellationToken);
            if (!pingOk) throw new InvalidOperationException($"Ping failed for {client.ServiceName}");
            _logger.LogInformation("Client {ServiceName} is ready", client.ServiceName);
        }

        var context = new BenchmarkContext
        {
            Options = _options,
            Clients = _clients.ToList(),
            DataGenerator = _dataGenerator,
            DatasetManager = _datasetManager,
            TrafficEstimators = _trafficEstimators,
            StartedAtUtc = started
        };

        var allResults = new List<BenchmarkResult>();
        var optionsLike = new BenchmarkOptionsLike(_options.EnabledScenarios);
        foreach (var scenario in _scenarios.Where(s => s.IsEnabled(optionsLike)))
        {
            _logger.LogInformation("Running scenario: {Scenario}", scenario.Name);
            var results = await scenario.RunAsync(context, cancellationToken);
            allResults.AddRange(results);
        }

        var summary = new BenchmarkRunSummary
        {
            HostName = Environment.MachineName,
            StartedAtUtc = started,
            FinishedAtUtc = DateTimeOffset.UtcNow,
            Options = _options,
            Results = allResults,
            Metadata = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["traffic.observedBytes"] = "unavailable through current client abstractions; effective traffic uses observed if present, otherwise estimated",
                ["seed"] = _options.RandomSeed.ToString(),
                ["framework"] = ".NET 8"
            }
        };

        foreach (var writer in _reportWriters) await writer.WriteAsync(summary, cancellationToken);
        foreach (var client in _clients) await client.DisposeAsync();
    }
}
