namespace SmartX.Core.Mesh;

using SmartX.Core.Enums;

/// <summary>
/// one node in the warehouse mesh, positioned on the floor plan in metres
/// </summary>
public class MeshVertex
{
    #region Properties

    public string Id { get; }
    public string DisplayName { get; }
    public MeshNodeKind Kind { get; }
    public double X { get; }
    public double Y { get; }
    public string LocationName { get; }
    public double? BatteryPercent { get; set; }

    #endregion

    #region Constructors

    // initialises a new mesh vertex
    public MeshVertex(string id, string displayName, MeshNodeKind kind, double x, double y, string locationName)
    {
        this.Id = id;
        this.DisplayName = displayName;
        this.Kind = kind;
        this.X = x;
        this.Y = y;
        this.LocationName = locationName;
    }

    #endregion
}
//------------------------------EOF------------------------------\\

