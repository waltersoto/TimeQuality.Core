using TimeQuality.Core;
using System.Text.Json;

namespace TimeQuality.Core.Tests;

public class AnalyzerTests
{
    [Fact]
    public void HealthPolicy_AllGood_ReturnsGoodState()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        for (int i = 0; i < 10; i++)
        {
            analyzer.AddSample(new TimeSample(
                baseTime.AddSeconds(i),
                100 + i * 10 // Small, stable offsets
            ));
        }

        var snapshot = analyzer.GetSnapshot();

        Assert.Equal(TimeQualityState.Good, snapshot.State);
        Assert.Empty(snapshot.Reasons);
    }

    [Fact]
    public void HealthPolicy_OffsetExceedsWarning_ReturnsWarningState()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        for (int i = 0; i < 10; i++)
        {
            analyzer.AddSample(new TimeSample(
                baseTime.AddSeconds(i),
                1_500_000 // 1.5 ms - exceeds warning (1 ms) but not failure (10 ms)
            ));
        }

        var snapshot = analyzer.GetSnapshot();

        Assert.Equal(TimeQualityState.Warning, snapshot.State);
        Assert.NotEmpty(snapshot.Reasons);
        Assert.Contains(snapshot.Reasons, r => r.Contains("offset") && r.Contains("warning"));
    }

    [Fact]
    public void HealthPolicy_OffsetExceedsFailure_ReturnsBadState()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        for (int i = 0; i < 10; i++)
        {
            analyzer.AddSample(new TimeSample(
                baseTime.AddSeconds(i),
                15_000_000 // 15 ms - exceeds failure threshold (10 ms)
            ));
        }

        var snapshot = analyzer.GetSnapshot();

        Assert.Equal(TimeQualityState.Bad, snapshot.State);
        Assert.NotEmpty(snapshot.Reasons);
        Assert.Contains(snapshot.Reasons, r => r.Contains("offset") && r.Contains("failure"));
    }

    [Fact]
    public void HealthPolicy_JitterExceedsWarning_ReturnsWarningState()
    {
        // Use a custom policy with relaxed drift thresholds to isolate jitter testing
        var policy = new TimeQualityPolicy
        {
            WarnAbsOffsetNs = 1_000_000,      // 1 ms warning
            FailAbsOffsetNs = 10_000_000,     // 10 ms failure
            WarnJitterP95Ns = 500_000,        // 500 µs warning
            FailJitterP95Ns = 2_000_000,      // 2 ms failure
            WarnAbsDriftNsPerSec = 50_000.0,  // 50 µs/s warning (relaxed for test)
            FailAbsDriftNsPerSec = 100_000.0  // 100 µs/s failure (relaxed for test)
        };
        
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;

        // Create high jitter with oscillating pattern
        var offsets = new long[] { 200_000, 800_000, 300_000, 700_000, 250_000, 750_000, 280_000, 720_000, 260_000, 240_000 };
        
        for (int i = 0; i < 10; i++)
        {
            analyzer.AddSample(new TimeSample(
                baseTime.AddSeconds(i),
                offsets[i]
            ));
            Console.WriteLine($"Sample {i}: timestamp={baseTime.AddSeconds(i):HH:mm:ss.fff}, offset={offsets[i]:N0} ns");
        }

        var snapshot = analyzer.GetSnapshot();

        // Comprehensive diagnostics
        Console.WriteLine("\n=== POLICY THRESHOLDS ===");
        Console.WriteLine($"Offset  - Warn: {policy.WarnAbsOffsetNs:N0} ns, Fail: {policy.FailAbsOffsetNs:N0} ns");
        Console.WriteLine($"Jitter  - Warn: {policy.WarnJitterP95Ns:N0} ns, Fail: {policy.FailJitterP95Ns:N0} ns");
        Console.WriteLine($"Drift   - Warn: {policy.WarnAbsDriftNsPerSec:F2} ns/s, Fail: {policy.FailAbsDriftNsPerSec:F2} ns/s");

        Console.WriteLine("\n=== CALCULATED METRICS ===");
        Console.WriteLine($"Offset P95: {snapshot.AbsOffsetP95Ns:N0} ns");
        Console.WriteLine($"Jitter P95: {snapshot.JitterP95Ns:N0} ns");
        Console.WriteLine($"Drift:      {snapshot.DriftNsPerSec:F2} ns/s (abs: {Math.Abs(snapshot.DriftNsPerSec):F2})");

        Console.WriteLine("\n=== EVALUATION ===");
        Console.WriteLine($"State: {snapshot.State}");
        Console.WriteLine($"Reasons ({snapshot.Reasons.Length}):");
        foreach (var reason in snapshot.Reasons)
        {
            Console.WriteLine($"  - {reason}");
        }

        Console.WriteLine("\n=== THRESHOLD CHECKS ===");
        Console.WriteLine($"Offset exceeds failure?  {snapshot.AbsOffsetP95Ns} > {policy.FailAbsOffsetNs} = {snapshot.AbsOffsetP95Ns > policy.FailAbsOffsetNs}");
        Console.WriteLine($"Jitter exceeds failure?  {snapshot.JitterP95Ns} > {policy.FailJitterP95Ns} = {snapshot.JitterP95Ns > policy.FailJitterP95Ns}");
        Console.WriteLine($"Drift exceeds failure?   {Math.Abs(snapshot.DriftNsPerSec):F2} > {policy.FailAbsDriftNsPerSec:F2} = {Math.Abs(snapshot.DriftNsPerSec) > policy.FailAbsDriftNsPerSec}");
        Console.WriteLine($"Offset exceeds warning?  {snapshot.AbsOffsetP95Ns} > {policy.WarnAbsOffsetNs} = {snapshot.AbsOffsetP95Ns > policy.WarnAbsOffsetNs}");
        Console.WriteLine($"Jitter exceeds warning?  {snapshot.JitterP95Ns} > {policy.WarnJitterP95Ns} = {snapshot.JitterP95Ns > policy.WarnJitterP95Ns}");
        Console.WriteLine($"Drift exceeds warning?   {Math.Abs(snapshot.DriftNsPerSec):F2} > {policy.WarnAbsDriftNsPerSec:F2} = {Math.Abs(snapshot.DriftNsPerSec) > policy.WarnAbsDriftNsPerSec}");

        // Assertions
        Assert.Equal(TimeQualityState.Warning, snapshot.State);
        Assert.NotEmpty(snapshot.Reasons);
        Assert.Contains(snapshot.Reasons, r => r.Contains("jitter", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void HealthPolicy_DriftExceedsWarning_ReturnsWarningState()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        // Create drift of ~50 ns/s
        for (int i = 0; i < 10; i++)
        {
            analyzer.AddSample(new TimeSample(
                baseTime.AddSeconds(i),
                100 + i * 50 // 50 ns/s drift
            ));
        }

        var snapshot = analyzer.GetSnapshot();

        Assert.Equal(TimeQualityState.Warning, snapshot.State);
        Assert.Contains(snapshot.Reasons, r => r.Contains("drift") || r.Contains("Drift"));
    }

    [Fact]
    public void HealthPolicy_MultipleViolations_ReturnsMultipleReasons()
    {
        var policy = TimeQualityPolicy.Strict(); // Stricter thresholds
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        // Create high offset, jitter, and drift
        for (int i = 0; i < 10; i++)
        {
            analyzer.AddSample(new TimeSample(
                baseTime.AddSeconds(i),
                500_000 + i * 100_000 // High offset and drift
            ));
        }

        var snapshot = analyzer.GetSnapshot();

        Assert.NotEqual(TimeQualityState.Good, snapshot.State);
        Assert.True(snapshot.Reasons.Length > 1); // Multiple violations
    }

    [Fact]
    public void Snapshot_IsJsonSerializable()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        var baseTime = DateTimeOffset.UtcNow;
        for (int i = 0; i < 5; i++)
        {
            analyzer.AddSample(new TimeSample(
                baseTime.AddSeconds(i),
                100 + i * 10
            ));
        }

        var snapshot = analyzer.GetSnapshot();
        var json = JsonSerializer.Serialize(snapshot);

        Assert.NotNull(json);
        Assert.Contains("\"count\"", json.ToLower());
        Assert.Contains("\"state\"", json.ToLower());

        // Verify deserialization
        var deserialized = JsonSerializer.Deserialize<TimeQualitySnapshot>(json);
        Assert.NotNull(deserialized);
        Assert.Equal(snapshot.Count, deserialized.Count);
        Assert.Equal(snapshot.State, deserialized.State);
    }

    [Fact]
    public void Analyzer_NullPolicy_ThrowsException()
    {
        var window = WindowConfig.CountBased(10);
        Assert.Throws<ArgumentNullException>(() =>
            new TimeQualityAnalyzer(null!, window));
    }

    [Fact]
    public void Analyzer_NullWindow_ThrowsException()
    {
        var policy = TimeQualityPolicy.Default();
        Assert.Throws<ArgumentNullException>(() =>
            new TimeQualityAnalyzer(policy, null!));
    }

    [Fact]
    public void AddSample_NullSample_ThrowsException()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);
        var analyzer = new TimeQualityAnalyzer(policy, window);

        Assert.Throws<ArgumentNullException>(() => analyzer.AddSample(null!));
    }

    [Fact]
    public void DeterministicOutput_SameInputs_ProduceSameResults()
    {
        var policy = TimeQualityPolicy.Default();
        var window = WindowConfig.CountBased(10);

        var baseTime = DateTimeOffset.UtcNow;
        var samples = Enumerable.Range(0, 10)
            .Select(i => new TimeSample(baseTime.AddSeconds(i), 100 + i * 10))
            .ToArray();

        // Run 1
        var analyzer1 = new TimeQualityAnalyzer(policy, window);
        foreach (var sample in samples)
            analyzer1.AddSample(sample);
        var snapshot1 = analyzer1.GetSnapshot();

        // Run 2
        var analyzer2 = new TimeQualityAnalyzer(policy, window);
        foreach (var sample in samples)
            analyzer2.AddSample(sample);
        var snapshot2 = analyzer2.GetSnapshot();

        // Compare results
        Assert.Equal(snapshot1.Count, snapshot2.Count);
        Assert.Equal(snapshot1.MeanOffsetNs, snapshot2.MeanOffsetNs);
        Assert.Equal(snapshot1.AbsOffsetP95Ns, snapshot2.AbsOffsetP95Ns);
        Assert.Equal(snapshot1.JitterP95Ns, snapshot2.JitterP95Ns);
        Assert.Equal(snapshot1.DriftNsPerSec, snapshot2.DriftNsPerSec);
        Assert.Equal(snapshot1.State, snapshot2.State);
        Assert.Equal(snapshot1.Reasons, snapshot2.Reasons);
    }
}
