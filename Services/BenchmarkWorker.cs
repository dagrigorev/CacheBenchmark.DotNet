using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CacheBenchmarks.Services;

public sealed class BenchmarkWorker : BackgroundService
{
    private readonly BenchmarkOrchestrator _orchestrator;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<BenchmarkWorker> _logger;

    public BenchmarkWorker(BenchmarkOrchestrator orchestrator, IHostApplicationLifetime lifetime, ILogger<BenchmarkWorker> logger)
    {
        _orchestrator = orchestrator;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await _orchestrator.RunAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Benchmark run failed");
            throw;
        }
        finally
        {
            _lifetime.StopApplication();
        }
    }
}
