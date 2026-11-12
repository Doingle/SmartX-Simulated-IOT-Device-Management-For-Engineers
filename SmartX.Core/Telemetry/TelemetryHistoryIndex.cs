namespace SmartX.Core.Telemetry;

using System.Diagnostics;
using SmartX.Core.Collections;

/// <summary>
/// keeps the complete reading history of every sensor in one avl tree per sensor for fast time range queries
/// </summary>
public class TelemetryHistoryIndex : IDisposable
{
    #region Fields

    private readonly Dictionary<Guid, AvlTree<DateTime, TimelinePoint>> Trees = new Dictionary<Guid, AvlTree<DateTime, TimelinePoint>>();
    // many readers (pages and endpoints) and one writer (the ingestion worker), so readers never block each other
    private readonly ReaderWriterLockSlim Gate = new ReaderWriterLockSlim();

    #endregion

    #region Properties

    // number of sensors that have at least one reading
    public int SensorCount
    {
        get
        {
            this.Gate.EnterReadLock();
            try
            {
                return this.Trees.Count;
            }
            finally
            {
                this.Gate.ExitReadLock();
            }
        }
    }

    // number of readings held across every sensor
    public int TotalPoints
    {
        get
        {
            this.Gate.EnterReadLock();
            try
            {
                int total = 0;
                foreach (AvlTree<DateTime, TimelinePoint> tree in this.Trees.Values)
                {
                    total += tree.Count;
                }

                return total;
            }
            finally
            {
                this.Gate.ExitReadLock();
            }
        }
    }

    #endregion

    #region Constructors

    // initialises an empty history index
    public TelemetryHistoryIndex()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method stores one reading in the sensor's tree and creates the tree on the first reading
    public void Record(Guid sensorId, DateTime timestampUtc, TimelinePoint point)
    {

        this.Gate.EnterWriteLock();
        try
        {
            this.GetOrCreateTree(sensorId).AddOrUpdate(NormaliseUtc(timestampUtc), point);
        }
        finally
        {
            this.Gate.ExitWriteLock();
        }

    }

    //------------------------------
    // this method stores many readings for one sensor under a single write lock, used when loading from the database
    // returns the number of new timestamps added
    public int RecordMany(Guid sensorId, IReadOnlyList<KeyValuePair<DateTime, TimelinePoint>> readings)
    {

        int added = 0;
        this.Gate.EnterWriteLock();
        try
        {
            AvlTree<DateTime, TimelinePoint> tree = this.GetOrCreateTree(sensorId);
            for (int i = 0; i < readings.Count; i++)
            {
                if (tree.AddOrUpdate(NormaliseUtc(readings[i].Key), readings[i].Value))
                {
                    added++;
                }
            }
        }
        finally
        {
            this.Gate.ExitWriteLock();
        }

        return added;

    }

    //------------------------------
    // this method answers a time range query for one sensor and measures how long the tree took
    // returns the readings in time order with the tree statistics, empty when the sensor has no history
    public HistoryQueryResult Query(Guid sensorId, DateTime fromUtc, DateTime toUtc)
    {

        HistoryQueryResult result = new HistoryQueryResult
        {
            SensorId = sensorId,
            FromUtc = NormaliseUtc(fromUtc),
            ToUtc = NormaliseUtc(toUtc)
        };

        this.Gate.EnterReadLock();
        try
        {
            // this if statement leaves the result empty for a sensor that has never reported
            if (!this.Trees.TryGetValue(sensorId, out AvlTree<DateTime, TimelinePoint>? tree))
            {
                return result;
            }

            long started = Stopwatch.GetTimestamp();
            RangeQueryResult<DateTime, TimelinePoint> range = tree.RangeQuery(result.FromUtc, result.ToUtc);
            TimeSpan elapsed = Stopwatch.GetElapsedTime(started);

            result.Points = range.Items;
            result.NodesVisited = range.NodesVisited;
            result.TotalPoints = range.TreeSize;
            result.TreeHeight = range.TreeHeight;
            result.Rotations = tree.RotationCount;
            result.ElapsedMicroseconds = elapsed.TotalMicroseconds;
        }
        finally
        {
            this.Gate.ExitReadLock();
        }

        return result;

    }

    //------------------------------
    // this method reads the first and last timestamps held for a sensor so a page can offer a sensible default range
    // returns true when the sensor has history
    public bool TryGetBounds(Guid sensorId, out DateTime firstUtc, out DateTime lastUtc)
    {

        this.Gate.EnterReadLock();
        try
        {
            if (this.Trees.TryGetValue(sensorId, out AvlTree<DateTime, TimelinePoint>? tree)
                && tree.TryGetMin(out firstUtc)
                && tree.TryGetMax(out lastUtc))
            {
                return true;
            }
        }
        finally
        {
            this.Gate.ExitReadLock();
        }

        firstUtc = default;
        lastUtc = default;
        return false;

    }

    //------------------------------
    // this method releases the reader writer lock
    public void Dispose()
    {

        this.Gate.Dispose();

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method finds the sensor's tree or adds a new one, the caller must hold the write lock
    // returns the tree
    private AvlTree<DateTime, TimelinePoint> GetOrCreateTree(Guid sensorId)
    {

        if (!this.Trees.TryGetValue(sensorId, out AvlTree<DateTime, TimelinePoint>? tree))
        {
            tree = new AvlTree<DateTime, TimelinePoint>();
            this.Trees[sensorId] = tree;
        }

        return tree;

    }

    //------------------------------
    // this helper method turns local times into utc and marks unspecified database times as utc
    // returns the utc timestamp
    private static DateTime NormaliseUtc(DateTime value)
    {

        // this if statement converts real local times so a client in another time zone still queries the right range
        if (value.Kind == DateTimeKind.Local)
        {
            return value.ToUniversalTime();
        }

        return DateTime.SpecifyKind(value, DateTimeKind.Utc);

    }

    #endregion
}
//------------------------------EOF------------------------------\\

