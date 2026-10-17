namespace SmartX.Core.Commands;

/// <summary>
/// represents one manual override command that can hold several device changes
/// </summary>
public class CommandEntry
{
    #region Properties

    public long Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public DateTime IssuedUtc { get; set; }
    public List<DeviceChange> Changes { get; set; } = new();

    #endregion

    #region Constructors

    // initialises a new command entry instance
    public CommandEntry()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\
