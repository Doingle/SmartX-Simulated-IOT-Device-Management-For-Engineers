namespace SmartX.Core.Telemetry;

// this class provides jagged array batch staging for variable length bursts
/// <summary>
/// provides jagged array batch staging for variable length telemetry bursts
/// </summary>
public class TelemetryBatchBuffer<T> where T : struct
{
    #region Fields

    private readonly List<T[]> Batches = new();
    private int FlushThreshold;

    #endregion

    #region Properties

    public int BatchCount
    {
        get
        {
            return this.Batches.Count;
        }
    }

    public int TotalReadings
    {
        get
        {
            int count = 0;
            for (int i = 0; i < this.Batches.Count; i++)
            {
                count += this.Batches[i].Length;
            }
            return count;
        }
    }

    #endregion

    #region Constructors

    // initialises a new telemetry batch buffer with a flush threshold
    public TelemetryBatchBuffer(int flushThreshold = 20)
    {
        this.FlushThreshold = flushThreshold;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method adds an array burst batch into the jagged staging list
    public void AddBatch(T[] batch)
    {

        this.Batches.Add(batch);

    }

    //------------------------------
    // this method determines whether the total buffered readings have reached the flush threshold
    // returns true when TotalReadings is greater than or equal to FlushThreshold
    public bool ShouldFlush()
    {

        return this.TotalReadings >= this.FlushThreshold;

    }

    //------------------------------
    // this method flattens the staged jagged batches into a single list and clears the buffer
    // returns a flattened list of all staged readings
    public List<T> Flush()
    {

        List<T> result = new List<T>(this.TotalReadings);
        for (int i = 0; i < this.Batches.Count; i++)
        {
            T[] batch = this.Batches[i];
            for (int j = 0; j < batch.Length; j++)
            {
                result.Add(batch[j]);
            }
        }
        this.Batches.Clear();
        return result;

    }

    //------------------------------
    // this method snapshots the staged batches as a true jagged array
    // returns a new jagged array representation of the staged batches
    public T[][] SnapshotJagged()
    {

        return this.Batches.ToArray();

    }

    #endregion
}
//------------------------------EOF------------------------------\\