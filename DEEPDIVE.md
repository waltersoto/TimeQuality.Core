# TimeQuality.Core Deep Dive

## Purpose

TimeQuality.Core centralizes time synchronization quality evaluation logic that is typically scattered across ad-hoc scripts, dashboards, and service-specific implementations. It provides consistent, repeatable, and deterministic analysis of time offset measurements.

## Core Problem

Timing systems (PTP, NTP, White Rabbit, GNSS) generate raw measurements:
- Offsets relative to reference sources
- Path delays
- Servo states

Teams need actionable signals from these measurements:
- Is synchronization stable?
- Are we within acceptable bounds?
- What specific issues exist?

TimeQuality.Core transforms raw measurements into health snapshots with clear state classification and diagnostic reasons.

## Architecture

### Data Flow

```
TimeSample → TimeQualityAnalyzer → TimeQualitySnapshot
                    ↓
              SampleWindow
                    ↓
            StatisticsHelper
                    ↓
          TimeQualityPolicy
```

### Core Types

**TimeSample**

Immutable record representing a single measurement:
- `Timestamp` (DateTimeOffset): When the measurement was taken
- `OffsetNs` (long): Time offset in nanoseconds (signed)
- `DelayNs` (long?): Optional path delay in nanoseconds

**TimeQualityState**

Enum representing health classification:
- `Good`: All metrics within acceptable bounds
- `Warning`: One or more metrics exceed warning thresholds
- `Bad`: One or more metrics exceed failure thresholds

**WindowConfig**

Defines how samples are retained:
- Count-based: Keep most recent N samples (default: 300)
- Time-based: Keep samples within duration (default: 5 minutes)

Factory methods:
```csharp
WindowConfig.CountBased(int capacity)
WindowConfig.TimeBased(TimeSpan duration)
```

**TimeQualityPolicy**

Defines health evaluation thresholds:
- `MaxAbsOffsetNs`: Maximum acceptable absolute offset
- `MaxJitterP95Ns`: Maximum acceptable jitter (95th percentile)
- `MaxAbsDriftNsPerSec`: Maximum acceptable drift rate

Each metric has separate warning and failure thresholds.

**TimeQualitySnapshot**

Immutable record containing analysis results:

Window information:
- `Count`: Number of samples in window
- `WindowType`: "count" or "time"
- `WindowDuration`: Duration for time-based windows

Metrics:
- `MeanOffsetNs`: Arithmetic mean of signed offsets
- `AbsOffsetP95Ns`: 95th percentile of absolute offsets
- `AbsOffsetP99Ns`: 99th percentile of absolute offsets
- `AbsOffsetMaxNs`: Maximum absolute offset
- `JitterP95Ns`: 95th percentile of jitter
- `JitterP99Ns`: 99th percentile of jitter
- `DriftNsPerSec`: Estimated drift via linear regression

Health:
- `State`: Good, Warning, or Bad
- `Reasons`: Array of human-readable diagnostic strings

## Metrics Definitions

### Mean Offset

Arithmetic mean of signed offset values:
```
mean_offset = sum(OffsetNs) / count
```

Indicates systematic bias in synchronization.

### Absolute Offset Percentiles

Percentiles of absolute offset magnitudes:
```
abs_offsets = |OffsetNs| for each sample
p95 = 95th percentile of abs_offsets
p99 = 99th percentile of abs_offsets
max = maximum of abs_offsets
```

Indicates worst-case synchronization accuracy.

### Jitter

Variability in offset measurements, computed from successive differences:
```
diffs = |OffsetNs[i] - OffsetNs[i-1]| for ordered samples
jitter_p95 = 95th percentile of diffs
jitter_p99 = 99th percentile of diffs
```

Samples are ordered by timestamp before computing differences. Indicates stability of synchronization.

### Drift

Rate of offset change over time, computed via linear regression:
```
x = seconds since first sample
y = OffsetNs
drift = slope of linear regression (y ~ x)
```

Units: ns/s (nanoseconds per second). Positive drift means offset is increasing over time. Indicates clock frequency mismatch.

## Windowing Behavior

### Count-Based Windowing

Maintains a fixed-capacity buffer of most recent samples:
- When capacity is reached, oldest sample is discarded on new addition
- All metrics computed from samples in buffer
- Deterministic: same sequence of samples produces same results

Example with capacity=3:
```
Add(t1) → [t1]
Add(t2) → [t1, t2]
Add(t3) → [t1, t2, t3]
Add(t4) → [t2, t3, t4]  // t1 discarded
```

### Time-Based Windowing

