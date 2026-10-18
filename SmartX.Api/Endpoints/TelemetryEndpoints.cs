namespace SmartX.Api.Endpoints;

using System.Diagnostics;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Services;
using SmartX.Api.Streaming;
using SmartX.Core.Analysis;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Streaming;
using SmartX.Core.Telemetry;

/// <summary>
/// provides extension methods for mapping telemetry HTTP endpoints
/// </summary>
public static class TelemetryEndpoints
{
    #region Methods

    //------------------------------
    /// <summary>
    /// this method maps telemetry HTTP endpoint routes to the web application
    /// </summary>
    /// <param name="app">the endpoint route builder</param>
    /// <returns>the route builder for chaining</returns>
    public static IEndpointRouteBuilder MapTelemetryEndpoints(this IEndpointRouteBuilder app)
    {

        // POST /api/telemetry
        app.MapPost("/api/telemetry", (TelemetryBatchDto batch, DeviceRegistry registry, IngestionQueue<QueuedPacket> queue,
            StreamStatistics statistics, IOptions<IngestionOptions> options, IOptions<AnomalyThresholdOptions> thresholds) =>
        {
            // this if statement rejects payloads without any readings
            if (batch == null || batch.Batches == null || batch.Batches.Length == 0)
            {
                return Results.BadRequest(new { error = "invalid telemetry batch payload" });
            }

            // this if statement resolves the device by MAC address first and falls back to the sensor id index
            string macAddress = string.Empty;
            if (!string.IsNullOrWhiteSpace(batch.MacAddress))
            {
                macAddress = DeviceRegistry.NormaliseMac(batch.MacAddress);
            }
            else if (batch.SensorId == Guid.Empty || !registry.TryResolveMac(batch.SensorId, out macAddress))
            {
                return Results.BadRequest(new { error = "a MAC address or registered sensor id is required" });
            }

            // this lookup is the constant time dictionary hit on the MAC address
            bool found = registry.TryRead(
                macAddress,
                d => (d.SensorId, d.Category, d.ValueKind, d.Unit, d.LastValue, d.LocationNodeId),
                out (Guid SensorId, SensorCategory Category, TelemetryValueKind ValueKind, string Unit, double? LastValue, int LocationNodeId) device);

            if (!found)
            {
                return Results.NotFound(new { error = "unknown device" });
            }

            if (batch.ValueKind != device.ValueKind)
            {
                return Results.BadRequest(new { error = "value kind does not match the registered device" });
            }

            batch.SensorId = device.SensorId;
            batch.MacAddress = macAddress;

            bool relayHeldOff = device.Category == SensorCategory.PowerConsumption && registry.IsRelayHeldOff(device.LocationNodeId);
            int severity = PacketTriage.Classify(device.Category, device.Unit, device.LastValue, batch.Batches, batch.Priority, options.Value, thresholds.Value, relayHeldOff);
            QueuedPacket packet = new QueuedPacket
            {
                Batch = batch,
                MacAddress = macAddress,
                Severity = severity,
                EnqueuedTimestamp = Stopwatch.GetTimestamp()
            };

            // this if statement sends critical packets to the priority lane so they skip the standard backlog
            PacketPriority lane = severity > 0 ? PacketPriority.Critical : PacketPriority.Standard;
            if (lane == PacketPriority.Critical)
            {
                queue.EnqueueCritical(packet, severity);
            }
            else
            {
                queue.EnqueueStandard(packet);
            }

            statistics.RecordEnqueued(lane);

            return Results.Accepted(uri: null, value: new TelemetryAcceptedDto
            {
                Lane = lane.ToString(),
                Severity = severity,
                StandardQueueDepth = queue.StandardCount,
                CriticalQueueDepth = queue.CriticalCount
            });
        });

        app.MapGet("/api/telemetry/{sensorId:guid}/history", async (Guid sensorId, int? take, SmartXDbContext dbContext, CancellationToken ct) =>
        {
            int limit = take.HasValue ? Math.Min(Math.Max(1, take.Value), 2000) : 200;

            List<TelemetryRecordEntity> records = await dbContext.TelemetryRecords
                .AsNoTracking()
                .Where(r => r.SensorId == sensorId)
                .OrderByDescending(r => r.TimestampUtc)
                .Take(limit)
                .ToListAsync(ct);

            records.Reverse();

            List<TelemetryReadingDto> dtos = new List<TelemetryReadingDto>();
            for (int i = 0; i < records.Count; i++)
            {
                TelemetryRecordEntity r = records[i];
                dtos.Add(new TelemetryReadingDto
                {
                    Id = r.Id,
                    SensorId = r.SensorId,
                    TimestampUtc = r.TimestampUtc,
                    Value = r.Value,
                    ValueKind = r.ValueKind,
                    IsAnomaly = r.IsAnomaly,
                    AnomalyReason = r.AnomalyReason,
                    BatchId = r.BatchId,
                    SequenceIndex = r.SequenceIndex
                });
            }

            return Results.Ok(dtos);
        });

        // GET /api/telemetry/{sensorId}/timeline
        app.MapGet("/api/telemetry/{sensorId:guid}/timeline", (Guid sensorId, string? after, int? take, TimelineStore timelines) =>
        {
            int limit = take.HasValue ? Math.Min(Math.Max(1, take.Value), 500) : 200;

            // this if statement parses the optional start time as utc so clients can ask only for new points
            DateTime? afterUtc = null;
            if (!string.IsNullOrWhiteSpace(after))
            {
                if (!DateTime.TryParse(after, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed))
                {
                    return Results.BadRequest(new { error = "after must be an ISO 8601 timestamp" });
                }
                afterUtc = parsed;
            }

            if (!timelines.TryGet(sensorId, out SensorTimeline timeline))
            {
                return Results.NotFound(new { error = "no timeline for this sensor" });
            }

            List<KeyValuePair<DateTime, TimelinePoint>> points = timeline.GetAfter(afterUtc, limit);
            List<TimelinePointDto> dtos = new List<TimelinePointDto>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                dtos.Add(new TimelinePointDto
                {
                    TimestampUtc = DateTime.SpecifyKind(points[i].Key, DateTimeKind.Utc),
                    Value = points[i].Value.Value,
                    IsAnomaly = points[i].Value.IsAnomaly,
                    AnomalyReason = points[i].Value.AnomalyReason
                });
            }

            return Results.Ok(dtos);
        });

        return app;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
