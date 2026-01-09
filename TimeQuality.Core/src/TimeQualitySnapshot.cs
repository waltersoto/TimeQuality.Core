namespace TimeQuality.Core;

/// <summary>
/// Snapshot of time quality metrics and health state.
/// </summary>
public record TimeQualitySnapshot
{
    /// <summary>
    /// Number of samples in the analysis window.
    /// </summary>
    public int Count { get; init; }

    /// <summary>
    /// Window type: "count" or "time".
    /// </summary>
    public string WindowType { get; init; } = string.Empty;

    /// <summary>
    /// Window duration for time-based windows (null for count-based).
    /// </summary>
    public TimeSpan? WindowDuration { get; init; }

    /// <summary>
    /// Mean signed offset (ns).
    /// </summary>
    public double MeanOffsetNs { get; init; }

    /// <summary>
    /// 95th percentile of absolute offset (ns).
    /// </summary>
    public long AbsOffsetP95Ns { get; init; }

    /// <summary>
    /// 99th percentile of absolute offset (ns).
    /// </summary>
    public long AbsOffsetP99Ns { get; init; }

    /// <summary>
    /// Maximum absolute offset (ns).
    /// </summary>
    public long AbsOffsetMaxNs { get; init; }

    /// <summary>
    /// 95th percentile of jitter (ns).
    /// </summary>
    public long JitterP95Ns { get; init; }

    /// <summary>
    /// 99th percentile of jitter (ns).
    /// </summary>
    public long JitterP99Ns { get; init; }

    /// <summary>
    /// Estimated drift via linear regression (ns/s).
    /// </summary>
    public double DriftNsPerSec { get; init; }

    /// <summary>
    /// Health state classification.
    /// </summary>
    public TimeQualityState State { get; init; }

    /// <summary>
    /// Human-readable reasons for the health state.
    /// </summary>
    public string[] Reasons { get; init; } = Array.Empty<string>();
}
