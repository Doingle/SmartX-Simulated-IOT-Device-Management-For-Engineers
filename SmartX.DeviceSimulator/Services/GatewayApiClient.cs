namespace SmartX.DeviceSimulator.Services;

using System.Net.Http.Json;
using SmartX.DeviceSimulator.Contracts;

/// <summary>
/// http client for communicating with the smartx gateway api
/// </summary>
public class GatewayApiClient
{
    #region Fields

    private readonly HttpClient Client;

    #endregion

    #region Constructors

    // initialises a new gateway api client instance
    public GatewayApiClient(string baseUrl)
    {
        string trimmed = (baseUrl ?? string.Empty).Trim().TrimEnd('/');
        this.Client = new HttpClient
        {
            BaseAddress = new Uri(trimmed.EndsWith('/') ? trimmed : trimmed + "/"),
            Timeout = TimeSpan.FromSeconds(5)
        };
    }

    #endregion

    #region Methods

    //------------------------------
    // this method reads the gateway simulation clock
    // returns the clock dto or null when the body is empty
    public async Task<SimulationClockDto?> GetClockAsync(CancellationToken ct)
    {

        return await this.Client.GetFromJsonAsync<SimulationClockDto>("/api/simulation/clock", ct);

    }

    //------------------------------
    // this method reads the override states the gateway wants each actuator to hold
    // returns a dictionary of MAC address to commanded state
    public async Task<Dictionary<string, double>> GetOverridesAsync(CancellationToken ct)
    {

        List<DeviceOverrideDto>? list = await this.Client.GetFromJsonAsync<List<DeviceOverrideDto>>("/api/devices/overrides", ct);
        Dictionary<string, double> dictionary = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        // this if statement populates the dictionary skipping entries without an override state
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                DeviceOverrideDto item = list[i];
                if (item.OverrideState.HasValue && !string.IsNullOrWhiteSpace(item.MacAddress))
                {
                    dictionary[item.MacAddress] = item.OverrideState.Value;
                }
            }
        }

        return dictionary;

    }

    //------------------------------
    // this method posts one telemetry batch the way a device would
    // returns the http status code and the accepted body when there is one
    public async Task<(int StatusCode, TelemetryAcceptedDto? Accepted)> PostTelemetryAsync(TelemetryBatchDto batch, CancellationToken ct)
    {

        HttpResponseMessage response = await this.Client.PostAsJsonAsync("/api/telemetry", batch, ct);
        TelemetryAcceptedDto? accepted = null;

        // this if statement reads the accepted response body only when accepted with status 202
        if ((int)response.StatusCode == 202)
        {
            accepted = await response.Content.ReadFromJsonAsync<TelemetryAcceptedDto>(cancellationToken: ct);
        }

        return ((int)response.StatusCode, accepted);

    }

    //------------------------------
    // this method asks the gateway which devices lose their path when the given relays are down
    // returns the MAC addresses that can no longer reach the gateway
    public async Task<List<string>> GetCutOffDevicesAsync(IReadOnlyCollection<string> downRelays, CancellationToken ct)
    {

        string joined = Uri.EscapeDataString(string.Join(",", downRelays));
        ReachabilityDto? dto = await this.Client.GetFromJsonAsync<ReachabilityDto>($"/api/topology/reachability?without={joined}", ct);
        return dto?.UnreachableIds ?? new List<string>();

    }

    #endregion
}
//------------------------------EOF------------------------------\\
