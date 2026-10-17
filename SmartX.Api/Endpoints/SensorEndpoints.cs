namespace SmartX.Api.Endpoints;

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Services;
using SmartX.Core.Devices;
using SmartX.Core.Validation;

/// <summary>
/// provides extension methods for mapping sensor registration and retrieval HTTP endpoints
/// </summary>
public static class SensorEndpoints
{
    #region Fields

    // this regex matches a MAC address format
    private static readonly Regex MacRegex = new Regex(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$", RegexOptions.Compiled);

    #endregion

    #region Methods

    //------------------------------
    // this method maps sensor HTTP endpoint routes to the web application
    public static IEndpointRouteBuilder MapSensorEndpoints(this IEndpointRouteBuilder app)
    {

        // creates a route group for sensor endpoints
        RouteGroupBuilder group = app.MapGroup("/api/sensors");

        // GET /api/sensors
        group.MapGet("/", async (SmartXDbContext dbContext, ILocationTreeService treeService, ISimulationClock clock, CancellationToken ct) =>
        {
            List<SensorEntity> entities = await dbContext.Sensors.AsNoTracking().ToListAsync(ct);
            List<SensorDto> dtos = new List<SensorDto>();

            DateTime cutoff = clock.CurrentUtc.AddSeconds(-3 * clock.IntervalSeconds);

            for (int i = 0; i < entities.Count; i++)
            {
                SensorEntity entity = entities[i];
                string path = await treeService.GetLocationPathAsync(entity.LocationNodeId, ct);
                bool isConnected = entity.LastSeenUtc.HasValue && entity.LastSeenUtc.Value >= cutoff;

                // creates a DTO for each sensor entity
                dtos.Add(new SensorDto
                {
                    Id = entity.Id,
                    MacAddress = entity.MacAddress,
                    DisplayName = entity.DisplayName,
                    Category = entity.Category,
                    ValueKind = entity.ValueKind,
                    Unit = entity.Unit,
                    LocationNodeId = entity.LocationNodeId,
                    LocationPath = path,
                    LastSeenUtc = entity.LastSeenUtc,
                    IsConnected = isConnected
                });
            }

            return Results.Ok(dtos);
        });

        // GET /api/sensors/{id}
        group.MapGet("/{id:guid}", async (Guid id, SmartXDbContext dbContext, ILocationTreeService treeService, ISimulationClock clock, CancellationToken ct) =>
        {
            // retrieves a sensor entity by its ID 
            SensorEntity? entity = await dbContext.Sensors.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
            if (entity == null)
            {
                return Results.NotFound();
            }

            string path = await treeService.GetLocationPathAsync(entity.LocationNodeId, ct);
            DateTime cutoff = clock.CurrentUtc.AddSeconds(-3 * clock.IntervalSeconds);
            bool isConnected = entity.LastSeenUtc.HasValue && entity.LastSeenUtc.Value >= cutoff;

            // creates a DTO to return sensor information
            SensorDto dto = new SensorDto
            {
                Id = entity.Id,
                MacAddress = entity.MacAddress,
                DisplayName = entity.DisplayName,
                Category = entity.Category,
                ValueKind = entity.ValueKind,
                Unit = entity.Unit,
                LocationNodeId = entity.LocationNodeId,
                LocationPath = path,
                LastSeenUtc = entity.LastSeenUtc,
                IsConnected = isConnected
            };

            return Results.Ok(dto);
        });

        // POST /api/sensors
        group.MapPost("/", async (SensorRegistrationDto dto, SmartXDbContext dbContext, ILocationTreeService treeService, DeviceRegistry registry, CancellationToken ct) =>
        {
            // this if statement validates the MAC address matches the format and if not returns a bad req
            if (string.IsNullOrWhiteSpace(dto.MacAddress) || !MacRegex.IsMatch(dto.MacAddress))
            {
                return Results.BadRequest(new { error = "invalid MAC address format" });
            }

            // this if statement validates the display name is not empty and if so returns a bad req
            if (string.IsNullOrWhiteSpace(dto.DisplayName))
            {
                return Results.BadRequest(new { error = "display name cannot be empty" });
            }

            // this if statement validates the MAC address is a non duplicate
            bool macExists = await dbContext.Sensors.AnyAsync(s => s.MacAddress == dto.MacAddress, ct);
            if (macExists)
            {
                return Results.BadRequest(new { error = "duplicate MAC address" });
            }

            // this if statement checks the location node exists and chains to a facility root, if not returns a bad req
            LocationNode? domainNode = await treeService.GetDomainLocationNodeAsync(dto.LocationNodeId, ct);
            if (domainNode == null || !LocationValidator.IsValidChainToRoot(domainNode))
            {
                return Results.BadRequest(new { error = "location node does not chain to a valid facility root" });
            }

            // creates a new sensor entity
            SensorEntity entity = new SensorEntity
            {
                Id = Guid.NewGuid(),
                MacAddress = dto.MacAddress,
                DisplayName = dto.DisplayName,
                Category = dto.Category,
                ValueKind = dto.ValueKind,
                Unit = dto.Unit,
                LocationNodeId = dto.LocationNodeId,
                LastSeenUtc = null
            };

            dbContext.Sensors.Add(entity);
            await dbContext.SaveChangesAsync(ct);

            string path = LocationValidator.BuildPath(domainNode);

            // this registers the new sensor in the live registry so its packets are accepted straight away
            registry.Register(new DeviceState
            {
                SensorId = entity.Id,
                MacAddress = entity.MacAddress,
                DisplayName = entity.DisplayName,
                Category = entity.Category,
                ValueKind = entity.ValueKind,
                Unit = entity.Unit,
                LocationNodeId = entity.LocationNodeId,
                LocationPath = path
            });

            SensorDto responseDto = new SensorDto
            {
                Id = entity.Id,
                MacAddress = entity.MacAddress,
                DisplayName = entity.DisplayName,
                Category = entity.Category,
                ValueKind = entity.ValueKind,
                Unit = entity.Unit,
                LocationNodeId = entity.LocationNodeId,
                LocationPath = path,
                LastSeenUtc = null,
                IsConnected = false
            };

            return Results.Created($"/api/sensors/{entity.Id}", responseDto);
        });

        return app;

    }

    #endregion
}
//------------------------------EOF------------------------------\\