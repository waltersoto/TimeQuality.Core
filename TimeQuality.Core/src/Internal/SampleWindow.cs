namespace TimeQuality.Core.Internal;

/// <summary>
/// Internal class managing the rolling window of samples.
/// </summary>
internal class SampleWindow
{
    private readonly WindowConfig _config;
    private readonly List<TimeSample> _samples;

    public SampleWindow(WindowConfig config)
    {
        _config = config;
        _samples = new List<TimeSample>();
    }

    /// <summary>
    /// Adds a sample and maintains window constraints.
    /// </summary>
    public void Add(TimeSample sample)
    {
        _samples.Add(sample);

        if (_config.Mode == WindowMode.Count)
        {
            // Count-based: remove oldest if over capacity
            while (_samples.Count > _config.Capacity!.Value)
            {
                _samples.RemoveAt(0);
            }
        }
        else
        {
            // Time-based: remove samples outside time window
            var cutoff = sample.Timestamp - _config.Duration!.Value;
            _samples.RemoveAll(s => s.Timestamp < cutoff);
        }
    }

    /// <summary>
    /// Returns current samples ordered by timestamp.
    /// </summary>
    public IReadOnlyList<TimeSample> GetSamples()
    {
        return _samples.OrderBy(s => s.Timestamp).ToList();
    }

    /// <summary>
    /// Clears all samples from the window.
    /// </summary>
    public void Clear()
    {
        _samples.Clear();
    }

    /// <summary>
    /// Gets the current sample count.
    /// </summary>
    public int Count => _samples.Count;
}
