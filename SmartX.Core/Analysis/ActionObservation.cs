namespace SmartX.Core.Analysis;

using SmartX.Core.Enums;

/// <summary>
/// represents one search command or alert observed by the action engine
/// </summary>
public class ActionObservation
{
    #region Properties

    public string Token { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public ActionEventKind Kind { get; set; }
    public DateTime OccurredUtc { get; set; }
    public string? MacAddress { get; set; }

    public bool IsUserAction
    {
        get
        {
            return this.Kind != ActionEventKind.Alert;
        }
    }

    #endregion

    #region Constructors

    // initialises a new action observation instance
    public ActionObservation()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\
