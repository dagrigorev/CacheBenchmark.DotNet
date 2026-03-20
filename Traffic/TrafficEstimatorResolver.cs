using CacheBenchmarks.Abstractions;

namespace CacheBenchmarks.Traffic;

public sealed class TrafficEstimatorResolver
{
    private readonly Dictionary<string, ITrafficEstimator> _estimators;

    public TrafficEstimatorResolver()
    {
        _estimators = new Dictionary<string, ITrafficEstimator>(StringComparer.OrdinalIgnoreCase)
        {
            ["RedisProtocol"] = new RedisTrafficEstimator(),
            ["Memcached"] = new MemcachedTrafficEstimator()
        };
    }

    public ITrafficEstimator Resolve(string technology)
    {
        if (_estimators.TryGetValue(technology, out var estimator))
        {
            return estimator;
        }

        throw new InvalidOperationException($"No traffic estimator registered for technology '{technology}'.");
    }
}
