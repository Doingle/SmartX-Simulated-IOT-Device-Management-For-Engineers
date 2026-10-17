namespace SmartX.Api.Streaming;

using SmartX.Api.Contracts;
using SmartX.Core.Collections;

/// <summary>
/// keeps the most recent processed packets in a ring buffer for the live command stream feed
/// </summary>
public class LiveFeed
{
    #region Fields

    private readonly RingBuffer<FeedEntryDto> Entries = new RingBuffer<FeedEntryDto>(200);
    private readonly object SyncRoot = new object();
    private long NextSequence;

    #endregion

    #region Constructors

    // initialises a new live feed
    public LiveFeed()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method stamps an entry with the next sequence number and stores it
    public void Add(FeedEntryDto entry)
    {

        lock (this.SyncRoot)
        {
            this.NextSequence++;
            entry.Sequence = this.NextSequence;
            this.Entries.Add(entry);
        }

    }

    //------------------------------
    // this method reads entries newer than a sequence number in processing order
    // returns up to take entries so the client only downloads what it has not seen
    public List<FeedEntryDto> GetAfter(long afterSequence, int take)
    {

        List<FeedEntryDto> result = new List<FeedEntryDto>();
        lock (this.SyncRoot)
        {
            // this loop relies on the ring buffer enumerating oldest to newest
            foreach (FeedEntryDto entry in this.Entries)
            {
                if (entry.Sequence > afterSequence)
                {
                    result.Add(entry);
                }
            }
        }

        // this if statement keeps the newest entries when more than take are waiting
        if (result.Count > take)
        {
            result = result.GetRange(result.Count - take, take);
        }

        return result;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
