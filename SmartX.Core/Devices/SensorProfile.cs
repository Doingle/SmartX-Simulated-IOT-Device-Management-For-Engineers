namespace SmartX.Core.Devices;

using SmartX.Core.Enums;

/// <summary>
/// represents the static domain agnostic registration profile of an IoT sensor
/// </summary>
public class SensorProfile
{
    #region Properties

    public Guid Id { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int LocationNodeId { get; set; }

    #endregion

    #region Constructors

    // initialises a new sensor profile instance
    public SensorProfile()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\