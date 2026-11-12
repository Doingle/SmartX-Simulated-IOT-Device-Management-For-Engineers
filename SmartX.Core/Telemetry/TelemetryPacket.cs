namespace SmartX.Core.Telemetry;

using SmartX.Core.Enums;

// this class provides a strongly typed generic container without boxing value types
/// <summary>
/// represents a strongly typed unboxed telemetry packet
/// </summary>
public sealed class TelemetryPacket<T> : ITelemetryPacket where T : struct
{
    #region Properties

    public Guid SensorId { get; }
    public DateTime TimestampUtc { get; }
    public TelemetryValueKind Kind { get; }
    public T Value { get; }

    // converts the typed value using the cached per-type delegate without boxing
    public double NumericValue
    {
        get
        {
            return TelemetryValueConverter<T>.ToNumeric(this.Value);
        }
    }

    #endregion

    #region Constructors

    // initialises a new instance of the TelemetryPacket class
    public TelemetryPacket(Guid sensorId, DateTime timestampUtc, TelemetryValueKind kind, T value)
    {
        this.SensorId = sensorId;
        this.TimestampUtc = timestampUtc;
        this.Kind = kind;
        this.Value = value;
    }

    #endregion
}
//------------------------------EOF------------------------------\\