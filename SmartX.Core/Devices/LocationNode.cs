namespace SmartX.Core.Devices;

/// <summary>
/// represents a hierarchical node within the facility location tree
/// </summary>
public class LocationNode
{
    #region Properties

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public LocationNode? Parent { get; set; }
    public List<LocationNode> Children { get; set; } = new();

    #endregion

    #region Constructors

    // initialises a new location node instance
    public LocationNode()
    {
    }

    // initialises a location node with main properties
    public LocationNode(int id, string name, LocationNode? parent = null)
    {
        this.Id = id;
        this.Name = name;
        this.Parent = parent;
    }

    #endregion
}
//------------------------------EOF------------------------------\\