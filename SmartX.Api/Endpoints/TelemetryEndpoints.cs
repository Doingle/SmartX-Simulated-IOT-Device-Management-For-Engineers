namespace SmartX.Api.Endpoints;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Services;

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

        app.MapPost("/api/telemetry", async (TelemetryBatchDto batch, ITelemetryIngestionService ingestionService, CancellationToken ct) =>
        {
            if (batch == null || batch.SensorId == Guid.Empty)
            {
                return Results.BadRequest(new { error = "invalid telemetry batch payload" });
            }

            int count = await ingestionService.IngestAsync(batch, ct);
            return Results.Accepted(uri: null, value: new { countIngested = count });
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

        return app;

    }

    #endregion
}
