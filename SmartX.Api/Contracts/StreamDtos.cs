namespace SmartX.Api.Contracts;

using SmartX.Core.Enums;

/// <summary>
/// dto representing an accepted telemetry packet response
/// </summary>
public class TelemetryAcceptedDto
{
    public string Lane { get; set; } = string.Empty;
    public int Severity { get; set; }
    public int StandardQueueDepth { get; set; }
    public int CriticalQueueDepth { get; set; }
}

/// <summary>
/// dto representing a live device stream status with connection and alert states
/// </summary>
public class DeviceStreamDto
{
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int LocationNodeId { get; set; }
    public string LocationPath { get; set; } = string.Empty;
    public DateTime? LastSeenUtc { get; set; }
    public double? LastValue { get; set; }
    public bool IsConnected { get; set; }
    public bool HasDisconnectAlert { get; set; }
    public bool HasAnomalyAlert { get; set; }
    public string? LastAnomalyReason { get; set; }
    public double? OverrideState { get; set; }
    public bool IsActuator { get; set; }
}

/// <summary>
/// dto representing overall real-time stream status and statistics
/// </summary>
public class StreamStatusDto
{
    public int StandardQueueDepth { get; set; }
    public int CriticalQueueDepth { get; set; }
    public long StandardEnqueued { get; set; }
    public long CriticalEnqueued { get; set; }
    public long StandardProcessed { get; set; }
    public long CriticalProcessed { get; set; }
    public double AverageStandardWaitMs { get; set; }
    public double? LastCriticalWaitMs { get; set; }
    public string? LastCriticalDevice { get; set; }
    public DateTime? LastCriticalProcessedUtc { get; set; }
    public DateTime? LastPacketReceivedUtc { get; set; }
    public int ActiveAlertCount { get; set; }
    public long SuppressedDuplicateAlerts { get; set; }
    public int RegisteredDevices { get; set; }
    public DateTime SimulatedUtc { get; set; }
}

/// <summary>
/// dto representing one live processed reading feed entry
/// </summary>
public class FeedEntryDto
{
    public long Sequence { get; set; }
    public DateTime ProcessedUtc { get; set; }
    public DateTime ReadingTimestampUtc { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public double Value { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int ReadingCount { get; set; }
    public string Lane { get; set; } = string.Empty;
    public int Severity { get; set; }
    public double WaitMs { get; set; }
    public bool IsAnomaly { get; set; }
    public string? AnomalyReason { get; set; }
}

/// <summary>
/// dto representing an active alert for a registered device
/// </summary>
public class AlertDto
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public DateTime RaisedUtc { get; set; }
}

/// <summary>
/// dto representing the current simulation clock time and interval
/// </summary>
public class SimulationClockDto
{
    public DateTime CurrentUtc { get; set; }
    public int IntervalSeconds { get; set; }
}

/// <summary>
/// dto representing one point on a sensor timeline
/// </summary>
public class TimelinePointDto
{
    public DateTime TimestampUtc { get; set; }
    public double Value { get; set; }
    public bool IsAnomaly { get; set; }
    public string? AnomalyReason { get; set; }
}
