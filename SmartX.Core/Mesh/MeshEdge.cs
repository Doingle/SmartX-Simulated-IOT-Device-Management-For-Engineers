namespace SmartX.Core.Mesh;

/// <summary>
/// one undirected wireless link between two mesh nodes with its packet energy cost
/// </summary>
public class MeshEdge
{
    #region Properties

    public string FromId { get; }
    public string ToId { get; }
    public double DistanceMetres { get; }
    public double LinkQuality { get; }
    public EnergyCost Cost { get; }

    #endregion

    #region Constructors

    // initialises a new link between two nodes
    public MeshEdge(string fromId, string toId, double distanceMetres, double linkQuality, EnergyCost cost)
    {
        this.FromId = fromId;
        this.ToId = toId;
        this.DistanceMetres = distanceMetres;
        this.LinkQuality = linkQuality;
        this.Cost = cost;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method finds the node on the far side of the link
    // returns the other end id
    public string OtherEnd(string id)
    {

        return string.Equals(id, this.FromId, StringComparison.OrdinalIgnoreCase) ? this.ToId : this.FromId;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

