using TimeQuality.Core;
using System.Text.Json;

// Example: Evaluating time synchronization quality

Console.WriteLine("TimeQuality.Core Example");
Console.WriteLine("========================\n");

// Configure policy and windowing
var policy = TimeQualityPolicy.Default();
var window = WindowConfig.CountBased(100);
var analyzer = new TimeQualityAnalyzer(policy, window);

// Simulate adding samples with good synchronization
Console.WriteLine("Scenario 1: Good synchronization");
var baseTime = DateTimeOffset.UtcNow;
for (int i = 0; i < 50; i++)
{
    analyzer.AddSample(new TimeSample(
        Timestamp: baseTime.AddSeconds(i),
        OffsetNs: 100 + i * 2, // Small, stable offset with minimal drift
        DelayNs: 200
    ));
}

var snapshot = analyzer.GetSnapshot();
PrintSnapshot(snapshot);

// Scenario 2: Warning state (high jitter)
Console.WriteLine("\nScenario 2: High jitter (Warning)");
var analyzer2 = new TimeQualityAnalyzer(policy, window);
for (int i = 0; i < 50; i++)
{
    analyzer2.AddSample(new TimeSample(
        Timestamp: baseTime.AddSeconds(i),
        OffsetNs: i % 2 == 0 ? 100 : 800_000, // Alternating offsets = high jitter
        DelayNs: 200
    ));
}

var snapshot2 = analyzer2.GetSnapshot();
PrintSnapshot(snapshot2);

// Scenario 3: Bad state (high offset)
Console.WriteLine("\nScenario 3: High offset (Bad)");
var analyzer3 = new TimeQualityAnalyzer(policy, window);
for (int i = 0; i < 50; i++)
{
    analyzer3.AddSample(new TimeSample(
        Timestamp: baseTime.AddSeconds(i),
        OffsetNs: 15_000_000 + i * 100, // 15ms offset - exceeds failure threshold
        DelayNs: 200
    ));
}

var snapshot3 = analyzer3.GetSnapshot();
PrintSnapshot(snapshot3);

// Demonstrate JSON serialization
Console.WriteLine("\nJSON Serialization Example:");
Console.WriteLine("---------------------------");
var json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine(json);

void PrintSnapshot(TimeQualitySnapshot s)
{
    Console.WriteLine($"  State: {s.State}");
    Console.WriteLine($"  Count: {s.Count}");
    Console.WriteLine($"  Mean Offset: {s.MeanOffsetNs:F2} ns");
    Console.WriteLine($"  Offset P95: {s.AbsOffsetP95Ns} ns");
    Console.WriteLine($"  Offset Max: {s.AbsOffsetMaxNs} ns");
    Console.WriteLine($"  Jitter P95: {s.JitterP95Ns} ns");
    Console.WriteLine($"  Drift: {s.DriftNsPerSec:F2} ns/s");
    
    if (s.Reasons.Length > 0)
    {
        Console.WriteLine("  Reasons:");
        foreach (var reason in s.Reasons)
        {
            Console.WriteLine($"    - {reason}");
        }
    }
}