Maintains samples within a time duration relative to newest sample:
- Samples with `Timestamp < (newest.Timestamp - duration)` are discarded
- Window size varies based on sample arrival rate
- Deterministic: same samples with same timestamps produce same results

Example with duration=5min:
```
Add(t=10:00) → [10:00]
Add(t=10:02) → [10:00, 10:02]
Add(t=10:06) → [10:02, 10:06]  // 10:00 outside 5min window
```

### Out-of-Order Timestamps

Samples are always ordered by timestamp before metric computation. Adding samples out of order is supported but may affect windowing behavior in time-based mode.

## Health Evaluation

Health state is determined by comparing metrics against policy thresholds:

**Evaluation Order:**
1. Check all failure thresholds
2. If any exceeded → State = Bad
3. Check all warning thresholds
4. If any exceeded → State = Warning
5. Otherwise → State = Good

**Reasons Array:**

Contains one string per triggered condition, in deterministic order:
- Offset failures
- Jitter failures
- Drift failures
- Offset warnings
- Jitter warnings
- Drift warnings

Example reasons:
```
"Absolute offset p95 (5000 ns) exceeds failure threshold (1000 ns)"
"Jitter p95 (800 ns) exceeds warning threshold (500 ns)"
"Drift (15.2 ns/s) exceeds warning threshold (10.0 ns/s)"
```

## Edge Cases

**Zero Samples:**
- Snapshot returns Count=0
- All metrics are 0 or null
- State is Good (no data, no problems)
- Reasons is empty

**One Sample:**
- Mean offset computed normally
- Percentiles equal the single value
- Jitter is 0 (no successive differences)
- Drift is 0 (cannot compute slope)

**Two Samples:**
- All metrics computed normally
- Jitter has one value (single difference)
- Drift computed from two points

**Identical Timestamps:**
- Samples are ordered arbitrarily but consistently
- Drift computation may be undefined (zero time delta)
- Implementation should handle gracefully

## JSON Serialization

All snapshot types use simple CLR types compatible with System.Text.Json:
- Primitives: int, long, double, string
- Arrays: string[]
- No custom converters required

Example JSON output:
```json
{
  "count": 300,
  "windowType": "count",
  "meanOffsetNs": 125.5,
  "absOffsetP95Ns": 1500,
  "absOffsetP99Ns": 2100,
  "absOffsetMaxNs": 2500,
  "jitterP95Ns": 450,
  "jitterP99Ns": 680,
  "driftNsPerSec": 2.3,
  "state": "Good",
  "reasons": []
}
```

## Non-Goals

TimeQuality.Core deliberately excludes:
- File or network IO
- Logging frameworks
- Metrics exporters (Prometheus, OpenTelemetry)
- Charting or visualization
- Protocol implementations (PTP, NTP, White Rabbit)
- Hardware access (PHC, GNSS)

These concerns belong in separate packages or application code.

## Use Cases

**Monitoring Services:**
```csharp
// Periodic health check
var snapshot = analyzer.GetSnapshot();
if (snapshot.State != TimeQualityState.Good)
{
    alerting.Trigger(snapshot.Reasons);
}
```

**Testing:**
```csharp
// Verify synchronization quality in integration tests
var analyzer = new TimeQualityAnalyzer(strictPolicy, window);
foreach (var sample in testData)
    analyzer.AddSample(sample);

var snapshot = analyzer.GetSnapshot();
Assert.Equal(TimeQualityState.Good, snapshot.State);
Assert.True(snapshot.AbsOffsetMaxNs < 1000);
```

**Analysis:**
```csharp
// Batch analysis of historical data
var analyzer = new TimeQualityAnalyzer(policy, window);
foreach (var sample in historicalSamples)
    analyzer.AddSample(sample);

var json = JsonSerializer.Serialize(analyzer.GetSnapshot());
File.WriteAllText("analysis.json", json);
```

## Performance Characteristics

**AddSample Complexity:**
- Count-based: O(1) amortized
- Time-based: O(1) amortized with periodic O(n) cleanup

**GetSnapshot Complexity:**
- O(n log n) where n = window size
- Dominated by sorting for percentile calculation

**Memory Usage:**
- O(n) where n = window size
- No allocations during steady-state operation (after window fills)

## Versioning

**v0.1.0:** Initial release
- Count-based windowing
- Core metrics (mean, max, p95/p99, jitter, drift)
- Basic health policy

**v0.2.0:** (Planned)
- Time-based windowing
- Additional percentiles
- Enhanced policy options

## Contributing

This library follows strict design principles:
- No external dependencies
- Deterministic behavior
- Comprehensive test coverage
- Clear documentation

All contributions must maintain these principles.
