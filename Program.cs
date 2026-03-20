using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Benchmarks;
using CacheBenchmarks.Clients;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Reporting;
using CacheBenchmarks.Services;
using CacheBenchmarks.Traffic;
using CacheBenchmarks.Utilities;
using Enyim.Caching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "HH:mm:ss ";
    options.SingleLine = true;
});

builder.Services
    .Configure<BenchmarkOptions>(builder.Configuration.GetSection("Benchmark"))
    .Configure<RedisServiceOptions>(builder.Configuration.GetSection("Services:Redis"))
    .Configure<RedisServiceOptions>("VoidCache", builder.Configuration.GetSection("Services:VoidCache"))
    .Configure<MemcachedServiceOptions>(builder.Configuration.GetSection("Services:Memcached"));

builder.Services.AddEnyimMemcached(builder.Configuration.GetSection("enyimMemcached"));

builder.Services.AddSingleton<DataGenerator>();
builder.Services.AddSingleton<DatasetManager>();
builder.Services.AddSingleton<TrafficEstimatorResolver>();

builder.Services.AddSingleton<ICacheClient>(sp =>
{
    var options = builder.Configuration.GetSection("Services:Redis").Get<RedisServiceOptions>() ?? new RedisServiceOptions();
    var logger = sp.GetRequiredService<ILogger<RedisCompatibleCacheClient>>();
    return new RedisCompatibleCacheClient("Redis", options, logger);
});

builder.Services.AddSingleton<ICacheClient>(sp =>
{
    var options = builder.Configuration.GetSection("Services:VoidCache").Get<RedisServiceOptions>() ?? new RedisServiceOptions();
    var logger = sp.GetRequiredService<ILogger<RedisCompatibleCacheClient>>();
    return new RedisCompatibleCacheClient("VoidCache", options, logger);
});

builder.Services.AddSingleton<ICacheClient>(sp =>
{
    var memcachedClient = sp.GetRequiredService<IMemcachedClient>();
    var options = builder.Configuration.GetSection("Services:Memcached").Get<MemcachedServiceOptions>() ?? new MemcachedServiceOptions();
    var logger = sp.GetRequiredService<ILogger<MemcachedCacheClient>>();
    return new MemcachedCacheClient(memcachedClient, options, logger);
});

builder.Services.AddSingleton<IBenchmarkScenario, WriteBenchmarkScenario>();
builder.Services.AddSingleton<IBenchmarkScenario, ReadBenchmarkScenario>();
builder.Services.AddSingleton<IBenchmarkScenario, MixedBenchmarkScenario>();
builder.Services.AddSingleton<IBenchmarkScenario, PayloadSizeBenchmarkScenario>();
builder.Services.AddSingleton<IBenchmarkScenario, ConcurrencyBenchmarkScenario>();
builder.Services.AddSingleton<IBenchmarkScenario, BatchPipelineBenchmarkScenario>();

builder.Services.AddSingleton<IReportWriter, ConsoleReportWriter>();
builder.Services.AddSingleton<IReportWriter, CsvReportWriter>();
builder.Services.AddSingleton<IReportWriter, JsonReportWriter>();

builder.Services.AddSingleton<BenchmarkOrchestrator>();
builder.Services.AddHostedService<BenchmarkWorker>();

var host = builder.Build();
await host.RunAsync();
