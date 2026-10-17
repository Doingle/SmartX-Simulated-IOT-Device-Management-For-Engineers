namespace SmartX.Core.Commands;

/// <summary>
/// represents one device override change inside a command
/// </summary>
public class DeviceChange
{
    #region Properties

    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public double? PreviousState { get; set; }
    public double? NewState { get; set; }

    #endregion

    #region Constructors

    // initialises a new device change instance
    public DeviceChange()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\
