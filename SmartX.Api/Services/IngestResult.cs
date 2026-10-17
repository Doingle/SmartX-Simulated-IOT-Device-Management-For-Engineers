namespace SmartX.Api.Services;

using SmartX.Api.Data.Entities;
using SmartX.Core.Enums;

/// <summary>
/// describes the outcome of ingesting one telemetry batch
/// </summary>
public class IngestResult
{
    #region Properties

    public int Count { get; set; }
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public DateTime LastTimestampUtc { get; set; }
    public double LastValue { get; set; }
    public bool LastIsAnomaly { get; set; }
    public string? LastAnomalyReason { get; set; }
    public int ConsecutiveNormalReadings { get; set; }
    public List<TelemetryRecordEntity> Records { get; set; } = new();

    #endregion

}
//------------------------------EOF------------------------------\\
