namespace SmartX.Api.Streaming;

using System.Diagnostics;
using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.Contracts;
using SmartX.Api.Data.Entities;
using SmartX.Api.Realtime;
using SmartX.Api.Services;
using SmartX.Core.Analysis;
using SmartX.Core.Enums;
using SmartX.Core.Streaming;
using SmartX.Core.Telemetry;

/// <summary>
/// background service draining the ingestion lanes with critical packets always processing first
/// </summary>
public class IngestionWorker : BackgroundService
{
    #region Fields

    private readonly IngestionQueue<QueuedPacket> Queue;
    private readonly IServiceScopeFactory ScopeFactory;
    private readonly ISimulationClock Clock;
    private readonly AlertStateTracker Alerts;
    private readonly StreamStatistics Statistics;
    private readonly LiveFeed Feed;
    private readonly TimelineStore Timelines;
    private readonly TelemetryHistoryIndex History;
    private readonly InsightsEngine Insights;
    private readonly LiveNotifier Notifier;
    private readonly IngestionOptions Options;
    private readonly ILogger<IngestionWorker> Logger;

    #endregion

    #region Constructors

    // initialises a new instance of IngestionWorker
    public IngestionWorker(
        IngestionQueue<QueuedPacket> queue,
        IServiceScopeFactory scopeFactory,
        ISimulationClock clock,
        AlertStateTracker alerts,
        StreamStatistics statistics,
        LiveFeed feed,
        TimelineStore timelines,
        TelemetryHistoryIndex history,
        InsightsEngine insights,
        LiveNotifier notifier,
        IOptions<IngestionOptions> options,
        ILogger<IngestionWorker> logger)
    {
        this.Queue = queue;
        this.ScopeFactory = scopeFactory;
        this.Clock = clock;
        this.Alerts = alerts;
        this.Statistics = statistics;
        this.Feed = feed;
        this.Timelines = timelines;
        this.History = history;
        this.Insights = insights;
        this.Notifier = notifier;
        this.Options = options.Value;
        this.Logger = logger;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method waits for queued packets and processes them one at a time
    // returns a task representing background execution
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {

        // loop until cancellation gets requested
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await this.Queue.WaitForItemAsync(stoppingToken);

                // this if statement skips a wake up that found both lanes already empty
                if (!this.Queue.TryDequeue(out QueuedPacket packet, out PacketPriority lane))
                {
                    continue;
                }

                // this delay imitates the limited processing budget of a gateway device
                if (this.Options.SimulatedProcessingDelayMs > 0)
                {
                    await Task.Delay(this.Options.SimulatedProcessingDelayMs, stoppingToken);
                }

                await this.ProcessPacketAsync(packet, lane, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            // logs the exception but make sure loop still runs
            catch (Exception ex)
            {
                this.Logger.LogError(ex, "error occurred while processing a queued telemetry packet");
            }
        }

    }

    //------------------------------
    // this method persists one packet then updates the clock feed and anomaly alert state
    private async Task ProcessPacketAsync(QueuedPacket packet, PacketPriority lane, CancellationToken ct)
    {

        using IServiceScope scope = this.ScopeFactory.CreateScope();
        ITelemetryIngestionService ingestionService = scope.ServiceProvider.GetRequiredService<ITelemetryIngestionService>();

        IngestResult result = await ingestionService.IngestAsync(packet.Batch, ct);
        double waitMs = Stopwatch.GetElapsedTime(packet.EnqueuedTimestamp).TotalMilliseconds;
        this.Statistics.RecordProcessed(lane, waitMs, result.DisplayName);

        if (result.Count == 0)
        {
            return;
        }

        // this if statement only moves the simulation clock forward
        if (result.LastTimestampUtc > this.Clock.CurrentUtc)
        {
            this.Clock.Advance(result.LastTimestampUtc);
        }

        // this loop adds every persisted reading to both the sorted timeline and the avl history index
        SensorTimeline timeline = this.Timelines.GetOrCreate(result.SensorId);
        for (int i = 0; i < result.Records.Count; i++)
        {
            TelemetryRecordEntity record = result.Records[i];
            TimelinePoint point = new TimelinePoint(record.Value, record.IsAnomaly, record.AnomalyReason);
            timeline.Record(record.TimestampUtc, point);
            this.History.Record(result.SensorId, record.TimestampUtc, point);
        }

        this.Feed.Add(new FeedEntryDto
        {
            ProcessedUtc = DateTime.UtcNow,
            ReadingTimestampUtc = result.LastTimestampUtc,
            MacAddress = result.MacAddress,
            DisplayName = result.DisplayName,
            Value = result.LastValue,
            Unit = result.Unit,
            ReadingCount = result.Count,
            Lane = lane.ToString(),
            Severity = packet.Severity,
            WaitMs = Math.Round(waitMs, 2),
            IsAnomaly = result.LastIsAnomaly,
            AnomalyReason = result.LastAnomalyReason
        });

        await this.EvaluateAnomalyAlertAsync(result);

    }

    //------------------------------
    // this method raises or clears the anomaly alert for a device using the alert set
    private async Task EvaluateAnomalyAlertAsync(IngestResult result)
    {

        AlertKey key = new AlertKey(result.MacAddress, AlertKind.Anomaly);

        // this if statement ignores the reconnect marker because disconnects are tracked by their own alert kind
        bool isRealAnomaly = result.LastIsAnomaly && result.LastAnomalyReason != "sensor disconnected";

        if (isRealAnomaly)
        {
            // this if statement only logs when the set accepted a new alert
            if (this.Alerts.TryRaise(key, DateTime.UtcNow))
            {
                this.Logger.LogInformation("anomaly alert raised for {Device}: {Reason}", result.DisplayName, result.LastAnomalyReason);

                // this records the alert so the engine can learn what operators do after it
                await this.Insights.RecordAsync(new ActionObservation
                {
                    Token = ActionTokens.Alert(result.MacAddress, AlertKind.Anomaly),
                    Label = ActionTokens.AlertLabel(result.DisplayName, AlertKind.Anomaly),
                    Kind = ActionEventKind.Alert,
                    OccurredUtc = DateTime.UtcNow,
                    MacAddress = result.MacAddress
                }, CancellationToken.None);

                await this.Notifier.PublishAlertAsync(result.MacAddress, result.DisplayName, AlertKind.Anomaly, result.LastAnomalyReason, true);
            }
        }
        // this if statement clears the alert after three normal readings in a row so a flapping sensor does not toggle
        else if (result.ConsecutiveNormalReadings >= 3)
        {
            if (this.Alerts.TryClear(key))
            {
                this.Logger.LogInformation("anomaly alert cleared for {Device}", result.DisplayName);
                await this.Notifier.PublishAlertAsync(result.MacAddress, result.DisplayName, AlertKind.Anomaly, null, false);
            }
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\
