namespace SmartX.Api.Services;

/// <summary>
/// thread safe singleton implementation of the simulation clock
/// </summary>
public class SimulationClock : ISimulationClock
{
    #region Fields

    private readonly object SyncRoot = new object();
    private DateTime CurrentTime;

    #endregion

    #region Properties

    public DateTime CurrentUtc
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.CurrentTime;
            }
        }
    }

    public int IntervalSeconds { get; } = 60;

    #endregion

    #region Constructors

    // initialises a new instance of SimulationClock,
    public SimulationClock()
    {
        this.CurrentTime = DateTime.UtcNow;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method moves forward the simulation clock to the specified mock timestamp
    public void Advance(DateTime simulatedUtc)
    {

        lock (this.SyncRoot)
        {
            this.CurrentTime = simulatedUtc;
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\