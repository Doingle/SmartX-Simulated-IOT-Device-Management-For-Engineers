namespace SmartX.Api.Contracts;

/// <summary>
/// dto pushed over signalr when an alert is raised or cleared
/// </summary>
public class LiveAlertDto
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public bool IsRaised { get; set; }
    public DateTime OccurredUtc { get; set; }
}

/// <summary>
/// dto pushed over signalr when a command is issued or undone
/// </summary>
public class CommandsChangedDto
{
    public string Label { get; set; } = string.Empty;
    public bool Undone { get; set; }
    public DateTime OccurredUtc { get; set; }
}

/// <summary>
/// dto pushed over signalr when the mesh topology version changes
/// </summary>
public class TopologyChangedDto
{
    public int Version { get; set; }
    public int DownCount { get; set; }
    public int IsolatedCount { get; set; }
    public List<string> DownNames { get; set; } = new();
    public List<string> IsolatedNames { get; set; } = new();
}
//------------------------------EOF------------------------------\\

