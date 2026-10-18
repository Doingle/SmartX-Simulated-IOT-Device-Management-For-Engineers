namespace SmartX.Interface.Contracts;

// client dto representing a single actuator state change inside a command request
public class CommandChangeRequestDto
{
    public string MacAddress { get; set; } = string.Empty;
    public double? State { get; set; }
}

// client dto representing a request to issue an override command
public class CommandRequestDto
{
    public string? Label { get; set; }
    public List<CommandChangeRequestDto> Changes { get; set; } = new();
}

// client dto representing a single device state change within an issued command
public class CommandChangeDto
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public double? PreviousState { get; set; }
    public double? NewState { get; set; }
    public string PreviousLabel { get; set; } = string.Empty;
    public string NewLabel { get; set; } = string.Empty;
}

// client dto representing an issued or recorded override command
public class CommandDto
{
    public long Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public DateTime IssuedUtc { get; set; }
    public bool IsUndone { get; set; }
    public DateTime? UndoneUtc { get; set; }
    public List<CommandChangeDto> Changes { get; set; } = new();
}

// client dto representing the command history stack and recently undone commands
public class CommandHistoryDto
{
    public int StackDepth { get; set; }
    public List<CommandDto> UndoStack { get; set; } = new();
    public List<CommandDto> RecentlyUndone { get; set; } = new();
}
//------------------------------EOF------------------------------\\