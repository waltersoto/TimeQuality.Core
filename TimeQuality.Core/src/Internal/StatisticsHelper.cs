namespace TimeQuality.Core.Internal;

/// <summary>
/// Internal utility for statistical calculations.
/// </summary>
internal static class StatisticsHelper
{
    /// <summary>
    /// Computes the specified percentile from a collection of values.
    /// </summary>
    /// <param name="values">Values to analyze (will be sorted).</param>
    /// <param name="percentile">Percentile to compute (0.0 to 1.0).</param>
    /// <returns>The percentile value, or 0 if no values.</returns>
    public static long Percentile(IEnumerable<long> values, double percentile)
    {
        var sorted = values.OrderBy(v => v).ToArray();
        if (sorted.Length == 0) return 0;
        if (sorted.Length == 1) return sorted[0];

        var index = percentile * (sorted.Length - 1);
        var lower = (int)Math.Floor(index);
        var upper = (int)Math.Ceiling(index);

        if (lower == upper)
            return sorted[lower];

        // Linear interpolation
        var fraction = index - lower;
        return (long)(sorted[lower] + fraction * (sorted[upper] - sorted[lower]));
    }

    /// <summary>
    /// Computes the arithmetic mean of values.
    /// </summary>
    public static double Mean(IEnumerable<long> values)
    {
        var list = values.ToList();
        if (list.Count == 0) return 0.0;
        return list.Average();
    }

    /// <summary>
    /// Computes linear regression slope (drift) from time-series data.
    /// </summary>
    /// <param name="points">List of (time in seconds, offset in ns) points.</param>
    /// <returns>Slope in ns/s, or 0 if insufficient data.</returns>
    public static double LinearRegression(IReadOnlyList<(double x, long y)> points)
    {
        if (points.Count < 2) return 0.0;

        var n = points.Count;
        var sumX = 0.0;
        var sumY = 0.0;
        var sumXY = 0.0;
        var sumX2 = 0.0;

        foreach (var (x, y) in points)
        {
            sumX += x;
            sumY += y;
            sumXY += x * y;
            sumX2 += x * x;
        }

        var denominator = n * sumX2 - sumX * sumX;
        if (Math.Abs(denominator) < 1e-10) return 0.0; // Avoid division by zero

        var slope = (n * sumXY - sumX * sumY) / denominator;
        return slope;
    }

    /// <summary>
    /// Computes jitter as successive differences in offset values.
    /// </summary>
    /// <param name="samples">Samples ordered by timestamp.</param>
    /// <returns>Array of absolute differences.</returns>
    public static long[] ComputeJitter(IReadOnlyList<TimeSample> samples)
    {
        if (samples.Count < 2) return Array.Empty<long>();

        var jitter = new long[samples.Count - 1];
        for (int i = 1; i < samples.Count; i++)
        {
            jitter[i - 1] = Math.Abs(samples[i].OffsetNs - samples[i - 1].OffsetNs);
        }

        return jitter;
    }
}
