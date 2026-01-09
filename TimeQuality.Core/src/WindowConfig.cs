namespace TimeQuality.Core;

/// <summary>
/// Configuration for sample windowing behavior.
/// </summary>
public class WindowConfig
{
    /// <summary>
    /// Windowing mode.
    /// </summary>
    public WindowMode Mode { get; }

    /// <summary>
    /// Maximum number of samples for count-based windowing.
    /// </summary>
    public int? Capacity { get; }

    /// <summary>
    /// Time duration for time-based windowing.
    /// </summary>
    public TimeSpan? Duration { get; }

    private WindowConfig(WindowMode mode, int? capacity, TimeSpan? duration)
    {
        Mode = mode;
        Capacity = capacity;
        Duration = duration;
    }

    /// <summary>
    /// Creates a count-based window configuration.
    /// </summary>
    /// <param name="capacity">Maximum number of samples to retain (default: 300).</param>
    public static WindowConfig CountBased(int capacity = 300)
    {
        if (capacity <= 0)
            throw new ArgumentException("Capacity must be positive.", nameof(capacity));

        return new WindowConfig(WindowMode.Count, capacity, null);
    }

    /// <summary>
    /// Creates a time-based window configuration.
    /// </summary>
    /// <param name="duration">Time duration to retain samples (default: 5 minutes).</param>
    public static WindowConfig TimeBased(TimeSpan? duration = null)
    {
        var actualDuration = duration ?? TimeSpan.FromMinutes(5);
        
        if (actualDuration <= TimeSpan.Zero)
            throw new ArgumentException("Duration must be positive.", nameof(duration));

        return new WindowConfig(WindowMode.Time, null, actualDuration);
    }
}

/// <summary>
/// Windowing mode enumeration.
/// </summary>
public enum WindowMode
{
    /// <summary>
    /// Keep most recent N samples.
    /// </summary>
    Count,

    /// <summary>
    /// Keep samples within time duration.
    /// </summary>
    Time
}
