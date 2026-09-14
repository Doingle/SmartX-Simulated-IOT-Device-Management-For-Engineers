namespace SmartX.Api.Contracts;

/// <summary>
/// dto for creating a new location node
/// </summary>
public class LocationCreateDto
{
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
}

/// <summary>
/// dto representing a location node in flat list responses
/// </summary>
public class LocationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
}
