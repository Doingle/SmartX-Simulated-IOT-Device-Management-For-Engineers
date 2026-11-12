namespace SmartX.Core.Telemetry;

using SmartX.Core.Enums;

/// <summary>
/// provides factory methods to instantiate closed generic telemetry packets from raw telemetry inputs
/// </summary>
public static class TelemetryPacketFactory
{
    #region Methods

    //------------------------------
    // this method constructs an ITelemetryPacket instance matching the specified TelemetryValueKind
    // returns strongly typed ITelemetryPacket
    public static ITelemetryPacket Create(Guid sensorId, DateTime timestampUtc, TelemetryValueKind kind, double rawValue)
    {

        switch (kind)
        {
            case TelemetryValueKind.Float:
                // Float readings keep full precision; the value kind name stays Float for the API contract
                return new TelemetryPacket<double>(sensorId, timestampUtc, kind, rawValue);

            case TelemetryValueKind.Int:
                return new TelemetryPacket<int>(sensorId, timestampUtc, kind, (int)rawValue);

            case TelemetryValueKind.Bool:
                return new TelemetryPacket<bool>(sensorId, timestampUtc, kind, rawValue != 0.0);

            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\