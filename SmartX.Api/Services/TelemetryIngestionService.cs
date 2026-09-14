namespace SmartX.Api.Services;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Core.Analysis;
using SmartX.Core.Collections;
using SmartX.Core.Telemetry;

/// <summary>
/// handles telemetry batch staging validation generic packet transformation and db persistence
/// </summary>
public class TelemetryIngestionService : ITelemetryIngestionService
{
    #region Fields

    private readonly SmartXDbContext DbContext;
    private readonly ILogger<TelemetryIngestionService> Logger;
    private readonly AnomalyThresholdOptions ThresholdOptions;

    #endregion

    #region Constructors

    // initialises a new instance of TelemetryIngestionService
    public TelemetryIngestionService(
        SmartXDbContext dbContext,
        ILogger<TelemetryIngestionService> logger)
    {
        this.DbContext = dbContext;
        this.Logger = logger;
        this.ThresholdOptions = new AnomalyThresholdOptions();
    }

    #endregion

    #region Methods

    //------------------------------
    // this method ingests a telemetry batch payload and persists processed records
    // returns the count of telemetry records
    public async Task<int> IngestAsync(TelemetryBatchDto batch, CancellationToken ct = default)
    {

        SensorEntity? sensor = await this.DbContext.Sensors
            .FirstOrDefaultAsync(s => s.Id == batch.SensorId, ct);

        // if the sensor isn't found, log a warning
        if (sensor == null)
        {
            this.Logger.LogWarning("telemetry input rejected for sensor that has the unknown id: {SensorId}", batch.SensorId);
            return 0;
        }

        // this guid groups all the records inside the batch
        Guid batchId = Guid.NewGuid();
        TelemetryBatchBuffer<double> buffer = new TelemetryBatchBuffer<double>(flushThreshold: 20);

        // this list will hold all the values that need to be persisted to the database
        List<double> allValuesToPersist = new List<double>();
        // this loop iterates through each telemetry batch
        if (batch.Batches != null)
        {
            for (int i = 0; i < batch.Batches.Length; i++)
            {
                double[] innerBatch = batch.Batches[i];
                if (innerBatch != null && innerBatch.Length > 0)
                {
                    buffer.AddBatch(innerBatch);
                    if (buffer.ShouldFlush())
                    {
                        List<double> flushed = buffer.Flush();
                        allValuesToPersist.AddRange(flushed);
                    }
                }
            }
        }

        // this if statement checks for remaining readings and flushes if needed
        if (buffer.TotalReadings > 0)
        {
            List<double> remaining = buffer.Flush();
            allValuesToPersist.AddRange(remaining);
        }

        // this if statement checks if there are any values to persist, and returns 0 if there are none
        if (allValuesToPersist.Count == 0)
        {
            return 0;
        }

        // this list retrieves the last 20 telemetry records for the sensor from the db
        List<double> dbHistory = await this.DbContext.TelemetryRecords
            .Where(r => r.SensorId == batch.SensorId)
            .OrderByDescending(r => r.TimestampUtc)
            .Take(20)
            .Select(r => r.Value)
            .ToListAsync(ct);

        // reverse the list for chronological order view
        dbHistory.Reverse();

        //this ring buffer is used to hold the last 20 telemetry records for the anomaly detection feat
        RingBuffer<double> historyBuffer = new RingBuffer<double>(20);
        for (int i = 0; i < dbHistory.Count; i++)
        {
            historyBuffer.Add(dbHistory[i]);
        }

        // this list holds telem records to be saved 
        List<TelemetryRecordEntity> recordsToSave = new List<TelemetryRecordEntity>();
        DateTime maxTimestamp = sensor.LastSeenUtc ?? DateTime.MinValue;
        DateTime? previousTimestamp = sensor.LastSeenUtc;

        // this loop iterates through values to create telemetry records for each value
        for (int i = 0; i < allValuesToPersist.Count; i++)
        {
            double rawVal = allValuesToPersist[i];
            DateTime recordTime = batch.StartedUtc.AddSeconds(i * batch.IntervalSeconds);

            // if the record time is greater than the max timestamp, update the max timestamp
            if (recordTime > maxTimestamp)
            {
                maxTimestamp = recordTime;
            }

            ITelemetryPacket packet = TelemetryPacketFactory.Create(
                batch.SensorId,
                recordTime,
                batch.ValueKind,
                rawVal);

            var anomalyResult = AnomalyDetector.Evaluate(
                sensor.Category,
                sensor.ValueKind,
                rawVal,
                historyBuffer,
                this.ThresholdOptions,
                currentTimestamp: recordTime,
                previousTimestamp: previousTimestamp);

            TelemetryRecordEntity entity = new TelemetryRecordEntity
            {
                SensorId = batch.SensorId,
                TimestampUtc = packet.TimestampUtc,
                Value = rawVal,
                ValueKind = packet.Kind,
                BatchId = batchId,
                SequenceIndex = i,
                IsAnomaly = anomalyResult.IsAnomaly,
                AnomalyReason = anomalyResult.Reason
            };

            recordsToSave.Add(entity);
            historyBuffer.Add(rawVal);
            previousTimestamp = recordTime;
        }

        this.DbContext.TelemetryRecords.AddRange(recordsToSave);
        sensor.LastSeenUtc = maxTimestamp;
        await this.DbContext.SaveChangesAsync(ct);

        // returns the count of records saved when process gets completed
        return recordsToSave.Count;

    }

    #endregion
}
//------------------------------EOF------------------------------\\