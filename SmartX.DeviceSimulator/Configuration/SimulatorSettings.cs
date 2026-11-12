namespace SmartX.DeviceSimulator.Configuration;

/// <summary>
/// configuration settings for the warehouse east device simulator
/// </summary>
public class SimulatorSettings
{
    #region Properties

    public string ApiBaseUrl { get; set; } = "http://localhost:5219";
    public int StartTick { get; set; } = 0;
    public int IntervalMs { get; set; } = 2000;
    public int BurstSize { get; set; } = 300;
    public Dictionary<int, List<string>> ScheduledActions { get; set; } = new Dictionary<int, List<string>>();

    #endregion

    #region Constructors

    // initialises a new simulator settings instance
    public SimulatorSettings()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method builds settings from the environment and command line arguments
    // returns the populated settings
    public static SimulatorSettings FromArgs(string[] args)
    {

        SimulatorSettings settings = new SimulatorSettings();

        // this if statement reads the api base url from the environment variable if present
        string? envUrl = Environment.GetEnvironmentVariable("SMARTX_API_URL");
        if (!string.IsNullOrWhiteSpace(envUrl))
        {
            settings.ApiBaseUrl = envUrl.Trim().TrimEnd('/');
        }

        // this loop parses command line arguments and overrides settings
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];

            if (string.Equals(arg, "--api", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                i++;
                settings.ApiBaseUrl = (args[i] ?? string.Empty).Trim().TrimEnd('/');
            }
            else if (string.Equals(arg, "--start-tick", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                i++;
                if (int.TryParse(args[i], out int tick) && tick >= 0 && tick <= 89)
                {
                    settings.StartTick = tick;
                }
                else
                {
                    Console.WriteLine($"warning: invalid start tick '{args[i]}', must be between 0 and 89");
                }
            }
            else if (string.Equals(arg, "--interval-ms", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                i++;
                if (int.TryParse(args[i], out int interval) && interval >= 200)
                {
                    settings.IntervalMs = interval;
                }
                else
                {
                    Console.WriteLine($"warning: invalid interval ms '{args[i]}', must be >= 200");
                }
            }
            else if (string.Equals(arg, "--burst", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                i++;
                if (int.TryParse(args[i], out int burst) && burst >= 1 && burst <= 2000)
                {
                    settings.BurstSize = burst;
                }
                else
                {
                    Console.WriteLine($"warning: invalid burst size '{args[i]}', must be between 1 and 2000");
                }
            }
            else if (string.Equals(arg, "--actions", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                i++;
                ParseActions(args[i], settings.ScheduledActions);
            }
        }

        return settings;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method parses scheduled actions formatted as tick:action pairs
    private static void ParseActions(string raw, Dictionary<int, List<string>> target)
    {

        if (string.IsNullOrWhiteSpace(raw))
        {
            return;
        }

        string cleaned = raw.Trim().Trim('"').Trim('\'');
        string[] pairs = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // this loop parses each tick action token
        for (int i = 0; i < pairs.Length; i++)
        {
            string pair = pairs[i].Trim().Trim('"').Trim('\'');
            string[] parts = pair.Split(':', 2);
            if (parts.Length == 2 && int.TryParse(parts[0], out int tick))
            {
                string action = parts[1].Trim().ToLowerInvariant();
                if (action == "critical" || action == "burst" || action == "drop" || action == "humidity" || action == "relay")
                {
                    if (!target.TryGetValue(tick, out List<string>? list))
                    {
                        list = new List<string>();
                        target[tick] = list;
                    }

                    list.Add(action);
                }
                else
                {
                    Console.WriteLine($"warning: unknown action '{action}' for tick {tick}");
                }
            }
            else
            {
                Console.WriteLine($"warning: invalid action pair format '{pair}'");
            }
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\
