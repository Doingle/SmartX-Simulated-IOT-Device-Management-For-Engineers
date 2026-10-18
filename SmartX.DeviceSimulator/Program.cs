namespace SmartX.DeviceSimulator;

using SmartX.DeviceSimulator.Configuration;
using SmartX.DeviceSimulator.Services;

/// <summary>
/// entry point for the warehouse east device simulator
/// </summary>
public static class Program
{
    #region Methods

    //------------------------------
    // main entry point that runs the simulated device fleet until ctrl c
    // returns a task representing the simulator run
    public static async Task Main(string[] args)
    {

        SimulatorSettings settings = SimulatorSettings.FromArgs(args);
        using CancellationTokenSource cts = new CancellationTokenSource();

        // this handler lets ctrl c stop the loop cleanly
        Console.CancelKeyPress += (sender, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        SimulatorRunner runner = new SimulatorRunner(settings, new GatewayApiClient(settings.ApiBaseUrl));
        await runner.RunAsync(cts.Token);

    }

    #endregion
}
//------------------------------EOF------------------------------\\
