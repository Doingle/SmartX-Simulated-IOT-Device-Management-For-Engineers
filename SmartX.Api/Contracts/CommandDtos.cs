namespace SmartX.Api.Contracts;

/// <summary>
/// dto representing a single actuator state change inside a command request
/// </summary>
public class CommandChangeRequestDto
{
    public string MacAddress { get; set; } = string.Empty;
    public double? State { get; set; }
}

/// <summary>
/// dto representing a request to issue an override command
/// </summary>
public class CommandRequestDto
{
    public string? Label { get; set; }
    public List<CommandChangeRequestDto> Changes { get; set; } = new();
}

/// <summary>
/// dto representing a single device state change within an issued command
/// </summary>
public class CommandChangeDto
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public double? PreviousState { get; set; }
    public double? NewState { get; set; }
    public string PreviousLabel { get; set; } = string.Empty;
    public string NewLabel { get; set; } = string.Empty;
}

/// <summary>
/// dto representing an issued or recorded override command
/// </summary>
public class CommandDto
{
    public long Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public DateTime IssuedUtc { get; set; }
    public bool IsUndone { get; set; }
    public DateTime? UndoneUtc { get; set; }
    public List<CommandChangeDto> Changes { get; set; } = new();
}

/// <summary>
/// dto representing the command history stack and recently undone commands
/// </summary>
public class CommandHistoryDto
{
    public int StackDepth { get; set; }
    public List<CommandDto> UndoStack { get; set; } = new();
    public List<CommandDto> RecentlyUndone { get; set; } = new();
}

/// <summary>
/// dto representing the active override state for a registered device
/// </summary>
public class DeviceOverrideDto
{
    public string MacAddress { get; set; } = string.Empty;
    public double? OverrideState { get; set; }
}
