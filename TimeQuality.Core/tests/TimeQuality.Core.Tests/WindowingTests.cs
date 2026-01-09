using TimeQuality.Core;

namespace TimeQuality.Core.Tests;

public class WindowingTests
{
    [Fact]
    public void CountBasedWindow_EnforcesCapacity()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(3);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        analyzer.AddSample(new TimeSample(baseTime, 100));
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(1), 200));
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(2), 300));
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(3), 400));

        var snapshot = analyzer.GetSnapshot();
        Assert.Equal(3, snapshot.Count); // Should only keep last 3
    }

    [Fact]
    public void TimeBasedWindow_EnforcesDuration()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.TimeBased(TimeSpan.FromSeconds(5));
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        analyzer.AddSample(new TimeSample(baseTime, 100));
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(2), 200));
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(6), 300)); // This should evict first sample

        var snapshot = analyzer.GetSnapshot();
        Assert.Equal(2, snapshot.Count); // First sample outside 5s window
    }

    [Fact]
    public void OutOfOrderTimestamps_AreHandledCorrectly()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(2), 200));
        analyzer.AddSample(new TimeSample(baseTime, 100));
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(1), 150));

        var snapshot = analyzer.GetSnapshot();
        Assert.Equal(3, snapshot.Count);
        // Jitter should be calculated on sorted samples
        Assert.True(snapshot.JitterP95Ns >= 0);
    }

    [Fact]
    public void EmptyWindow_ReturnsValidSnapshot()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var snapshot = analyzer.GetSnapshot();

        Assert.Equal(0, snapshot.Count);
        Assert.Equal(TimeQualityState.Good, snapshot.State);
        Assert.Empty(snapshot.Reasons);
        Assert.Equal(0.0, snapshot.MeanOffsetNs);
    }

    [Fact]
    public void SingleSample_ReturnsValidMetrics()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        analyzer.AddSample(new TimeSample(DateTimeOffset.UtcNow, 1000));
        var snapshot = analyzer.GetSnapshot();

        Assert.Equal(1, snapshot.Count);
        Assert.Equal(1000.0, snapshot.MeanOffsetNs);
        Assert.Equal(1000, snapshot.AbsOffsetP95Ns);
        Assert.Equal(1000, snapshot.AbsOffsetMaxNs);
        Assert.Equal(0, snapshot.JitterP95Ns); // No jitter with single sample
        Assert.Equal(0.0, snapshot.DriftNsPerSec); // No drift with single sample
    }

    [Fact]
    public void TwoSamples_ComputesJitterAndDrift()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        analyzer.AddSample(new TimeSample(baseTime, 1000));
        analyzer.AddSample(new TimeSample(baseTime.AddSeconds(1), 1100));

        var snapshot = analyzer.GetSnapshot();

        Assert.Equal(2, snapshot.Count);
        Assert.Equal(100, snapshot.JitterP95Ns); // |1100 - 1000|
        Assert.InRange(snapshot.DriftNsPerSec, 90, 110); // ~100 ns/s drift
    }
}
