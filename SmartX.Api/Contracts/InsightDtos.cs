namespace SmartX.Api.Contracts;

/// <summary>
/// dto for requesting that a user search query be logged
/// </summary>
public class SearchLogRequestDto
{
    public string Query { get; set; } = string.Empty;
}

/// <summary>
/// dto returned after logging a user search query
/// </summary>
public class SearchLoggedDto
{
    public string Token { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

/// <summary>
/// dto representing a suggested action recommended by the engine
/// </summary>
public class SuggestionDto
{
    public string Kind { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string? MacAddress { get; set; }
    public double? ProposedState { get; set; }
    public string? Query { get; set; }
}

/// <summary>
/// dto representing an automated problem device insight
/// </summary>
public class InsightDto
{
    public string Severity { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
}

/// <summary>
/// dto containing generated suggested actions and automated insights
/// </summary>
public class InsightsResponseDto
{
    public DateTime GeneratedUtc { get; set; }
    public List<SuggestionDto> SuggestedActions { get; set; } = new();
    public List<InsightDto> AutomatedInsights { get; set; } = new();
}

/// <summary>
/// dto representing a learned transition pattern between observations
/// </summary>
public class PatternDto
{
    public string From { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public int Count { get; set; }
    public double Confidence { get; set; }
}
