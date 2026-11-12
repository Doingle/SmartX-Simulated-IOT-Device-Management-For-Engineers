namespace SmartX.Api.Endpoints;

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Services;
using SmartX.Core.Devices;
using SmartX.Core.Enums;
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
            // this normalises the MAC first so every later check and the stored row use the same upper case form
            string macAddress = DeviceRegistry.NormaliseMac(dto.MacAddress ?? string.Empty);
            string displayName = (dto.DisplayName ?? string.Empty).Trim();
            string unit = (dto.Unit ?? string.Empty).Trim();

            // this if statement validates the MAC address matches the format and if not returns a bad req
            if (string.IsNullOrWhiteSpace(macAddress) || !MacRegex.IsMatch(macAddress))
            {
                return Results.BadRequest(new { error = "mac address must be in the format AA:BB:CC:DD:EE:FF", field = "macAddress" });
            }

            // the registry and the database must agree on one spelling of a MAC, otherwise the registry would silently overwrite a device
            if (registry.ContainsMac(macAddress) || await dbContext.Sensors.AnyAsync(s => s.MacAddress.ToUpper() == macAddress, ct))
            {
                return Results.BadRequest(new { error = "this mac address is already registered", field = "macAddress" });
            }

            // this if statement validates the display name length is between 3 and 60 characters
            if (displayName.Length < 3 || displayName.Length > 60)
            {
                return Results.BadRequest(new { error = "display name must be 3 to 60 characters", field = "displayName" });
            }

            // this if statement validates that no other sensor already uses this display name
            bool nameExists = await dbContext.Sensors.AnyAsync(s => s.DisplayName.ToLower() == displayName.ToLower(), ct);
            if (nameExists)
            {
                return Results.BadRequest(new { error = "another sensor already uses this display name", field = "displayName" });
            }

            // this if statement validates that unit is provided and at most 24 characters
            if (string.IsNullOrWhiteSpace(unit) || unit.Length > 24)
            {
                return Results.BadRequest(new { error = "unit is required and must be at most 24 characters", field = "unit" });
            }

            // this if statement validates the sensor category enum value
            if (!Enum.IsDefined(dto.Category))
            {
                return Results.BadRequest(new { error = "unknown sensor category", field = "category" });
            }

            // this if statement validates the value kind enum value
            if (!Enum.IsDefined(dto.ValueKind))
            {
                return Results.BadRequest(new { error = "unknown value kind", field = "valueKind" });
            }

            // this if statement enforces Bool value kind for actuators
            if (dto.Category == SensorCategory.Actuator && dto.ValueKind != TelemetryValueKind.Bool)
            {
                return Results.BadRequest(new { error = "actuators report on or off so the value kind must be Bool", field = "valueKind" });
            }

            // this if statement enforces Float value kind for network relays
            if (dto.Category == SensorCategory.NetworkRelay && dto.ValueKind != TelemetryValueKind.Float)
            {
                return Results.BadRequest(new { error = "relays report a battery percentage so the value kind must be Float", field = "valueKind" });
            }

            // this if statement checks the location node exists and chains to a facility root, if not returns a bad req
            LocationNode? domainNode = await treeService.GetDomainLocationNodeAsync(dto.LocationNodeId, ct);
            if (domainNode == null || !LocationValidator.IsValidChainToRoot(domainNode))
            {
                return Results.BadRequest(new { error = "location node does not chain to a valid facility root", field = "locationNodeId" });
            }

            // creates a new sensor entity
            SensorEntity entity = new SensorEntity
            {
                Id = Guid.NewGuid(),
                MacAddress = macAddress,
                DisplayName = displayName,
                Category = dto.Category,
                ValueKind = dto.ValueKind,
                Unit = unit,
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