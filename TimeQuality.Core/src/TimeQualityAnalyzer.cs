using TimeQuality.Core.Internal;

namespace TimeQuality.Core;

/// <summary>
/// Main analyzer for time quality evaluation.
/// </summary>
public class TimeQualityAnalyzer
{
    private readonly TimeQualityPolicy _policy;
    private readonly WindowConfig _windowConfig;
    private readonly SampleWindow _window;

    /// <summary>
    /// Creates a new analyzer with specified policy and windowing configuration.
    /// </summary>
    /// <param name="policy">Health evaluation policy.</param>
    /// <param name="windowConfig">Windowing configuration.</param>
    public TimeQualityAnalyzer(TimeQualityPolicy policy, WindowConfig windowConfig)
    {
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        _windowConfig = windowConfig ?? throw new ArgumentNullException(nameof(windowConfig));
        _window = new SampleWindow(windowConfig);
    }

    /// <summary>
    /// Adds a new sample to the analyzer.
    /// </summary>
    /// <param name="sample">Time sample to add.</param>
    public void AddSample(TimeSample sample)
    {
        if (sample == null)
            throw new ArgumentNullException(nameof(sample));

        _window.Add(sample);
    }

    /// <summary>
    /// Gets the current time quality snapshot.
    /// </summary>
    /// <returns>Snapshot containing metrics and health state.</returns>
    public TimeQualitySnapshot GetSnapshot()
    {
        var samples = _window.GetSamples();
        
        if (samples.Count == 0)
        {
            return new TimeQualitySnapshot
            {
                Count = 0,
                WindowType = _windowConfig.Mode == WindowMode.Count ? "count" : "time",
                WindowDuration = _windowConfig.Duration,
                State = TimeQualityState.Good,
                Reasons = Array.Empty<string>()
            };
        }

        // Compute metrics
        var offsets = samples.Select(s => s.OffsetNs).ToArray();
        var absOffsets = offsets.Select(Math.Abs).ToArray();
        var jitter = StatisticsHelper.ComputeJitter(samples);

        var meanOffset = StatisticsHelper.Mean(offsets);
        var absOffsetP95 = StatisticsHelper.Percentile(absOffsets, 0.95);
        var absOffsetP99 = StatisticsHelper.Percentile(absOffsets, 0.99);
        var absOffsetMax = absOffsets.Max();
        var jitterP95 = jitter.Length > 0 ? StatisticsHelper.Percentile(jitter, 0.95) : 0;
        var jitterP99 = jitter.Length > 0 ? StatisticsHelper.Percentile(jitter, 0.99) : 0;

        // Compute drift via linear regression
        var firstTimestamp = samples[0].Timestamp;
        var points = samples.Select(s => (
            x: (s.Timestamp - firstTimestamp).TotalSeconds,
            y: s.OffsetNs
        )).ToList();
        var drift = StatisticsHelper.LinearRegression(points);

        // Evaluate health policy
        var (state, reasons) = EvaluateHealth(absOffsetP95, jitterP95, drift);

        return new TimeQualitySnapshot
        {
            Count = samples.Count,
            WindowType = _windowConfig.Mode == WindowMode.Count ? "count" : "time",
            WindowDuration = _windowConfig.Duration,
            MeanOffsetNs = meanOffset,
            AbsOffsetP95Ns = absOffsetP95,
            AbsOffsetP99Ns = absOffsetP99,
            AbsOffsetMaxNs = absOffsetMax,
            JitterP95Ns = jitterP95,
            JitterP99Ns = jitterP99,
            DriftNsPerSec = drift,
            State = state,
            Reasons = reasons
        };
    }

    private (TimeQualityState state, string[] reasons) EvaluateHealth(
        long absOffsetP95,
        long jitterP95,
        double drift)
    {
        var reasons = new List<string>();
        var hasFail = false;
        var hasWarn = false;

        var absDrift = Math.Abs(drift);

        // Check failure thresholds
        if (absOffsetP95 > _policy.FailAbsOffsetNs)
        {
            reasons.Add($"Absolute offset p95 ({absOffsetP95} ns) exceeds failure threshold ({_policy.FailAbsOffsetNs} ns)");
            hasFail = true;
        }

        if (jitterP95 > _policy.FailJitterP95Ns)
        {
            reasons.Add($"Jitter p95 ({jitterP95} ns) exceeds failure threshold ({_policy.FailJitterP95Ns} ns)");
            hasFail = true;
        }

        if (absDrift > _policy.FailAbsDriftNsPerSec)
        {
            reasons.Add($"Drift ({drift:F2} ns/s) exceeds failure threshold ({_policy.FailAbsDriftNsPerSec:F2} ns/s)");
            hasFail = true;
        }

        // Check warning thresholds (only if no failures)
        if (!hasFail)
        {
            if (absOffsetP95 > _policy.WarnAbsOffsetNs)
            {
                reasons.Add($"Absolute offset p95 ({absOffsetP95} ns) exceeds warning threshold ({_policy.WarnAbsOffsetNs} ns)");
                hasWarn = true;
            }

            if (jitterP95 > _policy.WarnJitterP95Ns)
            {
                reasons.Add($"Jitter p95 ({jitterP95} ns) exceeds warning threshold ({_policy.WarnJitterP95Ns} ns)");
                hasWarn = true;
            }

            if (absDrift > _policy.WarnAbsDriftNsPerSec)
            {
                reasons.Add($"Drift ({drift:F2} ns/s) exceeds warning threshold ({_policy.WarnAbsDriftNsPerSec:F2} ns/s)");
                hasWarn = true;
            }
        }

        var state = hasFail ? TimeQualityState.Bad :
                    hasWarn ? TimeQualityState.Warning :
                    TimeQualityState.Good;

        return (state, reasons.ToArray());
    }
}
