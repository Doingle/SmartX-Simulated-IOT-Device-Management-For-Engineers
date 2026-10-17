namespace SmartX.Api.Services;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Core.Devices;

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
                LastSeenUtc = sensor.LastSeenUtc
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

    #endregion
}
//------------------------------EOF------------------------------\\
