namespace SmartX.Core.Analysis;

/// <summary>
/// represents one suggested action ranked by the pattern analyser
/// </summary>
public class PatternSuggestion
{
    #region Properties

    public string Token { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public double Score { get; set; }
    public int SupportCount { get; set; }
    public int ContextOccurrences { get; set; }
    public string BasedOnToken { get; set; } = string.Empty;
    public string BasedOnLabel { get; set; } = string.Empty;

    public double Confidence
    {
        get
        {
            return this.ContextOccurrences == 0 ? 0 : (double)this.SupportCount / this.ContextOccurrences;
        }
    }

    #endregion

    #region Constructors

    // initialises a new pattern suggestion instance
    public PatternSuggestion()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\
