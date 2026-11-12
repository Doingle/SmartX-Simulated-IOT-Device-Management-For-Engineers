namespace SmartX.DeviceSimulator.Services;

using System.Globalization;
using SmartX.DeviceSimulator.Configuration;
using SmartX.DeviceSimulator.Contracts;
using SmartX.DeviceSimulator.Devices;

/// <summary>
/// runs the device simulation loop polling overrides and posting readings over http
/// </summary>
public class SimulatorRunner
{
    #region Fields

    private readonly SimulatorSettings Settings;
    private readonly GatewayApiClient Api;
    private readonly DeviceScript Script;
    private readonly Queue<string> PendingActions;
    private readonly HashSet<string> DroppedMacs;
    private readonly HashSet<string> KnockedOutRelays;
    private readonly HashSet<string> CutOffMacs;
    private readonly HashSet<string> WarnedUnknownMacs;
    private DateTime SimulatedUtc;
    private int TicksSent;
    private int RelayCycle;
    private bool CutOffStale;
    private bool NeedsClock = true;

    #endregion

    #region Constructors

    // initialises a new simulator runner instance
    public SimulatorRunner(SimulatorSettings settings, GatewayApiClient api)
    {
        this.Settings = settings;
        this.Api = api;
        this.Script = new DeviceScript();
        this.PendingActions = new Queue<string>();
        this.DroppedMacs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        this.KnockedOutRelays = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        this.CutOffMacs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        this.WarnedUnknownMacs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    }

    #endregion

    #region Methods

