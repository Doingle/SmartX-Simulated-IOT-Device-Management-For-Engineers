namespace SmartX.Interface.Services;

using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SmartX.Interface.Configuration;
using SmartX.Interface.Contracts;

/// <summary>
/// strongly typed client handling all HTTP communication with the Smart-X API
/// </summary>
public class SmartXApiClient
{
    #region Fields

    private static readonly HttpClient Client = new HttpClient
    {
        BaseAddress = new Uri(ApiSettings.BaseUrl),
        Timeout = Timeout.InfiniteTimeSpan
    };

    #endregion

    #region Constructors

    // initialises a new SmartXApiClient instance
    public SmartXApiClient()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method fetches all location nodes from the API
    // returns a list of LocationDto objects
    public async Task<List<LocationDto>> GetLocationsAsync(CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync("/api/locations", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            List<LocationDto>? result = await response.Content.ReadFromJsonAsync<List<LocationDto>>(cancellationToken: reqCt);
            return result ?? new List<LocationDto>();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method posts a new location node to the API
    // returns the created LocationDto
    public async Task<LocationDto> CreateLocationAsync(LocationCreateDto dto, CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.PostAsJsonAsync("/api/locations", dto, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            LocationDto? result = await response.Content.ReadFromJsonAsync<LocationDto>(cancellationToken: reqCt);
            return result ?? throw new SmartXApiException("failed to deserialize location response");
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches all registered sensors from the API
    // returns a list of SensorDto objects
    public async Task<List<SensorDto>> GetSensorsAsync(CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync("/api/sensors", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            List<SensorDto>? result = await response.Content.ReadFromJsonAsync<List<SensorDto>>(cancellationToken: reqCt);
            return result ?? new List<SensorDto>();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches a single sensor by ID from the API
    // returns the SensorDto details
    public async Task<SensorDto> GetSensorByIdAsync(Guid id, CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync($"/api/sensors/{id}", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            SensorDto? result = await response.Content.ReadFromJsonAsync<SensorDto>(cancellationToken: reqCt);
            return result ?? throw new SmartXApiException("sensor details missing");
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method registers a new sensor profile via the API
    // returns the created SensorDto
    public async Task<SensorDto> RegisterSensorAsync(SensorRegistrationDto dto, CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.PostAsJsonAsync("/api/sensors", dto, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            SensorDto? result = await response.Content.ReadFromJsonAsync<SensorDto>(cancellationToken: reqCt);
            return result ?? throw new SmartXApiException("failed to deserialize sensor registration response");
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches historical telemetry readings for a sensor
    // returns a list of TelemetryReadingDto objects
    public async Task<List<TelemetryReadingDto>> GetTelemetryHistoryAsync(Guid sensorId, int take = 200, CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync($"/api/telemetry/{sensorId}/history?take={take}", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            List<TelemetryReadingDto>? result = await response.Content.ReadFromJsonAsync<List<TelemetryReadingDto>>(cancellationToken: reqCt);
            return result ?? new List<TelemetryReadingDto>();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method uploads a file attachment for a sensor via multipart form data with mapped content type
    // returns the created AttachmentDto
    public async Task<AttachmentDto> UploadAttachmentAsync(Guid sensorId, string filePath, CancellationToken ct = default)
    {

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("attachment file not found", filePath);
        }

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            using MultipartFormDataContent content = new MultipartFormDataContent();
            using FileStream stream = File.OpenRead(filePath);
            using StreamContent fileContent = new StreamContent(stream);

            string mimeType = ResolveMimeType(filePath);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);
            content.Add(fileContent, "file", Path.GetFileName(filePath));

            HttpResponseMessage response = await Client.PostAsync($"/api/sensors/{sensorId}/attachments", content, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            AttachmentDto? result = await response.Content.ReadFromJsonAsync<AttachmentDto>(cancellationToken: reqCt);
            return result ?? throw new SmartXApiException("failed to deserialize attachment upload response");
        }, ApiSettings.FileUploadTimeoutSeconds, true, ct);

    }

    //------------------------------
    // this method retrieves all file attachments for a given sensor
    // returns a list of AttachmentDto objects
    public async Task<List<AttachmentDto>> GetAttachmentsAsync(Guid sensorId, CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync($"/api/sensors/{sensorId}/attachments", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            List<AttachmentDto>? result = await response.Content.ReadFromJsonAsync<List<AttachmentDto>>(cancellationToken: reqCt);
            return result ?? new List<AttachmentDto>();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method downloads a file attachment payload from the API and streams it to a destination file
    public async Task DownloadAttachmentAsync(Guid sensorId, int attachmentId, string destinationFilePath, CancellationToken ct = default)
    {

        await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync($"/api/sensors/{sensorId}/attachments/{attachmentId}/content", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);

            using (FileStream fs = new FileStream(destinationFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await response.Content.CopyToAsync(fs, reqCt);
            }
        }, ApiSettings.FileUploadTimeoutSeconds, true, ct);

    }

    //------------------------------
    // this method fetches live devices from the stream endpoint with optional filters
    // returns a list of DeviceStreamDto objects
    public async Task<List<DeviceStreamDto>> GetStreamDevicesAsync(int? category, string? alertFilter, string? query, CancellationToken ct = default)
    {

        List<string> queryParams = new List<string>();
        if (category.HasValue)
        {
            queryParams.Add($"category={category.Value}");
        }

        if (!string.IsNullOrWhiteSpace(alertFilter))
        {
            queryParams.Add($"alert={Uri.EscapeDataString(alertFilter.Trim())}");
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            queryParams.Add($"q={Uri.EscapeDataString(query.Trim())}");
        }

        string uri = queryParams.Count > 0
            ? $"/api/stream/devices?{string.Join("&", queryParams)}"
            : "/api/stream/devices";

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync(uri, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            List<DeviceStreamDto>? result = await response.Content.ReadFromJsonAsync<List<DeviceStreamDto>>(cancellationToken: reqCt);
            return result ?? new List<DeviceStreamDto>();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches the ingestion queue and alert counters
    // returns the StreamStatusDto
    public async Task<StreamStatusDto> GetStreamStatusAsync(CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync("/api/stream/status", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            StreamStatusDto? result = await response.Content.ReadFromJsonAsync<StreamStatusDto>(cancellationToken: reqCt);
            return result ?? new StreamStatusDto();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches processed packets newer than a sequence number
    // returns a list of FeedEntryDto objects oldest first
    public async Task<List<FeedEntryDto>> GetStreamFeedAsync(long afterSequence, int take, CancellationToken ct = default)
    {

        string uri = $"/api/stream/feed?after={afterSequence}&take={take}";
        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync(uri, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            List<FeedEntryDto>? result = await response.Content.ReadFromJsonAsync<List<FeedEntryDto>>(cancellationToken: reqCt);
            return result ?? new List<FeedEntryDto>();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method sends an override command to the API
    // returns the created CommandDto
    public async Task<CommandDto> IssueCommandAsync(CommandRequestDto request, CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.PostAsJsonAsync("/api/commands", request, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            CommandDto? result = await response.Content.ReadFromJsonAsync<CommandDto>(cancellationToken: reqCt);
            return result ?? throw new SmartXApiException("failed to deserialize command response");
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method asks the API to undo the newest command
    // returns the undone CommandDto or null when there was nothing to undo
    public async Task<CommandDto?> UndoLastCommandAsync(CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            try
            {
                HttpResponseMessage response = await Client.PostAsJsonAsync("/api/commands/undo", new { }, reqCt);
                await EnsureSuccessResponseAsync(response, reqCt);
                return await response.Content.ReadFromJsonAsync<CommandDto>(cancellationToken: reqCt);
            }
            catch (SmartXApiException ex) when (ex.StatusCode == 409)
            {
                return null;
            }
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches the undo stack and recently undone commands
    // returns the CommandHistoryDto
    public async Task<CommandHistoryDto> GetCommandHistoryAsync(int take = 15, CancellationToken ct = default)
    {

        string uri = $"/api/commands/history?take={take}";
        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync(uri, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            CommandHistoryDto? result = await response.Content.ReadFromJsonAsync<CommandHistoryDto>(cancellationToken: reqCt);
            return result ?? new CommandHistoryDto();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches timeline points for a sensor newer than an optional timestamp
    // returns the points oldest first
    public async Task<List<TimelinePointDto>> GetTimelineAsync(Guid sensorId, DateTime? afterUtc, int take = 200, CancellationToken ct = default)
    {

        string uri = $"/api/telemetry/{sensorId}/timeline?take={take}";
        if (afterUtc.HasValue)
        {
            string encoded = Uri.EscapeDataString(afterUtc.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
            uri += $"&after={encoded}";
        }

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            try
            {
                HttpResponseMessage response = await Client.GetAsync(uri, reqCt);
                await EnsureSuccessResponseAsync(response, reqCt);
                List<TimelinePointDto>? result = await response.Content.ReadFromJsonAsync<List<TimelinePointDto>>(cancellationToken: reqCt);
                return result ?? new List<TimelinePointDto>();
            }
            catch (SmartXApiException ex) when (ex.StatusCode == 404)
            {
                return new List<TimelinePointDto>();
            }
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method reports a search to the action engine
    // returns the logged search details
    public async Task<SearchLoggedDto> LogSearchAsync(string query, CancellationToken ct = default)
    {

        SearchLogRequestDto request = new SearchLogRequestDto { Query = query };
        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.PostAsJsonAsync("/api/insights/searches", request, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            SearchLoggedDto? result = await response.Content.ReadFromJsonAsync<SearchLoggedDto>(cancellationToken: reqCt);
            return result ?? new SearchLoggedDto();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches suggested actions and automated insights
    // returns the InsightsResponseDto
    public async Task<InsightsResponseDto> GetInsightsAsync(CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync("/api/insights/suggestions", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            InsightsResponseDto? result = await response.Content.ReadFromJsonAsync<InsightsResponseDto>(cancellationToken: reqCt);
            return result ?? new InsightsResponseDto();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method fetches the live mesh topology with the routing tree and reachability
    // returns the TopologyDto
    public async Task<TopologyDto> GetTopologyAsync(CancellationToken ct = default)
    {

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync("/api/topology", reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            TopologyDto? result = await response.Content.ReadFromJsonAsync<TopologyDto>(cancellationToken: reqCt);
            return result ?? new TopologyDto();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method tracks the route of one node by MAC address, sensor id or name
    // returns the RouteDto or null when no node matches
    public async Task<RouteDto?> GetRouteAsync(string nodeQuery, CancellationToken ct = default)
    {

        string escaped = Uri.EscapeDataString(nodeQuery.Trim());
        try
        {
            return await ExecuteWithTimeoutAsync(async reqCt =>
            {
                HttpResponseMessage response = await Client.GetAsync($"/api/topology/route/{escaped}", reqCt);
                await EnsureSuccessResponseAsync(response, reqCt);
                return await response.Content.ReadFromJsonAsync<RouteDto>(cancellationToken: reqCt);
            }, ApiSettings.DefaultTimeoutSeconds, false, ct);
        }
        catch (SmartXApiException ex) when (ex.StatusCode == 404)
        {
            return null;
        }

    }

    //------------------------------
    // this method reads which nodes the gateway can reach, optionally with some nodes removed
    // returns the ReachabilityDto
    public async Task<ReachabilityDto> GetReachabilityAsync(IReadOnlyCollection<string>? without, CancellationToken ct = default)
    {

        string url = "/api/topology/reachability";
        if (without != null && without.Count > 0)
        {
            url += "?without=" + Uri.EscapeDataString(string.Join(",", without));
        }

        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync(url, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            ReachabilityDto? result = await response.Content.ReadFromJsonAsync<ReachabilityDto>(cancellationToken: reqCt);
            return result ?? new ReachabilityDto();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this method runs a time range query on the history tree for one sensor
    // returns the HistoryDto
    public async Task<HistoryDto> GetHistoryRangeAsync(Guid sensorId, DateTime? fromUtc, DateTime? toUtc, int take, CancellationToken ct = default)
    {

        List<string> queryParts = new List<string> { $"take={take}" };
        if (fromUtc.HasValue)
        {
            string fromText = Uri.EscapeDataString(fromUtc.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
            queryParts.Add($"from={fromText}");
        }
        if (toUtc.HasValue)
        {
            string toText = Uri.EscapeDataString(toUtc.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
            queryParts.Add($"to={toText}");
        }

        string url = $"/api/telemetry/{sensorId}/range?{string.Join("&", queryParts)}";
        return await ExecuteWithTimeoutAsync(async reqCt =>
        {
            HttpResponseMessage response = await Client.GetAsync(url, reqCt);
            await EnsureSuccessResponseAsync(response, reqCt);
            HistoryDto? result = await response.Content.ReadFromJsonAsync<HistoryDto>(cancellationToken: reqCt);
            return result ?? new HistoryDto();
        }, ApiSettings.DefaultTimeoutSeconds, false, ct);

    }

    //------------------------------
    // this helper method executes an HTTP action with a per-request cancellation timeout
    // returns the operation result task
    private static async Task<T> ExecuteWithTimeoutAsync<T>(Func<CancellationToken, Task<T>> action, int timeoutSeconds, bool isUpload, CancellationToken callerCt)
    {

        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(callerCt);
        cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            return await action(cts.Token);
        }
        catch (OperationCanceledException) when (!callerCt.IsCancellationRequested)
        {
            if (isUpload)
            {
                throw new SmartXApiException("the upload timed out, check the api is running and try a smaller file");
            }

            throw new SmartXApiException("the request timed out, check the api is running");
        }

    }

    //------------------------------
    // this helper method executes a void HTTP action with a per-request cancellation timeout
    //  returns a task representing the operation
    private static async Task ExecuteWithTimeoutAsync(Func<CancellationToken, Task> action, int timeoutSeconds, bool isUpload, CancellationToken callerCt)
    {

        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(callerCt);
        cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            await action(cts.Token);
        }
        catch (OperationCanceledException) when (!callerCt.IsCancellationRequested)
        {
            if (isUpload)
            {
                throw new SmartXApiException("the upload timed out, check the api is running and try a smaller file");
            }

            throw new SmartXApiException("the request timed out, check the api is running");
        }

    }

    //------------------------------
    // this method checks HTTP response status and extracts error details if non success
    private static async Task EnsureSuccessResponseAsync(HttpResponseMessage response, CancellationToken ct)
    {

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string errorMessage = $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}";
        string? errorField = null;
        string? mediaType = response.Content.Headers.ContentType?.MediaType;

        if (mediaType != null && (mediaType.Equals("application/json", StringComparison.OrdinalIgnoreCase) || mediaType.Equals("application/problem+json", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                string content = await response.Content.ReadAsStringAsync(ct);
                using JsonDocument doc = JsonDocument.Parse(content);
                if (doc.RootElement.TryGetProperty("detail", out JsonElement detailElem))
                {
                    errorMessage = detailElem.GetString() ?? errorMessage;
                }
                else if (doc.RootElement.TryGetProperty("error", out JsonElement errorElem))
                {
                    errorMessage = errorElem.GetString() ?? errorMessage;
                }

                if (doc.RootElement.TryGetProperty("field", out JsonElement fieldElem) && fieldElem.ValueKind == JsonValueKind.String)
                {
                    errorField = fieldElem.GetString();
                }
            }
            // this catch block retains fallback error message if json body parsing fails
            catch
            {
                
            }
        }

        throw new SmartXApiException(errorMessage, (int)response.StatusCode, errorField);

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method maps a file extension to a MIME content type string
    // returns the MIME content type string
    private static string ResolveMimeType(string filePath)
    {

        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        switch (ext)
        {
            case ".txt":
            case ".log":
            case ".cfg":
            case ".ini":
                return "text/plain";

            case ".json":
                return "application/json";

            case ".yaml":
            case ".yml":
                return "application/yaml";

            case ".png":
                return "image/png";

            case ".jpg":
            case ".jpeg":
                return "image/jpeg";

            case ".pdf":
                return "application/pdf";

            default:
                return "application/octet-stream";
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\