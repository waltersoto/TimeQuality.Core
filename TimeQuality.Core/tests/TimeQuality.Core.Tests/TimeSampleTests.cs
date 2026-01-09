using TimeQuality.Core;

namespace TimeQuality.Core.Tests;

public class TimeSampleTests
{
    [Fact]
    public void TimeSample_Creation_WithAllProperties()
    {
        var timestamp = DateTimeOffset.UtcNow;
        var sample = new TimeSample(timestamp, 1500, 250);

        Assert.Equal(timestamp, sample.Timestamp);
        Assert.Equal(1500, sample.OffsetNs);
        Assert.Equal(250, sample.DelayNs);
    }

    [Fact]
    public void TimeSample_Creation_WithoutDelay()
    {
        var timestamp = DateTimeOffset.UtcNow;
        var sample = new TimeSample(timestamp, -500);

        Assert.Equal(timestamp, sample.Timestamp);
        Assert.Equal(-500, sample.OffsetNs);
        Assert.Null(sample.DelayNs);
    }

    [Fact]
    public void TimeSample_Comparison_OrdersByTimestamp()
    {
        var t1 = DateTimeOffset.UtcNow;
        var t2 = t1.AddSeconds(1);
        var t3 = t1.AddSeconds(2);

        var s1 = new TimeSample(t1, 100);
        var s2 = new TimeSample(t2, 200);
        var s3 = new TimeSample(t3, 300);

        var samples = new[] { s3, s1, s2 };
        Array.Sort(samples);

        Assert.Equal(s1, samples[0]);
        Assert.Equal(s2, samples[1]);
        Assert.Equal(s3, samples[2]);
    }

    [Fact]
    public void TimeSample_NegativeOffset_IsValid()
    {
        var sample = new TimeSample(DateTimeOffset.UtcNow, -1000000);
        Assert.Equal(-1000000, sample.OffsetNs);
    }
}
