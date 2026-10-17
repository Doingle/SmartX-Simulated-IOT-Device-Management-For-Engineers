namespace SmartX.Core.Streaming;

using SmartX.Core.Enums;

/// <summary>
/// two lane ingestion queue holding a fifo standard lane and a severity ordered critical lane
/// </summary>
public class IngestionQueue<T>
{
    #region Fields

    private readonly Queue<T> StandardLane = new Queue<T>();
    private readonly PriorityQueue<T, (int Severity, long Sequence)> CriticalLane;
    private readonly SemaphoreSlim ItemsAvailable = new SemaphoreSlim(0);
    private readonly object SyncRoot = new object();
    private long CriticalSequence;

    #endregion

    #region Properties

    // standard count
    public int StandardCount
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.StandardLane.Count;
            }
        }
    }

    // critical count
    public int CriticalCount
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.CriticalLane.Count;
            }
        }
    }

    #endregion

    #region Constructors

    // initialises a new ingestion queue whose critical lane orders by highest severity then by arrival
    public IngestionQueue()
    {
        this.CriticalLane = new PriorityQueue<T, (int Severity, long Sequence)>(
            Comparer<(int Severity, long Sequence)>.Create(CompareCritical));
    }

    #endregion

    #region Methods

    //------------------------------
    // this method adds an item to the back of the fifo standard lane
    public void EnqueueStandard(T item)
    {

        lock (this.SyncRoot)
        {
            this.StandardLane.Enqueue(item);
        }

        this.ItemsAvailable.Release();

    }

    //------------------------------
    // this method adds an item to the critical lane ranked by severity
    public void EnqueueCritical(T item, int severity)
    {

        lock (this.SyncRoot)
        {
            // this sequence number keeps arrival order between items of equal severity
            this.CriticalSequence++;
            this.CriticalLane.Enqueue(item, (severity, this.CriticalSequence));
        }

        this.ItemsAvailable.Release();

    }

    //------------------------------
    // this method waits until at least one item is waiting in either lane
    // returns a task that completes when an item is available
    public Task WaitForItemAsync(CancellationToken ct)
    {

        return this.ItemsAvailable.WaitAsync(ct);

    }

    //------------------------------
    // this method removes the next item, always draining the critical lane before the standard lane
    // returns true when an item was removed along with the lane it came from
    public bool TryDequeue(out T item, out PacketPriority lane)
    {

        lock (this.SyncRoot)
        {
            // this if statement lets critical packets bypass everything waiting in the standard lane
            if (this.CriticalLane.TryDequeue(out T critical, out _))
            {
                item = critical;
                lane = PacketPriority.Critical;
                return true;
            }

            if (this.StandardLane.TryDequeue(out T standard))
            {
                item = standard;
                lane = PacketPriority.Standard;
                return true;
            }
        }

        item = default!;
        lane = PacketPriority.Standard;
        return false;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method orders critical entries by highest severity first then lowest sequence first
    // returns a negative number when left should leave the queue before right
    private static int CompareCritical((int Severity, long Sequence) left, (int Severity, long Sequence) right)
    {

        int severityOrder = right.Severity.CompareTo(left.Severity);
        if (severityOrder != 0)
        {
            return severityOrder;
        }

        return left.Sequence.CompareTo(right.Sequence);

    }

    #endregion
}
//------------------------------EOF------------------------------\\
