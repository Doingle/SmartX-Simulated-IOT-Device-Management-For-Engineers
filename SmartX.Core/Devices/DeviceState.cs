namespace SmartX.Core.Devices;

using SmartX.Core.Collections;
using SmartX.Core.Enums;

/// <summary>
/// represents the live in memory state of one registered device
/// </summary>
public class DeviceState
{
    #region Properties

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
    public bool LastIsAnomaly { get; set; }
    public string? LastAnomalyReason { get; set; }
    public int ConsecutiveNormalReadings { get; set; }
    public double? OverrideState { get; set; }
    public RingBuffer<double> RecentValues { get; } = new RingBuffer<double>(20);
    public RingBuffer<bool> RecentAnomalyFlags { get; } = new RingBuffer<bool>(20);

    // is actuator
    public bool IsActuator
    {
        get
        {
            return this.Category == SensorCategory.Actuator;
        }
    }

    #endregion

    #region Constructors

    // initialises a new device state instance
    public DeviceState()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\
