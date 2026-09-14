namespace SmartX.Api.Contracts;

using SmartX.Core.Enums;

/// <summary>
/// dto for registering a new sensor
/// </summary>
public class SensorRegistrationDto
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int LocationNodeId { get; set; }
}

/// <summary>
/// dto representing a registered sensor details
/// </summary>
public class SensorDto
{
    public Guid Id { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int LocationNodeId { get; set; }
    public string LocationPath { get; set; } = string.Empty;
    public DateTime? LastSeenUtc { get; set; }
    public bool IsConnected { get; set; }
    public bool HasEverReported => this.LastSeenUtc.HasValue;
}
