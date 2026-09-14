namespace SmartX.Api.Services;

using SmartX.Api.Contracts;
using SmartX.Core.Devices;

/// <summary>
/// service interface for location tree operations and validation
/// </summary>
public interface ILocationTreeService
{
    //------------------------------
    // this method retrieves all location nodes as flat DTOs
    Task<List<LocationDto>> GetAllLocationsAsync(CancellationToken ct = default);

    //------------------------------
    // this method creates a new location node
    Task<LocationDto?> CreateLocationAsync(LocationCreateDto dto, CancellationToken ct = default);

    //------------------------------
    // this method builds a full domain LocationNode hierarchy for a target node ID
    Task<LocationNode?> GetDomainLocationNodeAsync(int locationNodeId, CancellationToken ct = default);

    //------------------------------
    // this method constructs the full slash delimited location path string for a location node ID
    Task<string> GetLocationPathAsync(int locationNodeId, CancellationToken ct = default);
}
//------------------------------EOF------------------------------\\