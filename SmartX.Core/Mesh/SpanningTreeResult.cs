namespace SmartX.Core.Mesh;

/// <summary>
/// minimum spanning tree edges and total cost, with parent links when the tree was grown from a root
/// </summary>
public class SpanningTreeResult
{
    #region Properties

    public string Algorithm { get; set; } = string.Empty;
    public string? RootId { get; set; }
    public List<MeshEdge> Edges { get; set; } = new List<MeshEdge>();
    public Dictionary<string, string> Parent { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, MeshEdge> ParentLink { get; set; } = new Dictionary<string, MeshEdge>(StringComparer.OrdinalIgnoreCase);
    public EnergyCost TotalCost { get; set; } = EnergyCost.Zero;
    public int VerticesReached { get; set; }
    public long HeapSwaps { get; set; }

    #endregion

    #region Constructors

    // initialises an empty spanning tree result
    public SpanningTreeResult()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\

