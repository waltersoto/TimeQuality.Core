namespace TimeQuality.Core;

/// <summary>
/// Policy defining health evaluation thresholds.
/// </summary>
public class TimeQualityPolicy
{
    /// <summary>
    /// Warning threshold for absolute offset (ns).
    /// </summary>
    public long WarnAbsOffsetNs { get; init; }

    /// <summary>
    /// Failure threshold for absolute offset (ns).
    /// </summary>
    public long FailAbsOffsetNs { get; init; }

    /// <summary>
    /// Warning threshold for jitter p95 (ns).
    /// </summary>
    public long WarnJitterP95Ns { get; init; }

    /// <summary>
    /// Failure threshold for jitter p95 (ns).
    /// </summary>
    public long FailJitterP95Ns { get; init; }

    /// <summary>
    /// Warning threshold for absolute drift (ns/s).
    /// </summary>
    public double WarnAbsDriftNsPerSec { get; init; }

    /// <summary>
    /// Failure threshold for absolute drift (ns/s).
    /// </summary>
    public double FailAbsDriftNsPerSec { get; init; }

    /// <summary>
    /// Creates a policy with default thresholds suitable for most use cases.
    /// </summary>
    public static TimeQualityPolicy Default() => new()
    {
        WarnAbsOffsetNs = 1_000_000,      // 1 ms warning
        FailAbsOffsetNs = 10_000_000,     // 10 ms failure
        WarnJitterP95Ns = 500_000,        // 500 µs warning
        FailJitterP95Ns = 2_000_000,      // 2 ms failure
        WarnAbsDriftNsPerSec = 10.0,      // 10 ns/s warning
        FailAbsDriftNsPerSec = 100.0      // 100 ns/s failure
    };

    /// <summary>
    /// Creates a strict policy for high-precision timing applications.
    /// </summary>
    public static TimeQualityPolicy Strict() => new()
    {
        WarnAbsOffsetNs = 100_000,        // 100 µs warning
        FailAbsOffsetNs = 1_000_000,      // 1 ms failure
        WarnJitterP95Ns = 50_000,         // 50 µs warning
        FailJitterP95Ns = 200_000,        // 200 µs failure
        WarnAbsDriftNsPerSec = 1.0,       // 1 ns/s warning
        FailAbsDriftNsPerSec = 10.0       // 10 ns/s failure
    };

    /// <summary>
    /// Creates a relaxed policy for less critical timing applications.
    /// </summary>
    public static TimeQualityPolicy Relaxed() => new()
    {
        WarnAbsOffsetNs = 10_000_000,     // 10 ms warning
        FailAbsOffsetNs = 100_000_000,    // 100 ms failure
        WarnJitterP95Ns = 5_000_000,      // 5 ms warning
        FailJitterP95Ns = 20_000_000,     // 20 ms failure
        WarnAbsDriftNsPerSec = 100.0,     // 100 ns/s warning
        FailAbsDriftNsPerSec = 1000.0     // 1000 ns/s failure
    };
}
