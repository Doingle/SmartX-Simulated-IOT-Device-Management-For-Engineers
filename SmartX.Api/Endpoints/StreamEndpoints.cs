namespace SmartX.Api.Endpoints;

using System.Text.RegularExpressions;
using SmartX.Api.Contracts;
using SmartX.Api.Services;
using SmartX.Api.Streaming;
using SmartX.Core.Analysis;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Streaming;

/// <summary>
/// provides extension methods for mapping real-time stream HTTP endpoints
/// </summary>
public static class StreamEndpoints
{
    #region Fields

    // this regex matches a MAC address format
    private static readonly Regex MacRegex = new Regex(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$", RegexOptions.Compiled);

    #endregion

    #region Methods

    //------------------------------
    // this method maps stream HTTP endpoint routes to the web application
    // returns the endpoint route builder
    public static IEndpointRouteBuilder MapStreamEndpoints(this IEndpointRouteBuilder app)
    {

        // GET /api/stream/devices
        app.MapGet("/api/stream/devices", (int? category, string? alert, string? q, DeviceRegistry registry, AlertStateTracker alerts, ISimulationClock clock) =>
        {
            DateTime cutoff = clock.CurrentUtc.AddSeconds(-3 * clock.IntervalSeconds);
            string query = (q ?? string.Empty).Trim();
            List<DeviceStreamDto> devices;

            // this if statement takes the constant time dictionary path when the search text is a full MAC address
            if (MacRegex.IsMatch(query))
            {
                devices = new List<DeviceStreamDto>();
                if (registry.TryRead(query, d => ToStreamDto(d, cutoff, alerts), out DeviceStreamDto single))
                {
                    devices.Add(single);
                }
            }
            else
            {
                devices = registry.ReadAll(d => ToStreamDto(d, cutoff, alerts));
            }

            // this if statement validates and applies the category filter
            if (category.HasValue)
            {
                if (!Enum.IsDefined(typeof(SensorCategory), category.Value))
                {
                    return Results.BadRequest(new { error = "unknown category" });
                }

                SensorCategory targetCategory = (SensorCategory)category.Value;
                devices = devices.FindAll(d => d.Category == targetCategory);
            }

            // this if statement validates and applies the alert state filter
            string alertFilter = (alert ?? "all").Trim();
            if (string.Equals(alertFilter, "all", StringComparison.OrdinalIgnoreCase))
            {
                // no filter
            }
            else if (string.Equals(alertFilter, "any", StringComparison.OrdinalIgnoreCase))
            {
                devices = devices.FindAll(d => d.HasDisconnectAlert || d.HasAnomalyAlert);
            }
            else if (string.Equals(alertFilter, "disconnected", StringComparison.OrdinalIgnoreCase))
            {
                devices = devices.FindAll(d => d.HasDisconnectAlert);
            }
            else if (string.Equals(alertFilter, "anomaly", StringComparison.OrdinalIgnoreCase))
            {
                devices = devices.FindAll(d => d.HasAnomalyAlert);
            }
            else if (string.Equals(alertFilter, "healthy", StringComparison.OrdinalIgnoreCase))
            {
                devices = devices.FindAll(d => !d.HasDisconnectAlert && !d.HasAnomalyAlert);
            }
            else
            {
                return Results.BadRequest(new { error = "alert filter must be all any disconnected anomaly or healthy" });
            }

            // this if statement filters devices by display name, MAC address or location path
            if (!string.IsNullOrEmpty(query) && !MacRegex.IsMatch(query))
            {
                devices = devices.FindAll(d =>
                    d.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    d.MacAddress.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    d.LocationPath.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            devices.Sort((left, right) => string.Compare(left.DisplayName, right.DisplayName, StringComparison.OrdinalIgnoreCase));

            return Results.Ok(devices);
        });

        // GET /api/stream/status
        app.MapGet("/api/stream/status", (StreamStatistics statistics, DeviceRegistry registry, IngestionQueue<QueuedPacket> queue, AlertStateTracker alerts, ISimulationClock clock) =>
        {
            StreamStatusDto dto = statistics.ToStatusDto();
            dto.StandardQueueDepth = queue.StandardCount;
            dto.CriticalQueueDepth = queue.CriticalCount;
            dto.ActiveAlertCount = alerts.ActiveCount;
            dto.SuppressedDuplicateAlerts = alerts.SuppressedDuplicateCount;
            dto.RegisteredDevices = registry.Count;
            dto.SimulatedUtc = DateTime.SpecifyKind(clock.CurrentUtc, DateTimeKind.Utc);

            return Results.Ok(dto);
        });

        // GET /api/stream/feed
        app.MapGet("/api/stream/feed", (long? after, int? take, LiveFeed feed) =>
        {
            long afterSequence = after ?? 0;
            int limit = take.HasValue ? Math.Clamp(take.Value, 1, 200) : 50;

            List<FeedEntryDto> entries = feed.GetAfter(afterSequence, limit);
            return Results.Ok(entries);
        });

        // GET /api/alerts/active
        app.MapGet("/api/alerts/active", (AlertStateTracker alerts, DeviceRegistry registry) =>
        {
            List<KeyValuePair<AlertKey, DateTime>> snapshot = alerts.Snapshot();
            List<AlertDto> result = new List<AlertDto>();

            // this loop projects snapshot alerts into DTOs looking up display names from the registry
            for (int i = 0; i < snapshot.Count; i++)
            {
                KeyValuePair<AlertKey, DateTime> pair = snapshot[i];
                string displayName;
                if (!registry.TryRead(pair.Key.MacAddress, d => d.DisplayName, out displayName) || string.IsNullOrEmpty(displayName))
                {
                    displayName = pair.Key.MacAddress;
                }

                result.Add(new AlertDto
                {
                    MacAddress = pair.Key.MacAddress,
                    DisplayName = displayName,
                    Kind = pair.Key.Kind.ToString(),
                    RaisedUtc = pair.Value
                });
            }

            result.Sort((left, right) => right.RaisedUtc.CompareTo(left.RaisedUtc));
            return Results.Ok(result);
        });

        // GET /api/simulation/clock
        app.MapGet("/api/simulation/clock", (ISimulationClock clock) =>
        {
            return Results.Ok(new SimulationClockDto
            {
                CurrentUtc = DateTime.SpecifyKind(clock.CurrentUtc, DateTimeKind.Utc),
                IntervalSeconds = clock.IntervalSeconds
            });
        });

        return app;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method maps live device state to a stream dto using the alert set for constant time alert checks
    // this runs inside the registry lock and takes the tracker lock; nothing takes them in the opposite order, so there is no deadlock
    // returns the populated DeviceStreamDto
    private static DeviceStreamDto ToStreamDto(DeviceState d, DateTime cutoff, AlertStateTracker alerts)
    {

        return new DeviceStreamDto
        {
            SensorId = d.SensorId,
            MacAddress = d.MacAddress,
            DisplayName = d.DisplayName,
            Category = d.Category,
            ValueKind = d.ValueKind,
            Unit = d.Unit,
            LocationNodeId = d.LocationNodeId,
            LocationPath = d.LocationPath,
            LastSeenUtc = d.LastSeenUtc,
            LastValue = d.LastValue,
            IsConnected = d.LastSeenUtc.HasValue && d.LastSeenUtc.Value >= cutoff,
            HasDisconnectAlert = alerts.IsActive(new AlertKey(d.MacAddress, AlertKind.Disconnected)),
            HasAnomalyAlert = alerts.IsActive(new AlertKey(d.MacAddress, AlertKind.Anomaly)),
            LastAnomalyReason = d.LastAnomalyReason,
            OverrideState = d.OverrideState,
            IsActuator = d.IsActuator
        };

    }

    #endregion
}
//------------------------------EOF------------------------------\\
