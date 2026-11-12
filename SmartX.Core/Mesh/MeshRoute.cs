namespace SmartX.Core.Mesh;

/// <summary>
/// ordered hops from a node to the gateway with the energy each hop costs
/// </summary>
public class MeshRoute
{
    #region Properties

    public bool Found { get; set; }
    public List<string> VertexIds { get; set; } = new List<string>();
    public List<MeshEdge> Links { get; set; } = new List<MeshEdge>();
    public EnergyCost TotalCost { get; set; } = EnergyCost.Zero;

    // hop count
    public int HopCount
    {
        get
        {
            return this.Links.Count;
        }
    }

    #endregion

    #region Constructors

    // initialises an empty mesh route
    public MeshRoute()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\

