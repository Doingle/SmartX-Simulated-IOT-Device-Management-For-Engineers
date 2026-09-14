namespace SmartX.Api.Services;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Core.Devices;
using SmartX.Core.Validation;

/// <summary>
/// service managing location tree data retrieval hierarchy building and recursive validation
/// </summary>
public class LocationTreeService : ILocationTreeService
{
    #region Fields

    private readonly SmartXDbContext DbContext;

    #endregion

    #region Constructors

    // initialises a new instance of LocationTreeService with database context
    public LocationTreeService(SmartXDbContext dbContext)
    {
        this.DbContext = dbContext;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method retrieves all location nodes as flat DTOs
    // returns a list of LocationDto objects
    public async Task<List<LocationDto>> GetAllLocationsAsync(CancellationToken ct = default)
    {
        List<LocationNodeEntity> entities = await this.DbContext.LocationNodes
             //not tracked/ read only
            .AsNoTracking()
            .ToListAsync(ct);

        // converting entities to DTOs
        List<LocationDto> dtos = new List<LocationDto>();
        for (int i = 0; i < entities.Count; i++)
        {
            LocationNodeEntity entity = entities[i];
            dtos.Add(new LocationDto
            {
                Id = entity.Id,
                Name = entity.Name,
                ParentId = entity.ParentId
            });
        }
        return dtos;

    }

    //------------------------------
    // this method creates a new location node after validating parent existence
    //returns the created LocationDto or null if parent invalid
    public async Task<LocationDto?> CreateLocationAsync(LocationCreateDto dto, CancellationToken ct = default)
    {
        // this if statement makes sure the parentid of the location is there, if not return null
        if (dto.ParentId.HasValue)
        {
            bool parentExists = await this.DbContext.LocationNodes
                .AnyAsync(e => e.Id == dto.ParentId.Value, ct);
            if (!parentExists)
            {
                return null;
            }
        }

        LocationNodeEntity entity = new LocationNodeEntity
        {
            Name = dto.Name,
            ParentId = dto.ParentId
        };

        this.DbContext.LocationNodes.Add(entity);
        await this.DbContext.SaveChangesAsync(ct);

        return new LocationDto
        {
            Id = entity.Id,
            Name = entity.Name,
            ParentId = entity.ParentId
        };

    }

    //------------------------------
    // this method builds a full domain LocationNode hierarchy for a target node ID
    // returns the populated LocationNode or null if missing
    public async Task<LocationNode?> GetDomainLocationNodeAsync(int locationNodeId, CancellationToken ct = default)
    {

        List<LocationNodeEntity> allEntities = await this.DbContext.LocationNodes
            .AsNoTracking()
            .ToListAsync(ct);

        Dictionary<int, LocationNode> nodeLookup = new Dictionary<int, LocationNode>();
        for (int i = 0; i < allEntities.Count; i++)
        {
            LocationNodeEntity entity = allEntities[i];
            nodeLookup[entity.Id] = new LocationNode(entity.Id, entity.Name);
        }

        for (int i = 0; i < allEntities.Count; i++)
        {
            LocationNodeEntity entity = allEntities[i];
            LocationNode currentNode = nodeLookup[entity.Id];

            if (entity.ParentId.HasValue && nodeLookup.TryGetValue(entity.ParentId.Value, out LocationNode? parentNode))
            {
                currentNode.Parent = parentNode;
                parentNode.Children.Add(currentNode);
            }
        }

        nodeLookup.TryGetValue(locationNodeId, out LocationNode? targetNode);
        return targetNode;

    }

    //------------------------------
    // this method constructs the full slash delimited location path string using recursive BuildPath
    // returns the formatted location path string
    public async Task<string> GetLocationPathAsync(int locationNodeId, CancellationToken ct = default)
    {

        LocationNode? domainNode = await this.GetDomainLocationNodeAsync(locationNodeId, ct);
        if (domainNode == null)
        {
            return string.Empty;
        }

        return LocationValidator.BuildPath(domainNode);

    }

    #endregion
}
//------------------------------EOF------------------------------\\