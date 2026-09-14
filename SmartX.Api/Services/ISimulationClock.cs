namespace SmartX.Api.Services;

/// <summary>
/// exposes the clock that ingestion and connectivity checks are measured against
/// </summary>
public interface ISimulationClock
{
    DateTime CurrentUtc { get; }
    int IntervalSeconds { get; }

    //------------------------------
    // this method advances the simulation clock to the specific timestamp
    void Advance(DateTime simulatedUtc);
}
//------------------------------EOF------------------------------\\