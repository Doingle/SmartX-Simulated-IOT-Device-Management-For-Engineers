namespace SmartX.Api.Contracts;

using SmartX.Core.Enums;

/// <summary>
/// dto representing a burst array batch uplink payload
/// </summary>
public class TelemetryBatchDto
{
    public Guid SensorId { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public double[][] Batches { get; set; } = Array.Empty<double[]>();
    public DateTime StartedUtc { get; set; }
    public int IntervalSeconds { get; set; }
    public string? MacAddress { get; set; }
    public PacketPriority Priority { get; set; } = PacketPriority.Standard;
}

/// <summary>
/// dto representing a historical telemetry reading
/// </summary>
public class TelemetryReadingDto
{
    public long Id { get; set; }
    public Guid SensorId { get; set; }
    public DateTime TimestampUtc { get; set; }
    public double Value { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public bool IsAnomaly { get; set; }
    public string? AnomalyReason { get; set; }
    public Guid BatchId { get; set; }
    public int SequenceIndex { get; set; }
}