    //------------------------------
    // this method runs the device loop until cancellation
    // returns a task representing the loop
    public async Task RunAsync(CancellationToken ct)
    {

        this.PrintBanner();

        while (!ct.IsCancellationRequested)
        {
            try
            {
                // this if statement syncs with the gateway clock on start and after the api was lost
                if (this.NeedsClock)
                {
                    SimulationClockDto? clock = await this.Api.GetClockAsync(ct);
                    if (clock == null)
                    {
                        throw new HttpRequestException("empty clock response");
                    }

                    this.SimulatedUtc = DateTime.SpecifyKind(clock.CurrentUtc.ToUniversalTime(), DateTimeKind.Utc);
                    this.NeedsClock = false;
                    Console.WriteLine($"connected to {this.Settings.ApiBaseUrl} simulated time {this.SimulatedUtc:yyyy-MM-dd HH:mm} utc");
                }

                this.ReadKeys(ct);
                this.QueueScheduledActions();
                await this.SendTickAsync(ct);
                await this.RunPendingActionsAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            // this catch keeps the devices retrying while the api is down or still seeding
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                Console.WriteLine($"waiting for the api at {this.Settings.ApiBaseUrl} ({ex.Message})");
                this.NeedsClock = true;
            }

            try
            {
                await Task.Delay(this.Settings.IntervalMs, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

    }

    //------------------------------
    // this method polls actuator overrides generates the tick readings and posts each batch over http
    private async Task SendTickAsync(CancellationToken ct)
    {

        Dictionary<string, double> overrides = await this.Api.GetOverridesAsync(ct);
        DateTime tickTime = this.SimulatedUtc.AddSeconds(60);
        int tick = (this.Settings.StartTick + this.TicksSent) % 90;

        // this if statement refreshes which devices the knocked out relays cut off, only when that set changed
        if (this.CutOffStale)
        {
            this.CutOffMacs.Clear();
            if (this.KnockedOutRelays.Count > 0)
            {
                try
                {
                    List<string> cutOff = await this.Api.GetCutOffDevicesAsync(this.KnockedOutRelays, ct);
                    this.CutOffMacs.UnionWith(cutOff);
                }
                // this catch silences only the relays when the gateway cannot answer, the next change asks again
                catch (HttpRequestException)
                {
                }
            }

            this.CutOffStale = false;
        }

        // the silent set holds the manually dropped meter, the knocked out relays and every device they cut off
        HashSet<string> silent = new HashSet<string>(this.DroppedMacs, StringComparer.OrdinalIgnoreCase);
        silent.UnionWith(this.KnockedOutRelays);
        silent.UnionWith(this.CutOffMacs);

        List<TelemetryBatchDto> batches = this.Script.GenerateTick(tick, tickTime, overrides, silent);
        int sentCount = 0;
        int criticalCount = 0;

        // this loop posts every generated device batch to the gateway in sequence
        for (int i = 0; i < batches.Count; i++)
        {
            TelemetryBatchDto batch = batches[i];
            (int statusCode, TelemetryAcceptedDto? accepted) = await this.Api.PostTelemetryAsync(batch, ct);

            if (statusCode == 202)
            {
                sentCount++;
                if (accepted != null && string.Equals(accepted.Lane, "Critical", StringComparison.OrdinalIgnoreCase))
                {
                    criticalCount++;
                }
            }
            else if (statusCode == 404)
            {
                // this if statement prints a warning once for an unregistered MAC address
                if (this.WarnedUnknownMacs.Add(batch.MacAddress))
                {
                    Console.WriteLine($"device {batch.MacAddress} is not registered on the gateway");
                }
            }
            else
            {
                Console.WriteLine($"device {batch.MacAddress} post failed with status {statusCode}");
            }
        }

        this.SimulatedUtc = tickTime;
        this.TicksSent++;

        string fanState = this.Script.FanOn ? "on" : "off";
        string relayState = this.Script.RelayOn ? "on" : "off";
        string valveState = ValveLabel(overrides);
        string armState = ArmLabel(overrides);

        string line = $"[tick {tick} | {tickTime:HH:mm}] sent {sentCount} critical {criticalCount} | fan {fanState} relay {relayState} valve {valveState} arm {armState}";

        if (this.DroppedMacs.Contains(DeviceMacs.StationPower))
        {
            line += " | offline: Station Power";
        }

        if (this.Script.DockDoorOpenThisTick)
        {
            line += $" | dock door open humidity {this.Script.LastHumidity.ToString("0.0", CultureInfo.InvariantCulture)}%";
        }

        if (this.KnockedOutRelays.Count > 0)
        {
            line += this.KnockedOutRelays.Contains(DeviceMacs.RelayPackingEast)
                ? " | relay down: Packing East"
                : " | relay down: Receiving Door";
        }

        if (this.CutOffMacs.Count > 0)
        {
            line += $" | cut off: {this.CutOffMacs.Count} devices";
        }

        if (this.Script.PackingEastBattery < 25)
        {
            line += $" | packing east battery {this.Script.PackingEastBattery.ToString("0", CultureInfo.InvariantCulture)}%";
        }

        Console.WriteLine(line);

    }

    //------------------------------
    // this method reads keyboard input when available and schedules the corresponding action
    private void ReadKeys(CancellationToken ct)
    {

        // this if statement skips the keyboard when input is redirected such as inside docker
        if (Console.IsInputRedirected)
        {
            return;
        }

        // this loop processes all queued keystrokes
        while (true)
        {
            bool hasKey;
            try
            {
                hasKey = Console.KeyAvailable;
            }
            catch (InvalidOperationException)
            {
                return;
            }

            if (!hasKey)
            {
                break;
            }

            ConsoleKeyInfo keyInfo = Console.ReadKey(intercept: true);
            char key = char.ToUpperInvariant(keyInfo.KeyChar);

            if (key == 'C')
            {
                this.PendingActions.Enqueue("critical");
            }
            else if (key == 'B')
            {
                this.PendingActions.Enqueue("burst");
            }
            else if (key == 'D')
            {
                this.PendingActions.Enqueue("drop");
            }
            else if (key == 'M')
            {
                this.PendingActions.Enqueue("humidity");
            }
            else if (key == 'R')
            {
                this.PendingActions.Enqueue("relay");
            }
            else if (key == 'H')
            {
                this.PrintHelp();
            }
            else if (key == 'Q')
            {
                Console.WriteLine("stopping");
                // this exit mirrors a device losing power immediately
                Environment.Exit(0);
            }
        }

    }

    //------------------------------
    // this method enqueues scheduled actions for the current tick count
    private void QueueScheduledActions()
    {

        // this if statement checks if actions are scheduled for the current tick index
        if (this.Settings.ScheduledActions.TryGetValue(this.TicksSent, out List<string>? actions))
        {
            for (int i = 0; i < actions.Count; i++)
            {
                this.PendingActions.Enqueue(actions[i]);
            }
        }

    }

    //------------------------------
    // this method drains and executes all queued simulation actions
    private async Task RunPendingActionsAsync(CancellationToken ct)
    {

        // this loop drains and executes all pending trigger actions
        while (this.PendingActions.Count > 0)
        {
            string action = this.PendingActions.Dequeue();

            if (action == "critical")
            {
                if (!this.Script.RelayOn)
                {
                    Console.WriteLine("relay is off so there is no power to spike");
                }
                else
                {
                    TelemetryBatchDto spike = DeviceScript.CreatePowerSpike(this.SimulatedUtc.AddSeconds(30));
                    (int statusCode, TelemetryAcceptedDto? accepted) = await this.Api.PostTelemetryAsync(spike, ct);
                    if (statusCode == 202 && accepted != null)
                    {
                        Console.WriteLine($"critical spike sent: lane {accepted.Lane} severity {accepted.Severity} with {accepted.StandardQueueDepth} standard packets waiting");
                    }
                }
            }
            else if (action == "burst")
            {
                List<TelemetryBatchDto> burstBatches = DeviceScript.CreateBurst(this.SimulatedUtc, this.Settings.BurstSize);
                int acceptedCount = 0;
                using (SemaphoreSlim semaphore = new SemaphoreSlim(16, 16))
                {
                    List<Task> tasks = new List<Task>(burstBatches.Count);
                    for (int i = 0; i < burstBatches.Count; i++)
                    {
                        TelemetryBatchDto batch = burstBatches[i];
                        tasks.Add(Task.Run(async () =>
                        {
                            await semaphore.WaitAsync(ct);
                            try
                            {
                                (int code, _) = await this.Api.PostTelemetryAsync(batch, ct);
                                if (code == 202)
                                {
                                    Interlocked.Increment(ref acceptedCount);
                                }
                            }
                            finally
                            {
                                semaphore.Release();
                            }
                        }, ct));
                    }

                    await Task.WhenAll(tasks);
                }

                Console.WriteLine($"burst sent {acceptedCount} standard packets");

                if (!this.Script.RelayOn)
                {
                    Console.WriteLine("relay is off so there is no power to spike");
                }
                else
                {
                    TelemetryBatchDto spike = DeviceScript.CreatePowerSpike(this.SimulatedUtc.AddSeconds(30));
                    (int statusCode, TelemetryAcceptedDto? accepted) = await this.Api.PostTelemetryAsync(spike, ct);
                    if (statusCode == 202 && accepted != null)
                    {
                        Console.WriteLine($"critical spike sent: lane {accepted.Lane} severity {accepted.Severity} with {accepted.StandardQueueDepth} standard packets waiting");
                    }
                }
            }
            else if (action == "drop")
            {
                if (this.DroppedMacs.Contains(DeviceMacs.StationPower))
                {
                    this.DroppedMacs.Remove(DeviceMacs.StationPower);
                    Console.WriteLine("Station Power - Pack Station 3 is now back online");
                }
                else
                {
                    this.DroppedMacs.Add(DeviceMacs.StationPower);
                    Console.WriteLine("Station Power - Pack Station 3 is now offline");
                }
            }
            else if (action == "humidity")
            {
                this.Script.OpenDockDoor();
                Console.WriteLine("dock door opened on the packing floor so humidity will climb for the next few minutes");
            }
            else if (action == "relay")
            {
                // this cycle walks through a reroute and then a partition so both outcomes can be shown
                this.RelayCycle = (this.RelayCycle + 1) % 3;
                this.KnockedOutRelays.Clear();
                if (this.RelayCycle == 1)
                {
                    this.KnockedOutRelays.Add(DeviceMacs.RelayPackingEast);
                    Console.WriteLine("Relay - Packing East knocked out, the mesh should route around it");
                }
                else if (this.RelayCycle == 2)
                {
                    this.KnockedOutRelays.Add(DeviceMacs.RelayReceivingDoor);
                    Console.WriteLine("Relay - Packing East restored, Relay - Receiving Door knocked out, receiving loses its only bridge");
                }
                else
                {
                    Console.WriteLine("all relays restored");
                }

                this.CutOffStale = true;
            }
        }

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method formats the gate valve state from commanded overrides
    // returns open or closed if overridden or auto otherwise
    private static string ValveLabel(IReadOnlyDictionary<string, double> overrides)
    {

        if (overrides.TryGetValue(DeviceMacs.GateValve, out double state))
        {
            return state >= 0.5 ? "open" : "closed";
        }

        return "auto";

    }

    //------------------------------
    // this helper method formats the sorting arm state from commanded overrides
    // returns triggered or idle if overridden or auto otherwise
    private static string ArmLabel(IReadOnlyDictionary<string, double> overrides)
    {

        if (overrides.TryGetValue(DeviceMacs.SortingArm, out double state))
        {
            return state >= 0.5 ? "triggered" : "idle";
        }

        return "auto";

    }

    //------------------------------
    // this helper method prints the simulator startup banner and keybindings
    private void PrintBanner()
    {

        Console.WriteLine("SmartX Warehouse East Device Simulator");
        Console.WriteLine($"API: {this.Settings.ApiBaseUrl} | Start Tick: {this.Settings.StartTick} | Interval: {this.Settings.IntervalMs}ms");
        Console.WriteLine("Keys: [C] Critical Spike  [B] Burst + Spike  [D] Drop/Restore Meter  [M] Dock Door  [R] Relay Outage  [H] Help  [Q] Quit");
        Console.WriteLine();

    }

    //------------------------------
    // this helper method prints interactive keyboard commands help
    private void PrintHelp()
    {

        Console.WriteLine("Simulator Key Commands:");
        Console.WriteLine("  C - send critical motor power spike");
        Console.WriteLine("  B - send burst of standard packets followed by critical spike");
        Console.WriteLine("  D - toggle Station Power Pack Station 3 meter offline / online");
        Console.WriteLine("  M - open packing floor dock door (causes humidity rise and recovery)");
        Console.WriteLine("  R - cycle relay outages: packing east down, receiving door down, all restored");
        Console.WriteLine("  H - show this help");
        Console.WriteLine("  Q - quit simulator");

    }

    #endregion
}
//------------------------------EOF------------------------------\\
