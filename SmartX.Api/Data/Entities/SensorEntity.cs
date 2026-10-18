namespace SmartX.Api.Data.Entities;

using SmartX.Core.Enums;

/// <summary>
/// entity representing a sensor registration record in the database
/// </summary>
public class SensorEntity
{
    public Guid Id { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int LocationNodeId { get; set; }
    public LocationNodeEntity? LocationNode { get; set; }
    public DateTime? LastSeenUtc { get; set; }
    public double? OverrideState { get; set; }

}
