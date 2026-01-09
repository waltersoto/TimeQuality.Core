namespace TimeQuality.Core;

/// <summary>
/// Health classification for time synchronization quality.
/// </summary>
public enum TimeQualityState
{
    /// <summary>
    /// All metrics within acceptable bounds.
    /// </summary>
    Good = 0,

    /// <summary>
    /// One or more metrics exceed warning thresholds.
    /// </summary>
    Warning = 1,

    /// <summary>
    /// One or more metrics exceed failure thresholds.
    /// </summary>
    Bad = 2
}
