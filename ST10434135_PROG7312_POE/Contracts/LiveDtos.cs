namespace SmartX.Interface.Contracts;

// client dto for a pushed alert state change
public class LiveAlertDto
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public bool IsRaised { get; set; }
    public DateTime OccurredUtc { get; set; }
}

// client dto for a pushed command or undo event
public class CommandsChangedDto
{
    public string Label { get; set; } = string.Empty;
    public bool Undone { get; set; }
    public DateTime OccurredUtc { get; set; }
}

// client dto for a pushed mesh topology change
public class TopologyChangedDto
{
    public int Version { get; set; }
    public int DownCount { get; set; }
    public int IsolatedCount { get; set; }
    public List<string> DownNames { get; set; } = new();
    public List<string> IsolatedNames { get; set; } = new();
}

// client connection state for the signalr push channel
public enum LiveConnectionState
{
    Connecting = 0,
    Connected = 1,
    Reconnecting = 2,
    Disconnected = 3
}
//------------------------------EOF------------------------------\\

