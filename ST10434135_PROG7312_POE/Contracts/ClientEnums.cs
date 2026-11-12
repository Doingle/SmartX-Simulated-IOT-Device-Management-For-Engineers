namespace SmartX.Interface.Contracts;

/// <summary>
/// local copy of sensor category enum for client application
/// </summary>
public enum SensorCategory
{
    Environmental = 0,
    PowerConsumption = 1,
    Actuator = 2,
    PerformanceMetric = 3,
    NetworkRelay = 4
}

/// <summary>
/// local copy of telemetry value kind enum for client application
/// </summary>
public enum TelemetryValueKind
{
    Float = 0,
    Int = 1,
    Bool = 2
}
