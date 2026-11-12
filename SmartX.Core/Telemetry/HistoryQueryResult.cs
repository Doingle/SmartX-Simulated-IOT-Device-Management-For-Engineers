namespace SmartX.Core.Telemetry;

/// <summary>
/// describes the readings returned for one sensor and time range together with how the tree answered the query
/// </summary>
public class HistoryQueryResult
{
    #region Properties

    public Guid SensorId { get; set; }
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public List<KeyValuePair<DateTime, TimelinePoint>> Points { get; set; } = new List<KeyValuePair<DateTime, TimelinePoint>>();
    public int NodesVisited { get; set; }
    public int TotalPoints { get; set; }
    public int TreeHeight { get; set; }
    public int Rotations { get; set; }
    public double ElapsedMicroseconds { get; set; }

    #endregion

    #region Constructors

    // initialises an empty history query result
    public HistoryQueryResult()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\

