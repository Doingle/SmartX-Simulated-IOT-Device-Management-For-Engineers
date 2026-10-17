namespace SmartX.Core.Telemetry;

/// <summary>
/// represents one reading plotted on a sensor timeline
/// </summary>
public readonly struct TimelinePoint
{
    #region Properties

    public double Value { get; }
    public bool IsAnomaly { get; }
    public string? AnomalyReason { get; }

    #endregion

    #region Constructors

    // initialises a new timeline point
    public TimelinePoint(double value, bool isAnomaly, string? anomalyReason)
    {
        this.Value = value;
        this.IsAnomaly = isAnomaly;
        this.AnomalyReason = anomalyReason;
    }

    #endregion
}
//------------------------------EOF------------------------------\\
