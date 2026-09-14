namespace SmartX.Core.Telemetry;

using SmartX.Core.Enums;

/// <summary>
/// defines the type agnostic interface for a telemetry packet payload
/// </summary>
public interface ITelemetryPacket
{
    Guid SensorId { get; }
    DateTime TimestampUtc { get; }
    TelemetryValueKind Kind { get; }
}
//------------------------------EOF------------------------------\\