namespace TimeQuality.Core;

/// <summary>
/// Represents a single time offset measurement.
/// </summary>
/// <param name="Timestamp">When the measurement was taken.</param>
/// <param name="OffsetNs">Time offset in nanoseconds (signed). Positive means local clock is ahead.</param>
/// <param name="DelayNs">Optional path delay in nanoseconds.</param>
public record TimeSample(
    DateTimeOffset Timestamp,
    long OffsetNs,
    long? DelayNs = null
) : IComparable<TimeSample>
{
    /// <summary>
    /// Compares samples by timestamp for ordering.
    /// </summary>
    public int CompareTo(TimeSample? other)
    {
        if (other is null) return 1;
        return Timestamp.CompareTo(other.Timestamp);
    }
}
