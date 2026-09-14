namespace SmartX.Api.Data.Entities;

using SmartX.Core.Enums;

/// <summary>
/// entity representing a single persisted telemetry reading record
/// </summary>
public class TelemetryRecordEntity
{
    public long Id { get; set; }
    public Guid SensorId { get; set; }
    public SensorEntity? Sensor { get; set; }
    public DateTime TimestampUtc { get; set; }
    public double Value { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public Guid BatchId { get; set; }
    public int SequenceIndex { get; set; }
    public bool IsAnomaly { get; set; }
    public string? AnomalyReason { get; set; }

}
