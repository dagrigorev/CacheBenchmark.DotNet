namespace CacheBenchmarks.Utilities;

public static class PercentileCalculator
{
    public static double Percentile(List<double> values, double percentile)
    {
        if (values.Count == 0) return 0;
        values.Sort();
        if (values.Count == 1) return values[0];

        var position = (values.Count - 1) * percentile;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);

        if (lower == upper) return values[lower];

        var weight = position - lower;
        return values[lower] * (1 - weight) + values[upper] * weight;
    }
}
