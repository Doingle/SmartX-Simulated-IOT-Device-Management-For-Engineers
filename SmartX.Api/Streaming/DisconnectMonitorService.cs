namespace SmartX.Api.Streaming;

using SmartX.Api.Realtime;
using SmartX.Api.Services;
using SmartX.Core.Analysis;
using SmartX.Core.Devices;
using SmartX.Core.Enums;

/// <summary>
/// monitors registered devices for silent disconnects against the simulation clock, which freezes when all devices stop reporting
/// </summary>
public class DisconnectMonitorService : BackgroundService
{
    #region Fields

    private readonly DeviceRegistry Registry;
    private readonly AlertStateTracker Alerts;
    private readonly ISimulationClock Clock;
    private readonly InsightsEngine Insights;
    private readonly LiveNotifier Notifier;
    private readonly ILogger<DisconnectMonitorService> Logger;

    #endregion

    #region Constructors

    // initialises a new instance of DisconnectMonitorService
    public DisconnectMonitorService(
        DeviceRegistry registry,
        AlertStateTracker alerts,
        ISimulationClock clock,
        InsightsEngine insights,
        LiveNotifier notifier,
        ILogger<DisconnectMonitorService> logger)
    {
        this.Registry = registry;
        this.Alerts = alerts;
        this.Clock = clock;
        this.Insights = insights;
        this.Notifier = notifier;
        this.Logger = logger;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method checks registered devices for disconnects on a periodic timer
    // returns a task representing background execution
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {

        // loop until cancellation gets requested
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(2000, stoppingToken);
                await this.CheckDevicesAsync();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            // logs the exception but make sure loop still runs
            catch (Exception ex)
            {
                this.Logger.LogError(ex, "error occurred while monitoring device connection states");
            }
        }

    }

    //------------------------------
    // this method compares every device's last seen time with the simulation clock
    private async Task CheckDevicesAsync()
    {

        DateTime cutoff = this.Clock.CurrentUtc.AddSeconds(-3 * this.Clock.IntervalSeconds);
        List<(string MacAddress, string DisplayName, DateTime? LastSeenUtc)> devices =
            this.Registry.ReadAll(d => (d.MacAddress, d.DisplayName, d.LastSeenUtc));

        for (int i = 0; i < devices.Count; i++)
        {
            (string macAddress, string displayName, DateTime? lastSeenUtc) = devices[i];

            // this if statement skips devices that have never reported
            if (!lastSeenUtc.HasValue)
            {
                continue;
            }

            AlertKey key = new AlertKey(macAddress, AlertKind.Disconnected);
            if (lastSeenUtc.Value < cutoff)
            {
                // this if statement relies on the set so a node that stays offline is only reported once
                if (this.Alerts.TryRaise(key, DateTime.UtcNow))
                {
                    this.Logger.LogWarning("device disconnected: {Device}", displayName);

                    // this records the alert so the engine can learn what operators do after it
                    await this.Insights.RecordAsync(new ActionObservation
                    {
                        Token = ActionTokens.Alert(macAddress, AlertKind.Disconnected),
                        Label = ActionTokens.AlertLabel(displayName, AlertKind.Disconnected),
                        Kind = ActionEventKind.Alert,
                        OccurredUtc = DateTime.UtcNow,
                        MacAddress = macAddress
                    }, CancellationToken.None);

                    await this.Notifier.PublishAlertAsync(macAddress, displayName, AlertKind.Disconnected, "no reading for three simulated minutes", true);
                }
            }
            else if (this.Alerts.TryClear(key))
            {
                this.Logger.LogInformation("device reconnected: {Device}", displayName);
                await this.Notifier.PublishAlertAsync(macAddress, displayName, AlertKind.Disconnected, null, false);
            }
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\
