namespace SmartX.Api.Data.Entities;

/// <summary>
/// entity representing a location node record in the database
/// </summary>
public class LocationNodeEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public LocationNodeEntity? Parent { get; set; }
    public ICollection<LocationNodeEntity> Children { get; set; } = new List<LocationNodeEntity>();
}
