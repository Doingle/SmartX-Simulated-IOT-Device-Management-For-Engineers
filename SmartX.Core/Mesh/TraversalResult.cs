namespace SmartX.Core.Mesh;

/// <summary>
/// result of a breadth first search from one node: visit order, hop counts and the nodes it could not reach
/// </summary>
public class TraversalResult
{
    #region Properties

    public string SourceId { get; set; } = string.Empty;
    public List<string> Order { get; set; } = new List<string>();
    public Dictionary<string, int> HopCount { get; set; } = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Parent { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public List<string> Unreachable { get; set; } = new List<string>();

    #endregion

    #region Constructors

    // initialises an empty traversal result
    public TraversalResult()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\

