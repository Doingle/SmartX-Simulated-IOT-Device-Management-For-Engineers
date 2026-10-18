namespace SmartX.Api.Services;

using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Core.Analysis;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Telemetry;

/// <summary>
/// coordinates observation learning, action suggestions, and automated system insights
/// </summary>
public class InsightsEngine
{
    #region Fields

    private static readonly Regex MacRegex = new Regex(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$", RegexOptions.Compiled);

    private readonly IServiceScopeFactory ScopeFactory;
    private readonly DeviceRegistry Registry;
    private readonly AlertStateTracker Alerts;
    private readonly ISimulationClock Clock;
    private readonly ILogger<InsightsEngine> Logger;
    private readonly PatternAnalyser Analyser = new PatternAnalyser(TimeSpan.FromMinutes(10));
    private readonly Queue<ActionObservation> RecentUserActions = new Queue<ActionObservation>();
    private readonly object SyncRoot = new object();

    #endregion

    #region Constructors

    // initialises a new insights engine instance with runtime dependencies
    public InsightsEngine(
        IServiceScopeFactory scopeFactory,
        DeviceRegistry registry,
        AlertStateTracker alerts,
        ISimulationClock clock,
        ILogger<InsightsEngine> logger)
    {
        this.ScopeFactory = scopeFactory;
        this.Registry = registry;
        this.Alerts = alerts;
        this.Clock = clock;
        this.Logger = logger;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method replays stored observations into memory without writing them again
    public void Replay(IReadOnlyList<ActionObservation> observations)
    {

        for (int i = 0; i < observations.Count; i++)
        {
            ActionObservation obs = observations[i];
            this.Analyser.Observe(obs);
            if (obs.IsUserAction)
            {
                this.TrackUserAction(obs);
            }
        }

    }

    //------------------------------
    // this method stores an observation and learns from it, never throwing into the caller
    public async Task RecordAsync(ActionObservation observation, CancellationToken ct = default)
    {

        try
        {
            using IServiceScope scope = this.ScopeFactory.CreateScope();
            SmartXDbContext dbContext = scope.ServiceProvider.GetRequiredService<SmartXDbContext>();

            ActionEventEntity entity = new ActionEventEntity
            {
                OccurredUtc = observation.OccurredUtc,
                Kind = observation.Kind,
                Token = observation.Token,
                Label = observation.Label,
                MacAddress = observation.MacAddress
            };

            dbContext.ActionEvents.Add(entity);
            await dbContext.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            this.Logger.LogError(ex, "failed to persist action observation {Token}", observation.Token);
        }

        this.Analyser.Observe(observation);
        this.TrackUserAction(observation);

    }

    //------------------------------
    // this method turns free text into a device search when exactly one device matches
    // returns the observation to record or null when the query is too short
    public ActionObservation? ResolveSearch(string query)
    {

        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        string trimmed = query.Trim();
        if (trimmed.Length < 2)
        {
            return null;
        }

        // this if statement checks if the query is a full MAC address registered in memory
        if (MacRegex.IsMatch(trimmed))
        {
            string normalisedMac = DeviceRegistry.NormaliseMac(trimmed);
            if (this.Registry.ContainsMac(normalisedMac) &&
                this.Registry.TryRead(normalisedMac, d => d.DisplayName, out string? dName) &&
                dName != null)
            {
                return new ActionObservation
                {
                    Token = ActionTokens.SearchDevice(normalisedMac),
                    Label = $"Searched for {dName}",
                    Kind = ActionEventKind.Search,
                    OccurredUtc = DateTime.UtcNow,
                    MacAddress = normalisedMac
                };
            }
        }

        List<(string MacAddress, string DisplayName, string LocationPath)> allDevices =
            this.Registry.ReadAll(d => (d.MacAddress, d.DisplayName, d.LocationPath));

        List<(string MacAddress, string DisplayName)> matches = new List<(string MacAddress, string DisplayName)>();
        for (int i = 0; i < allDevices.Count; i++)
        {
            if (allDevices[i].DisplayName.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                allDevices[i].MacAddress.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                allDevices[i].LocationPath.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add((allDevices[i].MacAddress, allDevices[i].DisplayName));
            }
        }

        // this if statement treats exactly one matching device as a device search
        if (matches.Count == 1)
        {
            return new ActionObservation
            {
                Token = ActionTokens.SearchDevice(matches[0].MacAddress),
                Label = $"Searched for {matches[0].DisplayName}",
                Kind = ActionEventKind.Search,
                OccurredUtc = DateTime.UtcNow,
                MacAddress = matches[0].MacAddress
            };
        }

        return new ActionObservation
        {
            Token = ActionTokens.SearchText(trimmed),
            Label = $"Searched for \"{trimmed}\"",
            Kind = ActionEventKind.Search,
            OccurredUtc = DateTime.UtcNow,
            MacAddress = null
        };

    }

    //------------------------------
    // this method builds the suggested actions and automated insights for the dashboard
    // returns the insights response
    public InsightsResponseDto BuildInsights()
    {

        DateTime nowUtc = DateTime.UtcNow;
        List<KeyValuePair<string, double>> contexts = new List<KeyValuePair<string, double>>();
        HashSet<string> excluded = new HashSet<string>();

        // this loop turns every active alert into a full weight context
        List<KeyValuePair<AlertKey, DateTime>> activeAlerts = this.Alerts.Snapshot();
        for (int i = 0; i < activeAlerts.Count; i++)
        {
            contexts.Add(new KeyValuePair<string, double>(ActionTokens.Alert(activeAlerts[i].Key.MacAddress, activeAlerts[i].Key.Kind), 1.0));
        }

        // this lock reads the operator's own recent actions as lighter contexts and hides what they just did
        lock (this.SyncRoot)
        {
            DateTime cutoff = nowUtc.AddMinutes(-10);
            while (this.RecentUserActions.Count > 0 && this.RecentUserActions.Peek().OccurredUtc < cutoff)
            {
                this.RecentUserActions.Dequeue();
            }

            foreach (ActionObservation action in this.RecentUserActions)
            {
                contexts.Add(new KeyValuePair<string, double>(action.Token, 0.6));
                if (nowUtc - action.OccurredUtc <= TimeSpan.FromMinutes(3))
                {
                    excluded.Add(action.Token);
                }
            }
        }

        // this loop hides commands that would set a device to the state it already holds
        List<(string MacAddress, double? OverrideState, bool IsActuator)> actuators =
            this.Registry.ReadAll(d => (d.MacAddress, d.OverrideState, d.IsActuator));
        for (int i = 0; i < actuators.Count; i++)
        {
            if (actuators[i].IsActuator)
            {
                excluded.Add(ActionTokens.Command(actuators[i].MacAddress, actuators[i].OverrideState));
            }
        }

        List<PatternSuggestion> ranked = this.Analyser.Suggest(contexts, excluded, 5, 2);

        List<SuggestionDto> suggestions = new List<SuggestionDto>();
        for (int i = 0; i < ranked.Count; i++)
        {
            PatternSuggestion suggestion = ranked[i];
            string reason = $"Operators did this {suggestion.SupportCount} of {suggestion.ContextOccurrences} times after {suggestion.BasedOnLabel}";
            double confidence = Math.Round(suggestion.Confidence, 2);

            if (ActionTokens.TryParseCommand(suggestion.Token, out string cmdMac, out double? proposedState))
            {
                if (!this.Registry.ContainsMac(cmdMac))
                {
                    continue;
                }

                suggestions.Add(new SuggestionDto
                {
                    Kind = "Command",
                    Title = suggestion.Label,
                    Reason = reason,
                    Confidence = confidence,
                    MacAddress = cmdMac,
                    ProposedState = proposedState
                });
            }
            else if (ActionTokens.TryParseSearchDevice(suggestion.Token, out string searchMac))
            {
                if (!this.Registry.TryRead(searchMac, d => d.DisplayName, out string? displayName) || displayName == null)
                {
                    continue;
                }

                suggestions.Add(new SuggestionDto
                {
                    Kind = "Inspect",
                    Title = $"Check {displayName}",
                    Reason = reason,
                    Confidence = confidence,
                    MacAddress = searchMac
                });
            }
            else if (ActionTokens.TryParseSearchText(suggestion.Token, out string searchQuery))
            {
                suggestions.Add(new SuggestionDto
                {
                    Kind = "Search",
                    Title = $"Search for \"{searchQuery}\"",
                    Reason = reason,
                    Confidence = confidence,
                    Query = searchQuery
                });
            }
        }

        // this sort orders suggestions by confidence descending and breaks ties with Command before Inspect before Search
        suggestions.Sort((a, b) =>
        {
            int confComparison = b.Confidence.CompareTo(a.Confidence);
            if (confComparison != 0)
            {
                return confComparison;
            }

            return KindRank(a.Kind).CompareTo(KindRank(b.Kind));
        });

        List<(string MacAddress, string DisplayName, DateTime? LastSeenUtc, string? LastAnomalyReason, bool[] Flags)> devices =
            this.Registry.ReadAll(d => (d.MacAddress, d.DisplayName, d.LastSeenUtc, d.LastAnomalyReason, d.RecentAnomalyFlags.ToArray()));

        List<InsightDto> insights = new List<InsightDto>();
        for (int i = 0; i < devices.Count; i++)
        {
            var dev = devices[i];
            AlertKey discKey = new AlertKey(dev.MacAddress, AlertKind.Disconnected);
            AlertKey anomKey = new AlertKey(dev.MacAddress, AlertKind.Anomaly);

            bool hasActiveAlert = false;
            if (this.Alerts.IsActive(discKey))
            {
                hasActiveAlert = true;
                int minutes = 0;
                if (dev.LastSeenUtc.HasValue && this.Clock.CurrentUtc > dev.LastSeenUtc.Value)
                {
                    minutes = (int)(this.Clock.CurrentUtc - dev.LastSeenUtc.Value).TotalMinutes;
                }

                insights.Add(new InsightDto
                {
                    Severity = "High",
                    Title = $"{dev.DisplayName} is offline",
                    Detail = $"No reading for {minutes} simulated minutes",
                    MacAddress = dev.MacAddress
                });
            }

            if (this.Alerts.IsActive(anomKey))
            {
                hasActiveAlert = true;
                string detail = !string.IsNullOrWhiteSpace(dev.LastAnomalyReason)
                    ? dev.LastAnomalyReason
                    : "latest reading out of range";

                insights.Add(new InsightDto
                {
                    Severity = "High",
                    Title = $"{dev.DisplayName} is out of range",
                    Detail = detail,
                    MacAddress = dev.MacAddress
                });
            }

            if (!hasActiveAlert && dev.Flags.Length >= 5)
            {
                int anomalyCount = 0;
                for (int f = 0; f < dev.Flags.Length; f++)
                {
                    if (dev.Flags[f])
                    {
                        anomalyCount++;
                    }
                }

                if ((double)anomalyCount / dev.Flags.Length >= 0.3)
                {
                    insights.Add(new InsightDto
                    {
                        Severity = "Medium",
                        Title = $"{dev.DisplayName} is unstable",
                        Detail = $"{anomalyCount} of the last {dev.Flags.Length} readings were out of range",
                        MacAddress = dev.MacAddress
                    });
                }
            }
        }

        // this sort orders insights High severity first then alphabetically by title
        insights.Sort((a, b) =>
        {
            int severityComparison = SeverityRank(a.Severity).CompareTo(SeverityRank(b.Severity));
            if (severityComparison != 0)
            {
                return severityComparison;
            }

            return string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase);
        });

        return new InsightsResponseDto
        {
            GeneratedUtc = nowUtc,
            SuggestedActions = suggestions,
            AutomatedInsights = insights
        };

    }

    //------------------------------
    // this method lists the strongest learned patterns
    // returns pattern dtos ranked by count
    public List<PatternDto> GetTopPatterns(int take)
    {

        List<PatternSuggestion> suggestions = this.Analyser.GetTopPatterns(take);
        List<PatternDto> dtos = new List<PatternDto>(suggestions.Count);

        for (int i = 0; i < suggestions.Count; i++)
        {
            PatternSuggestion s = suggestions[i];
            dtos.Add(new PatternDto
            {
                From = s.BasedOnLabel,
                To = s.Label,
                Count = s.SupportCount,
                Confidence = Math.Round(s.Confidence, 2)
            });
        }

        return dtos;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method maintains the sliding window of user actions under the lock
    private void TrackUserAction(ActionObservation observation)
    {

        if (!observation.IsUserAction)
        {
            return;
        }

        lock (this.SyncRoot)
        {
            this.RecentUserActions.Enqueue(observation);
            DateTime cutoff = observation.OccurredUtc.AddMinutes(-10);
            while (this.RecentUserActions.Count > 0 && this.RecentUserActions.Peek().OccurredUtc < cutoff)
            {
                this.RecentUserActions.Dequeue();
            }
        }

    }

    //------------------------------
    // this helper method returns a numeric rank for suggestion kinds to break confidence ties
    private static int KindRank(string kind)
    {

        if (string.Equals(kind, "Command", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (string.Equals(kind, "Inspect", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (string.Equals(kind, "Search", StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        return 3;

    }

    //------------------------------
    // this helper method returns a numeric rank for insight severities
    private static int SeverityRank(string severity)
    {

        if (string.Equals(severity, "High", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (string.Equals(severity, "Medium", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        return 2;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
