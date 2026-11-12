namespace SmartX.Interface.Configuration;

/// <summary>
/// configuration settings for API client communication
/// </summary>
public static class ApiSettings
{
    public const string BaseUrl = "http://localhost:5219";
    public const string LiveHubPath = "/hubs/live";
    public const int DefaultTimeoutSeconds = 15;
    public const int FileUploadTimeoutSeconds = 120;
}
//------------------------------EOF------------------------------\\