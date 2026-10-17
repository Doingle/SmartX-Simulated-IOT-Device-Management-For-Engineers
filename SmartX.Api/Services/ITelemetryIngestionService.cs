namespace SmartX.Api.Services;

using SmartX.Api.Contracts;

/// <summary>
/// service interface for single ingestion point processing of telemetry batches
/// </summary>
public interface ITelemetryIngestionService
{
    //------------------------------
    // this method ingests a telemetry batch payload and persists processed records
    // returns the outcome of the ingestion including the persisted records
    Task<IngestResult> IngestAsync(TelemetryBatchDto batch, CancellationToken ct = default);
}
//------------------------------EOF------------------------------\\