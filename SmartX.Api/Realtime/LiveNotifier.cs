namespace SmartX.Api.Realtime;

using System.Text;
using Microsoft.AspNetCore.SignalR;
using SmartX.Api.Contracts;
using SmartX.Api.Services;
using SmartX.Api.Topology;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Mesh;

/// <summary>
/// publishes real time alerts, commands, suggestions and topology updates over signalr
/// </summary>
public class LiveNotifier
{
    #region Fields

    private readonly IHubContext<LiveHub> Hub;
    private readonly InsightsEngine Insights;
    private readonly TopologyService Topology;
    private readonly DeviceRegistry Registry;
    private readonly ILogger<LiveNotifier> Logger;
    private readonly SemaphoreSlim RecheckSignal = new SemaphoreSlim(0, 1);
    private readonly SemaphoreSlim RecheckGate = new SemaphoreSlim(1, 1);
    private string? LastSuggestionSignature;
    private int LastTopologyVersion;

    #endregion

    #region Constructors

    // initialises a new instance of LiveNotifier
    public LiveNotifier(
        IHubContext<LiveHub> hub,
        InsightsEngine insights,
        TopologyService topology,
        DeviceRegistry registry,
        ILogger<LiveNotifier> logger)
    {
        this.Hub = hub;
        this.Insights = insights;
        this.Topology = topology;
        this.Registry = registry;
        this.Logger = logger;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method pushes an alert change to every client the moment the alert set accepts it
    // returns a task that completes once the message is handed to signalr
    public async Task PublishAlertAsync(string macAddress, string displayName, AlertKind kind, string? reason, bool isRaised)
    {

        try
        {
            LiveAlertDto dto = new LiveAlertDto
            {
                MacAddress = macAddress,
                DisplayName = displayName,
                Kind = kind.ToString(),
                Reason = reason,
                IsRaised = isRaised,
                OccurredUtc = DateTime.UtcNow
            };
            await this.Hub.Clients.All.SendAsync(LiveEvents.AlertChanged, dto);
        }
        // this catch keeps ingestion running even when a push fails, clients still poll as a fallback
        catch (Exception ex)
        {
            this.Logger.LogWarning(ex, "alert push failed for {Device}", displayName);
        }

        this.RequestRecheck();

    }

    //------------------------------
    // this method pushes a command or undo event to every connected client
    // returns a task that completes once the message is handed to signalr
    public async Task PublishCommandAsync(string label, bool undone)
    {

        try
        {
            CommandsChangedDto dto = new CommandsChangedDto
            {
                Label = label,
                Undone = undone,
                OccurredUtc = DateTime.UtcNow
            };
            await this.Hub.Clients.All.SendAsync(LiveEvents.CommandsChanged, dto);
        }
        // this catch prevents command endpoints from failing if a push fails
        catch (Exception ex)
        {
            this.Logger.LogWarning(ex, "command push failed for {Label}", label);
        }

        this.RequestRecheck();

    }

    //------------------------------
    // this method signals the background recheck loop to wake up immediately
    public void RequestRecheck()
    {

        // one pending signal is enough however many alerts arrive at once
        if (this.RecheckSignal.CurrentCount == 0)
        {
            this.RecheckSignal.Release();
        }

    }

    //------------------------------
    // this method waits until a recheck is requested or the safety-net timeout expires
    // returns a task that completes when woken or timed out
    public async Task WaitForRecheckAsync(TimeSpan timeout, CancellationToken ct)
    {

        await this.RecheckSignal.WaitAsync(timeout, ct);

    }

    //------------------------------
    // this method checks whether suggestions or mesh topology changed and pushes deltas to clients
    // returns a task that completes once the recheck finishes
    public async Task RecheckAsync(CancellationToken ct)
    {

        await this.RecheckGate.WaitAsync(ct);
        try
        {
            InsightsResponseDto insights = this.Insights.BuildInsights();
            string signature = this.BuildSuggestionSignature(insights);

            // the first run only records the starting signature so startup does not push a false change
            if (this.LastSuggestionSignature != null && !string.Equals(signature, this.LastSuggestionSignature, StringComparison.Ordinal))
            {
                await this.Hub.Clients.All.SendAsync(LiveEvents.SuggestionsChanged, insights, ct);
            }
            this.LastSuggestionSignature = signature;

            TopologySnapshot snapshot = this.Topology.GetSnapshot();
            // the first run only records the starting version so startup does not push a false topology change
            if (this.LastTopologyVersion != 0 && snapshot.Version != this.LastTopologyVersion)
            {
                TopologyChangedDto change = this.BuildTopologyChanged(snapshot);
                await this.Hub.Clients.All.SendAsync(LiveEvents.TopologyChanged, change, ct);
            }
            this.LastTopologyVersion = snapshot.Version;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            this.Logger.LogWarning(ex, "live recheck failed");
        }
        finally
        {
            this.RecheckGate.Release();
        }

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method builds a deterministic signature of all suggested actions and insights
    private string BuildSuggestionSignature(InsightsResponseDto insights)
    {

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < insights.SuggestedActions.Count; i++)
        {
            SuggestionDto s = insights.SuggestedActions[i];
            sb.Append(s.Kind).Append('|').Append(s.Title).Append('|').Append(s.Confidence.ToString("F4")).Append(';');
        }
        sb.Append('#');
        for (int i = 0; i < insights.AutomatedInsights.Count; i++)
        {
            InsightDto ins = insights.AutomatedInsights[i];
            sb.Append(ins.Severity).Append('|').Append(ins.Title).Append('|').Append(ins.Detail).Append(';');
        }
        return sb.ToString();

    }

    //------------------------------
    // this helper method builds the topology change payload with up to five down and isolated device names
    private TopologyChangedDto BuildTopologyChanged(TopologySnapshot snapshot)
    {

        Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (MeshVertex vertex in snapshot.FullGraph.Vertices)
        {
            names[vertex.Id] = vertex.DisplayName;
        }

        List<string> downNames = this.TakeNames(snapshot.DownIds, names, 5);
        List<string> isolatedNames = this.TakeNames(snapshot.IsolatedIds, names, 5);

        return new TopologyChangedDto
        {
            Version = snapshot.Version,
            DownCount = snapshot.DownIds.Count,
            IsolatedCount = snapshot.IsolatedIds.Count,
            DownNames = downNames,
            IsolatedNames = isolatedNames
        };

    }

    //------------------------------
    // this helper method resolves up to limit display names from a set of vertex ids
    private List<string> TakeNames(HashSet<string> ids, Dictionary<string, string> names, int limit)
    {

        List<string> result = new List<string>();
        foreach (string id in ids)
        {
            if (result.Count >= limit)
            {
                break;
            }
            result.Add(names.TryGetValue(id, out string? name) ? name : id);
        }
        return result;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
