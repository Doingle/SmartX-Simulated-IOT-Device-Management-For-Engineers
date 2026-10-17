namespace SmartX.Api.Streaming;

using SmartX.Api.Contracts;
using SmartX.Core.Enums;

/// <summary>
/// tracks stream throughput wait times and processed packet counters across lanes
/// </summary>
public class StreamStatistics
{
    #region Fields

    private readonly object SyncRoot = new object();
    private long StandardEnqueued;
    private long CriticalEnqueued;
    private long StandardProcessed;
    private long CriticalProcessed;
    private double TotalStandardWaitMs;
    private double? LastCriticalWaitMs;
    private string? LastCriticalDevice;
    private DateTime? LastCriticalProcessedUtc;
    private DateTime? LastPacketReceivedUtc;

    #endregion

    #region Constructors

    // initialises a new stream statistics instance
    public StreamStatistics()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method counts a packet entering a lane and stamps the last received time
    public void RecordEnqueued(PacketPriority lane)
    {

        lock (this.SyncRoot)
        {
            this.LastPacketReceivedUtc = DateTime.UtcNow;

            // this if statement tracks which lane received the inbound packet
            if (lane == PacketPriority.Critical)
            {
                this.CriticalEnqueued++;
            }
            else
            {
                this.StandardEnqueued++;
            }
        }

    }

    //------------------------------
    // this method counts a processed packet and its waiting time in the queue
    public void RecordProcessed(PacketPriority lane, double waitMs, string deviceName)
    {

        lock (this.SyncRoot)
        {
            // this if statement records lane specific metrics and wait timings
            if (lane == PacketPriority.Critical)
            {
                this.CriticalProcessed++;
                this.LastCriticalWaitMs = waitMs;
                this.LastCriticalDevice = deviceName;
                this.LastCriticalProcessedUtc = DateTime.UtcNow;
            }
            else
            {
                this.StandardProcessed++;
                this.TotalStandardWaitMs += waitMs;
            }
        }

    }

    //------------------------------
    // this method copies the counters into a status dto
    // returns a populated StreamStatusDto with only the counter fields filled
    public StreamStatusDto ToStatusDto()
    {

        lock (this.SyncRoot)
        {
            double avgWait = this.StandardProcessed == 0
                ? 0
                : Math.Round(this.TotalStandardWaitMs / this.StandardProcessed, 2);

            return new StreamStatusDto
            {
                StandardEnqueued = this.StandardEnqueued,
                CriticalEnqueued = this.CriticalEnqueued,
                StandardProcessed = this.StandardProcessed,
                CriticalProcessed = this.CriticalProcessed,
                AverageStandardWaitMs = avgWait,
                LastCriticalWaitMs = this.LastCriticalWaitMs.HasValue ? Math.Round(this.LastCriticalWaitMs.Value, 2) : null,
                LastCriticalDevice = this.LastCriticalDevice,
                LastCriticalProcessedUtc = this.LastCriticalProcessedUtc,
                LastPacketReceivedUtc = this.LastPacketReceivedUtc
            };
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\
