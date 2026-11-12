namespace SmartX.Api.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Core.Analysis;
using SmartX.Core.Collections;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
using SmartX.Core.Telemetry;

/// <summary>
/// handles telemetry batch staging validation generic packet transformation and db persistence
/// </summary>
public class TelemetryIngestionService : ITelemetryIngestionService
{
    #region Fields

    private readonly SmartXDbContext DbContext;
    private readonly DeviceRegistry Registry;
    private readonly ILogger<TelemetryIngestionService> Logger;
    private readonly AnomalyThresholdOptions ThresholdOptions;

    #endregion

    #region Constructors

    // initialises a new instance of TelemetryIngestionService
    public TelemetryIngestionService(
        SmartXDbContext dbContext,
        DeviceRegistry registry,
        ILogger<TelemetryIngestionService> logger,
        IOptions<AnomalyThresholdOptions> thresholdOptions)
    {
        this.DbContext = dbContext;
        this.Registry = registry;
        this.Logger = logger;
        this.ThresholdOptions = thresholdOptions.Value;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method ingests a telemetry batch payload and persists processed records
    // returns the ingestion outcome with the persisted records
    public async Task<IngestResult> IngestAsync(TelemetryBatchDto batch, CancellationToken ct = default)
    {

        IngestResult result = new IngestResult();

        // this if statement resolves the device by MAC address first and falls back to the sensor id index
        string macAddress;
        if (!string.IsNullOrWhiteSpace(batch.MacAddress))
        {
            macAddress = DeviceRegistry.NormaliseMac(batch.MacAddress);
        }
        else if (!this.Registry.TryResolveMac(batch.SensorId, out macAddress))
        {
            macAddress = string.Empty;
        }

        // this read copies what ingestion needs from the registry so no database lookup is required
        bool found = this.Registry.TryRead(
            macAddress,
            d => (d.SensorId, d.DisplayName, d.Category, d.ValueKind, d.Unit, d.LocationNodeId, d.LastSeenUtc, d.RecentValues.ToArray()),
            out (Guid SensorId, string DisplayName, SensorCategory Category, TelemetryValueKind ValueKind, string Unit, int LocationNodeId, DateTime? LastSeenUtc, double[] History) device);

        // if the device isn't registered, log a warning
        if (!found)
        {
            this.Logger.LogWarning("telemetry input rejected for unknown device {MacAddress} {SensorId}", macAddress, batch.SensorId);
            return result;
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
            return result;
        }

        //this ring buffer is used to hold the last 20 telemetry records for the anomaly detection feat
        RingBuffer<double> historyBuffer = new RingBuffer<double>(20);
        // this loop seeds the anomaly window from the registry instead of querying the database
        for (int i = 0; i < device.History.Length; i++)
        {
            historyBuffer.Add(device.History[i]);
        }

        List<TelemetryRecordEntity> recordsToSave = new List<TelemetryRecordEntity>();
        DateTime maxTimestamp = device.LastSeenUtc ?? DateTime.MinValue;
        DateTime? previousTimestamp = device.LastSeenUtc;

        // this check lets zero power pass quietly while an operator holds the relay at this location off
        bool relayHeldOff = device.Category == SensorCategory.PowerConsumption && this.Registry.IsRelayHeldOff(device.LocationNodeId);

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
                device.SensorId,
                recordTime,
                device.ValueKind,
                rawVal);

            // the typed packet is now the single source of the stored and evaluated value
            double numericValue = packet.NumericValue;

            (bool IsAnomaly, string? Reason) anomalyResult = AnomalyDetector.Evaluate(
                device.Category,
                device.ValueKind,
                numericValue,
                historyBuffer,
                this.ThresholdOptions,
                currentTimestamp: recordTime,
                previousTimestamp: previousTimestamp,
                unit: device.Unit);

            bool isAnomaly = anomalyResult.IsAnomaly;
            string? anomalyReason = anomalyResult.Reason;

            // this if statement treats zero watts as expected because the operator cut the power on purpose
            if (relayHeldOff && numericValue == 0)
            {
                isAnomaly = false;
                anomalyReason = null;
            }

            TelemetryRecordEntity entity = new TelemetryRecordEntity
            {
                SensorId = device.SensorId,
                TimestampUtc = packet.TimestampUtc,
                Value = numericValue,
                ValueKind = packet.Kind,
                BatchId = batchId,
                SequenceIndex = i,
                IsAnomaly = isAnomaly,
                AnomalyReason = anomalyReason
            };

            recordsToSave.Add(entity);
            historyBuffer.Add(numericValue);
            previousTimestamp = recordTime;
        }

        this.DbContext.TelemetryRecords.AddRange(recordsToSave);
        await this.DbContext.SaveChangesAsync(ct);

        // this update writes the last seen time straight to the sensor row without loading it first
        await this.DbContext.Sensors
            .Where(s => s.Id == device.SensorId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.LastSeenUtc, (DateTime?)maxTimestamp), ct);

        int consecutiveNormal = 0;
        // this update moves the new readings into the live registry state
        this.Registry.TryUpdate(macAddress, d =>
        {
            for (int i = 0; i < recordsToSave.Count; i++)
            {
                TelemetryRecordEntity record = recordsToSave[i];
                d.RecentValues.Add(record.Value);
                d.RecentAnomalyFlags.Add(record.IsAnomaly);
                d.ConsecutiveNormalReadings = record.IsAnomaly ? 0 : d.ConsecutiveNormalReadings + 1;
            }

            TelemetryRecordEntity last = recordsToSave[recordsToSave.Count - 1];
            d.LastValue = last.Value;
            d.LastIsAnomaly = last.IsAnomaly;
            d.LastAnomalyReason = last.AnomalyReason;
            d.LastSeenUtc = maxTimestamp;
            consecutiveNormal = d.ConsecutiveNormalReadings;
        });

        TelemetryRecordEntity lastRecord = recordsToSave[recordsToSave.Count - 1];
        result.Count = recordsToSave.Count;
        result.SensorId = device.SensorId;
        result.MacAddress = macAddress;
        result.DisplayName = device.DisplayName;
        result.Unit = device.Unit;
        result.Category = device.Category;
        result.LastTimestampUtc = lastRecord.TimestampUtc;
        result.LastValue = lastRecord.Value;
        result.LastIsAnomaly = lastRecord.IsAnomaly;
        result.LastAnomalyReason = lastRecord.AnomalyReason;
        result.ConsecutiveNormalReadings = consecutiveNormal;
        result.Records = recordsToSave;

        // returns the outcome when process gets completed
        return result;

    }

    #endregion
}
//------------------------------EOF------------------------------\\