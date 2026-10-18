namespace SmartX.Interface.Contracts;

// client dto for requesting that a user search query be logged
public class SearchLogRequestDto
{
    public string Query { get; set; } = string.Empty;
}

// client dto returned after logging a user search query
public class SearchLoggedDto
{
    public string Token { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

// client dto representing a suggested action recommended by the engine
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

// client dto representing an automated problem device insight
public class InsightDto
{
    public string Severity { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
}

// client dto containing generated suggested actions and automated insights
public class InsightsResponseDto
{
    public DateTime GeneratedUtc { get; set; }
    public List<SuggestionDto> SuggestedActions { get; set; } = new();
    public List<InsightDto> AutomatedInsights { get; set; } = new();
}
//------------------------------EOF------------------------------\\