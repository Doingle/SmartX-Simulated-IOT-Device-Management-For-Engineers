namespace SmartX.Api.Services;

using SmartX.Api.Contracts;

/// <summary>
/// service interface for single ingestion point processing of telemetry batches
/// </summary>
public interface ITelemetryIngestionService
{
    //------------------------------
    // this method ingests a telemetry batch payload and persists processed records
    // returns the count of persisted telemetry records
    Task<int> IngestAsync(TelemetryBatchDto batch, CancellationToken ct = default);
}
//------------------------------EOF------------------------------\\