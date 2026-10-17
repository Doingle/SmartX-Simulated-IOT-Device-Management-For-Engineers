namespace SmartX.Core.Analysis;

/// <summary>
/// tracks unique active alert states so duplicate alerts are never raised twice
/// </summary>
public class AlertStateTracker
{
    #region Fields

    private readonly HashSet<AlertKey> ActiveAlerts = new HashSet<AlertKey>();
    private readonly Dictionary<AlertKey, DateTime> RaisedAtUtc = new Dictionary<AlertKey, DateTime>();
    private readonly object SyncRoot = new object();
    private long DuplicatesSuppressed;

    #endregion

    #region Properties

    // active count
    public int ActiveCount
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.ActiveAlerts.Count;
            }
        }
    }

    // suppressed duplicate count
    public long SuppressedDuplicateCount
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.DuplicatesSuppressed;
            }
        }
    }

    #endregion

    #region Constructors

    // initialises a new alert state tracker instance
    public AlertStateTracker()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method raises an alert only when it is not already active
    // returns true when the alert is new and false when it was a duplicate
    public bool TryRaise(AlertKey key, DateTime raisedUtc)
    {

        lock (this.SyncRoot)
        {
            // this if statement relies on HashSet.Add returning false for an element that is already present
            if (this.ActiveAlerts.Add(key))
            {
                this.RaisedAtUtc[key] = raisedUtc;
                return true;
            }

            this.DuplicatesSuppressed++;
            return false;
        }

    }

    //------------------------------
    // this method clears an active alert
    // returns true when an alert was removed
    public bool TryClear(AlertKey key)
    {

        lock (this.SyncRoot)
        {
            if (this.ActiveAlerts.Remove(key))
            {
                this.RaisedAtUtc.Remove(key);
                return true;
            }

            return false;
        }

    }

    //------------------------------
    // this method checks whether an alert is currently active
    // returns true if the alert is active
    public bool IsActive(AlertKey key)
    {

        lock (this.SyncRoot)
        {
            return this.ActiveAlerts.Contains(key);
        }

    }

    //------------------------------
    // this method captures a point in time snapshot of all active alerts and their timestamps
    // returns a copy of the active alerts
    public List<KeyValuePair<AlertKey, DateTime>> Snapshot()
    {

        lock (this.SyncRoot)
        {
            return new List<KeyValuePair<AlertKey, DateTime>>(this.RaisedAtUtc);
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\
