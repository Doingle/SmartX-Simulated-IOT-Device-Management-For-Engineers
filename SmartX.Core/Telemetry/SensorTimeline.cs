namespace SmartX.Core.Telemetry;

/// <summary>
/// keeps a bounded timestamp ordered history of readings for one sensor
/// </summary>
public class SensorTimeline
{
    #region Fields

    private readonly SortedDictionary<DateTime, TimelinePoint> Points = new SortedDictionary<DateTime, TimelinePoint>();
    private readonly int MaxPoints;
    private readonly object SyncRoot = new object();

    #endregion

    #region Properties

    // count
    public int Count
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.Points.Count;
            }
        }
    }

    #endregion

    #region Constructors

    // initialises a new sensor timeline with a maximum retained point count
    public SensorTimeline(int maxPoints = 500)
    {
        this.MaxPoints = maxPoints;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method records a point at its timestamp and trims the oldest points beyond the limit
    public void Record(DateTime timestampUtc, TimelinePoint point)
    {

        lock (this.SyncRoot)
        {
            // this indexer overwrites a reading that arrives twice for the same timestamp so the latest value wins
            this.Points[timestampUtc] = point;

            // this loop trims from the front because the sorted dictionary keeps the oldest key first
            while (this.Points.Count > this.MaxPoints)
            {
                DateTime oldest = this.Points.Keys.First();
                this.Points.Remove(oldest);
            }
        }

    }

    //------------------------------
    // this method reads points in timestamp order after an optional exclusive start time
    // returns up to take points, the newest ones when no start time is given
    public List<KeyValuePair<DateTime, TimelinePoint>> GetAfter(DateTime? afterUtc, int take)
    {

        Queue<KeyValuePair<DateTime, TimelinePoint>> window = new Queue<KeyValuePair<DateTime, TimelinePoint>>();

        lock (this.SyncRoot)
        {
            // this loop walks the keys in ascending order which the sorted dictionary guarantees
            foreach (KeyValuePair<DateTime, TimelinePoint> pair in this.Points)
            {
                if (afterUtc.HasValue && pair.Key <= afterUtc.Value)
                {
                    continue;
                }

                window.Enqueue(pair);

                // this if statement keeps only the newest points when the caller wants the latest window
                if (!afterUtc.HasValue && window.Count > take)
                {
                    window.Dequeue();
                }

                // this if statement stops early once a delta request has enough points
                if (afterUtc.HasValue && window.Count >= take)
                {
                    break;
                }
            }
        }

        return new List<KeyValuePair<DateTime, TimelinePoint>>(window);

    }

    #endregion
}
//------------------------------EOF------------------------------\\
