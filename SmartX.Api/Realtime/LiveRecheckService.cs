namespace SmartX.Api.Realtime;

/// <summary>
/// background service that checks for suggestion and topology changes immediately on signal or every two seconds
/// </summary>
public class LiveRecheckService : BackgroundService
{
    #region Fields

    private readonly LiveNotifier Notifier;
    private readonly ILogger<LiveRecheckService> Logger;

    #endregion

    #region Constructors

    // initialises a new instance of LiveRecheckService
    public LiveRecheckService(LiveNotifier notifier, ILogger<LiveRecheckService> logger)
    {
        this.Notifier = notifier;
        this.Logger = logger;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method runs the recheck loop until shutdown
    // returns a task that completes on cancellation
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // it wakes immediately when an alert or command asks for a recheck, otherwise every two seconds so battery driven reroutes are still pushed
                await this.Notifier.WaitForRecheckAsync(TimeSpan.FromSeconds(2), stoppingToken);
                await this.Notifier.RecheckAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                this.Logger.LogError(ex, "live recheck service loop failed");
            }
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\

