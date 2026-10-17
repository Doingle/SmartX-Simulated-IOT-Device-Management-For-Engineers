namespace SmartX.Api.Configuration;

/// <summary>
/// configuration options for the ingestion pipeline and packet triage
/// </summary>
public class IngestionOptions
{
    #region Properties

    // this delay imitates a resource constrained gateway so backlog and lane bypass are visible
    public int SimulatedProcessingDelayMs { get; set; } = 5;
    public float CriticalTemperatureCelsius { get; set; } = 28.5f;

    #endregion

}
