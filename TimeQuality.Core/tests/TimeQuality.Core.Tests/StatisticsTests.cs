using TimeQuality.Core.Internal;

namespace TimeQuality.Core.Tests;

public class StatisticsTests
{
    [Fact]
    public void Percentile_EmptyArray_ReturnsZero()
    {
        var result = StatisticsHelper.Percentile(Array.Empty<long>(), 0.95);
        Assert.Equal(0, result);
    }

    [Fact]
    public void Percentile_SingleValue_ReturnsThatValue()
    {
        var result = StatisticsHelper.Percentile(new long[] { 100 }, 0.95);
        Assert.Equal(100, result);
    }

    [Fact]
    public void Percentile_P50_ReturnsMedian()
    {
        var values = new long[] { 1, 2, 3, 4, 5 };
        var result = StatisticsHelper.Percentile(values, 0.5);
        Assert.Equal(3, result);
    }

    [Fact]
    public void Percentile_P95_CalculatesCorrectly()
    {
        var values = Enumerable.Range(1, 100).Select(i => (long)i).ToArray();
        var result = StatisticsHelper.Percentile(values, 0.95);
        Assert.InRange(result, 94, 96); // Should be around 95
    }

    [Fact]
    public void Percentile_P99_CalculatesCorrectly()
    {
        var values = Enumerable.Range(1, 100).Select(i => (long)i).ToArray();
        var result = StatisticsHelper.Percentile(values, 0.99);
        Assert.InRange(result, 98, 100); // Should be around 99
    }

    [Fact]
    public void Mean_EmptyArray_ReturnsZero()
    {
        var result = StatisticsHelper.Mean(Array.Empty<long>());
        Assert.Equal(0.0, result);
    }

    [Fact]
    public void Mean_CalculatesCorrectly()
    {
        var values = new long[] { 10, 20, 30, 40, 50 };
        var result = StatisticsHelper.Mean(values);
        Assert.Equal(30.0, result);
    }

    [Fact]
    public void LinearRegression_LessThanTwoPoints_ReturnsZero()
    {
        var points = new List<(double x, long y)> { (0, 100) };
        var result = StatisticsHelper.LinearRegression(points);
        Assert.Equal(0.0, result);
    }

    [Fact]
    public void LinearRegression_PositiveSlope_CalculatesCorrectly()
    {
        // y = 2x + 10
        var points = new List<(double x, long y)>
        {
            (0, 10),
            (1, 12),
            (2, 14),
            (3, 16),
            (4, 18)
        };
        var result = StatisticsHelper.LinearRegression(points);
        Assert.InRange(result, 1.9, 2.1); // Should be ~2.0
    }

    [Fact]
    public void LinearRegression_NegativeSlope_CalculatesCorrectly()
    {
        // y = -3x + 100
        var points = new List<(double x, long y)>
        {
            (0, 100),
            (1, 97),
            (2, 94),
            (3, 91),
            (4, 88)
        };
        var result = StatisticsHelper.LinearRegression(points);
        Assert.InRange(result, -3.1, -2.9); // Should be ~-3.0
    }

    [Fact]
    public void LinearRegression_ZeroSlope_ReturnsZero()
    {
        var points = new List<(double x, long y)>
        {
            (0, 50),
            (1, 50),
            (2, 50),
            (3, 50)
        };
        var result = StatisticsHelper.LinearRegression(points);
        Assert.InRange(result, -0.1, 0.1); // Should be ~0.0
    }

    [Fact]
    public void ComputeJitter_LessThanTwoSamples_ReturnsEmpty()
    {
        var samples = new List<TimeSample>
        {
            new TimeSample(DateTimeOffset.UtcNow, 100)
        };
        var result = StatisticsHelper.ComputeJitter(samples);
        Assert.Empty(result);
    }

    [Fact]
    public void ComputeJitter_CalculatesSuccessiveDifferences()
    {
        var baseTime = DateTimeOffset.UtcNow;
        var samples = new List<TimeSample>
        {
            new TimeSample(baseTime, 100),
            new TimeSample(baseTime.AddSeconds(1), 150),
            new TimeSample(baseTime.AddSeconds(2), 120),
            new TimeSample(baseTime.AddSeconds(3), 180)
        };

        var result = StatisticsHelper.ComputeJitter(samples);

        Assert.Equal(3, result.Length);
        Assert.Equal(50, result[0]);  // |150 - 100|
        Assert.Equal(30, result[1]);  // |120 - 150|
        Assert.Equal(60, result[2]);  // |180 - 120|
    }

    [Fact]
    public void ComputeJitter_HandlesNegativeOffsets()
    {
        var baseTime = DateTimeOffset.UtcNow;
        var samples = new List<TimeSample>
        {
            new TimeSample(baseTime, -100),
            new TimeSample(baseTime.AddSeconds(1), 50),
            new TimeSample(baseTime.AddSeconds(2), -75)
        };

        var result = StatisticsHelper.ComputeJitter(samples);

        Assert.Equal(2, result.Length);
        Assert.Equal(150, result[0]); // |50 - (-100)|
        Assert.Equal(125, result[1]); // |-75 - 50|
    }
}
