namespace CacheBenchmarks.Configuration;

public sealed class BenchmarkOptions
{
    public int WarmupIterations { get; set; } = 1;
    public int RepeatCount { get; set; } = 3;
    public int DefaultOperationCount { get; set; } = 10_000;
    public int DatasetSizeForPreload { get; set; } = 10_000;
    public int RandomSeed { get; set; } = 12345;
    public string KeyPrefix { get; set; } = "bench";
    public int TtlSeconds { get; set; } = 600;
    public bool CleanupAfterRun { get; set; } = true;

    public int[] PayloadSizesBytes { get; set; } = [128, 1024, 4096, 16384, 65536, 262144, 1048576];
    public int[] ConcurrencyLevels { get; set; } = [1, 4, 8, 16, 32, 64, 128];
    public int[] BatchSizes { get; set; } = [10, 50, 100, 500];

    public List<string> EnabledScenarios { get; set; } =
    [
        "write",
        "read",
        "mixed",
        "concurrency",
        "batch-pipeline"
    ];

    public OutputOptions Output { get; set; } = new();
    public WorkloadProfilesOptions Workloads { get; set; } = new();
}

public sealed class OutputOptions
{
    public string CsvPath { get; set; } = "artifacts/results.csv";
    public string JsonPath { get; set; } = "artifacts/results.json";
}

public sealed class WorkloadProfilesOptions
{
    public int[] MixedReadWriteRatios { get; set; } = [80, 50, 20];
}
