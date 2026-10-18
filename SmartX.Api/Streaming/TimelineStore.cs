namespace SmartX.Api.Streaming;

using SmartX.Core.Telemetry;

/// <summary>
/// holds one sorted timeline per sensor keyed by sensor id
/// </summary>
public class TimelineStore
{
    #region Fields

    private readonly Dictionary<Guid, SensorTimeline> Timelines = new Dictionary<Guid, SensorTimeline>();
    private readonly object SyncRoot = new object();

    #endregion

    #region Methods

    //------------------------------
    // this method returns the timeline for a sensor and creates it on first use
    // returns the sensor timeline
    public SensorTimeline GetOrCreate(Guid sensorId)
    {

        lock (this.SyncRoot)
        {
            if (!this.Timelines.TryGetValue(sensorId, out SensorTimeline? timeline))
            {
                timeline = new SensorTimeline(500);
                this.Timelines[sensorId] = timeline;
            }

            return timeline;
        }

    }

    //------------------------------
    // this method looks up an existing timeline
    // returns true when the sensor has a timeline
    public bool TryGet(Guid sensorId, out SensorTimeline timeline)
    {

        lock (this.SyncRoot)
        {
            if (this.Timelines.TryGetValue(sensorId, out SensorTimeline? foundTimeline))
            {
                timeline = foundTimeline;
                return true;
            }
        }

        timeline = null!;
        return false;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
