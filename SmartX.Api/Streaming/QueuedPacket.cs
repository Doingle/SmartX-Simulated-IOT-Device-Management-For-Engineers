namespace SmartX.Api.Streaming;

using SmartX.Api.Contracts;

/// <summary>
/// wraps an accepted telemetry batch while it waits in an ingestion lane
/// </summary>
public class QueuedPacket
{
    #region Properties

    public TelemetryBatchDto Batch { get; set; } = new();
    public string MacAddress { get; set; } = string.Empty;
    public int Severity { get; set; }
    public long EnqueuedTimestamp { get; set; }

    #endregion

    #region Constructors

    // initialises a new queued packet instance
    public QueuedPacket()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\
