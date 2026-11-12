namespace SmartX.Api.Services;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Streaming;
using SmartX.Core.Analysis;
using SmartX.Core.Commands;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Telemetry;

/// <summary>
/// loads initial state from the database into memory registries on application startup
/// </summary>
public static class StartupStateLoader
{
    #region Methods

    //------------------------------
    // this method fills the device registry from the database including each device's recent history
    // returns the number of devices registered
    public static async Task<int> LoadRegistryAsync(
        SmartXDbContext dbContext,
        ILocationTreeService treeService,
        DeviceRegistry registry,
        CancellationToken ct = default)
    {

        List<SensorEntity> sensors = await dbContext.Sensors
            .AsNoTracking()
            .ToListAsync(ct);

        // this loop registers each sensor from the database into memory with its recent history
        for (int i = 0; i < sensors.Count; i++)
        {
            SensorEntity sensor = sensors[i];
            string path = await treeService.GetLocationPathAsync(sensor.LocationNodeId, ct);

            List<TelemetryRecordEntity> records = await dbContext.TelemetryRecords
                .AsNoTracking()
                .Where(r => r.SensorId == sensor.Id)
                .OrderByDescending(r => r.TimestampUtc)
                .Take(20)
                .ToListAsync(ct);

            records.Reverse();

            DeviceState state = new DeviceState
            {
                SensorId = sensor.Id,
                MacAddress = sensor.MacAddress,
                DisplayName = sensor.DisplayName,
                Category = sensor.Category,
                ValueKind = sensor.ValueKind,
                Unit = sensor.Unit,
                LocationNodeId = sensor.LocationNodeId,
                LocationPath = path,
                LastSeenUtc = sensor.LastSeenUtc,
                OverrideState = sensor.OverrideState
            };

            int consecutiveNormal = 0;
            // this loop populates the recent readings ring buffers and computes consecutive normal readings
            for (int j = 0; j < records.Count; j++)
            {
                TelemetryRecordEntity record = records[j];
                state.RecentValues.Add(record.Value);
                state.RecentAnomalyFlags.Add(record.IsAnomaly);
                consecutiveNormal = record.IsAnomaly ? 0 : consecutiveNormal + 1;
            }

            state.ConsecutiveNormalReadings = consecutiveNormal;

            // this if statement copies the most recent reading values onto the device state
            if (records.Count > 0)
            {
                TelemetryRecordEntity last = records[records.Count - 1];
                state.LastValue = last.Value;
                state.LastIsAnomaly = last.IsAnomaly;
                state.LastAnomalyReason = last.AnomalyReason;
            }

            registry.Register(state);
        }

        return sensors.Count;

    }

    //------------------------------
    // this method fills every sensor timeline with its latest 500 stored readings
    // returns the number of points loaded
    public static async Task<int> LoadTimelinesAsync(
        SmartXDbContext dbContext,
        TimelineStore timelines,
        CancellationToken ct = default)
    {

        List<Guid> sensorIds = await dbContext.Sensors
            .AsNoTracking()
            .Select(s => s.Id)
            .ToListAsync(ct);

        int totalLoaded = 0;

        // this loop loads recent readings for each sensor into its in memory timeline
        for (int i = 0; i < sensorIds.Count; i++)
        {
            Guid sensorId = sensorIds[i];
            List<TelemetryRecordEntity> records = await dbContext.TelemetryRecords
                .AsNoTracking()
                .Where(r => r.SensorId == sensorId)
                .OrderByDescending(r => r.TimestampUtc)
                .Take(500)
                .ToListAsync(ct);

            SensorTimeline timeline = timelines.GetOrCreate(sensorId);
            for (int j = 0; j < records.Count; j++)
            {
                TelemetryRecordEntity record = records[j];
                timeline.Record(record.TimestampUtc, new TimelinePoint(record.Value, record.IsAnomaly, record.AnomalyReason));
            }

            totalLoaded += records.Count;
        }

        return totalLoaded;

    }

    //------------------------------
    // this method fills the avl history index with every stored reading per sensor oldest first
    // returns the total number of readings loaded
    public static async Task<int> LoadHistoryAsync(
        SmartXDbContext dbContext,
        TelemetryHistoryIndex history,
        CancellationToken ct = default)
    {

        List<Guid> sensorIds = await dbContext.Sensors
            .AsNoTracking()
            .Select(s => s.Id)
            .ToListAsync(ct);

        int totalLoaded = 0;

        // readings are loaded oldest first, which is the worst case for an unbalanced tree and the reason the index is an AVL tree
        for (int i = 0; i < sensorIds.Count; i++)
        {
            Guid sensorId = sensorIds[i];
            var rows = await dbContext.TelemetryRecords
                .AsNoTracking()
                .Where(r => r.SensorId == sensorId)
                .OrderBy(r => r.TimestampUtc)
                .Select(r => new { r.TimestampUtc, r.Value, r.IsAnomaly, r.AnomalyReason })
                .ToListAsync(ct);

            List<KeyValuePair<DateTime, TimelinePoint>> readings = new List<KeyValuePair<DateTime, TimelinePoint>>(rows.Count);
            for (int j = 0; j < rows.Count; j++)
            {
                readings.Add(new KeyValuePair<DateTime, TimelinePoint>(
                    rows[j].TimestampUtc,
                    new TimelinePoint(rows[j].Value, rows[j].IsAnomaly, rows[j].AnomalyReason)));
            }

            totalLoaded += history.RecordMany(sensorId, readings);
        }

        return totalLoaded;

    }

    //------------------------------
    // this method rebuilds the undo stack from commands that have not been undone, oldest first so the newest ends on top
    // returns the number of commands restored
    public static async Task<int> RestoreCommandHistoryAsync(
        SmartXDbContext dbContext,
        CommandHistory history,
        CancellationToken ct = default)
    {

        List<CommandEntity> commands = await dbContext.Commands
            .AsNoTracking()
            .Include(c => c.Changes)
            .Where(c => !c.IsUndone)
            .OrderBy(c => c.Id)
            .ToListAsync(ct);

        // this loop pushes stored active commands in chronological order so the newest ends on top of the stack
        for (int i = 0; i < commands.Count; i++)
        {
            history.Push(CommandService.ToEntry(commands[i]));
        }

        return commands.Count;

    }

    //------------------------------
    // this method replays the stored action log into the insights engine oldest first
    // returns the number of observations replayed
    public static async Task<int> LoadActionHistoryAsync(
        SmartXDbContext dbContext,
        InsightsEngine engine,
        CancellationToken ct = default)
    {

        List<ActionEventEntity> entities = await dbContext.ActionEvents
            .AsNoTracking()
            .OrderByDescending(e => e.OccurredUtc)
            .ThenByDescending(e => e.Id)
            .Take(5000)
            .ToListAsync(ct);

        entities.Reverse();

        List<ActionObservation> observations = new List<ActionObservation>(entities.Count);
        // this loop maps database entities to memory observations
        for (int i = 0; i < entities.Count; i++)
        {
            ActionEventEntity e = entities[i];
            observations.Add(new ActionObservation
            {
                Token = e.Token,
                Label = e.Label,
                Kind = e.Kind,
                OccurredUtc = e.OccurredUtc,
                MacAddress = e.MacAddress
            });
        }

        engine.Replay(observations);
        return observations.Count;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

