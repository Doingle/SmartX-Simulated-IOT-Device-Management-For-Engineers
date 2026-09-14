namespace SmartX.Api.Seeding;

using SmartX.Api.Contracts;
using SmartX.Api.Services;

/// <summary>
/// background service responsible for advancing the simulation clock and producing live periodic telemetry ticks
/// </summary>
public class TelemetrySeederService : BackgroundService
{
    #region Fields

    private readonly IServiceProvider ServiceProvider;
    private readonly ISimulationClock Clock;
    private readonly ILogger<TelemetrySeederService> Logger;
    private int CurrentTick;

    #endregion

    #region Constructors

    // initialises a new instance of TelemetrySeederService
    public TelemetrySeederService(
        IServiceProvider serviceProvider,
        ISimulationClock clock,
        ILogger<TelemetrySeederService> logger)
    {
        this.ServiceProvider = serviceProvider;
        this.Clock = clock;
        this.Logger = logger;
        this.CurrentTick = 90;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method executes the background seeder loop advancing simulation clock and intaking real time telemetry ticks
    // returns a task representing background execution
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // loop until cancellation gets requested
        while (!stoppingToken.IsCancellationRequested)
        {
            // try catch to catch any non terminating exceptions
            try
            {
                await Task.Delay(2000, stoppingToken);
                await this.ProcessLiveTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            // logs the exception but make sure loop still runs
            catch (Exception ex)
            {
                this.Logger.LogError(ex, "error occurred during live seeder tick execution");
            }
        }

    }

    //------------------------------
    // this method advances the simulation clock generates live telemetry batches and routes them to the ingestion service
    // returns a task representing completion
    private async Task ProcessLiveTickAsync(CancellationToken ct)
    {
        // scope for ingestions service
        using IServiceScope scope = this.ServiceProvider.CreateScope();
        ITelemetryIngestionService ingestionService = scope.ServiceProvider.GetRequiredService<ITelemetryIngestionService>();

        // create the active tick and advance the simulation clock
        int activeTick = this.CurrentTick % 90;
        DateTime tickTimestamp = this.Clock.CurrentUtc.AddSeconds(this.Clock.IntervalSeconds);
        this.Clock.Advance(tickTimestamp);

        // generate list of simulated telemetry batches on the active tick and inject into telemetry ingestion service
        List<TelemetryBatchDto> batches = SeedNarrative.GenerateTickBatches(activeTick, tickTimestamp);
        for (int i = 0; i < batches.Count; i++)
        {
            await ingestionService.IngestAsync(batches[i], ct);
        }

        this.CurrentTick++;

    }

    #endregion
}
//------------------------------EOF------------------------------\\