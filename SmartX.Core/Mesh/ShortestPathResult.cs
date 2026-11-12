namespace SmartX.Core.Mesh;

/// <summary>
/// cheapest known cost from one node to every other node with the links that achieve it
/// </summary>
public class ShortestPathResult
{
    #region Properties

    public string SourceId { get; set; } = string.Empty;
    public Dictionary<string, EnergyCost> Distance { get; set; } = new Dictionary<string, EnergyCost>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Parent { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MeshEdge> ParentLink { get; set; } = new Dictionary<string, MeshEdge>(StringComparer.OrdinalIgnoreCase);
    public long HeapSwaps { get; set; }

    #endregion

    #region Constructors

    // initialises an empty shortest path result
    public ShortestPathResult()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\

