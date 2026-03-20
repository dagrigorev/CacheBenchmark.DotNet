using CacheBenchmarks.Abstractions;
using CacheBenchmarks.Configuration;
using CacheBenchmarks.Models;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace CacheBenchmarks.Reporting;

public sealed class JsonReportWriter : IReportWriter
{
    private readonly BenchmarkOptions _options;
    public JsonReportWriter(IOptions<BenchmarkOptions> options) => _options = options.Value;

    public async Task WriteAsync(BenchmarkRunSummary summary, CancellationToken cancellationToken)
    {
        var path = _options.Output.JsonPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(path, json, cancellationToken);
    }
}
