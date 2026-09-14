namespace SmartX.Api.Endpoints;

using SmartX.Api.Contracts;
using SmartX.Api.Services;

/// <summary>
/// provides extension methods for mapping location API endpoints
/// </summary>
public static class LocationEndpoints
{
    #region Methods

    //------------------------------
    // this method maps location HTTP endpoint routes to the web application
    public static IEndpointRouteBuilder MapLocationEndpoints(this IEndpointRouteBuilder app)
    {

        RouteGroupBuilder group = app.MapGroup("/api/locations");

        group.MapGet("/", async (ILocationTreeService treeService, CancellationToken ct) =>
        {
            List<LocationDto> locations = await treeService.GetAllLocationsAsync(ct);
            return Results.Ok(locations);
        });

        group.MapPost("/", async (LocationCreateDto dto, ILocationTreeService treeService, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                return Results.BadRequest(new { error = "location name cannot be empty" });
            }

            LocationDto? created = await treeService.CreateLocationAsync(dto, ct);
            if (created == null)
            {
                return Results.BadRequest(new { error = "parent location ID does not exist" });
            }

            return Results.Created($"/api/locations/{created.Id}", created);
        });

        return app;

    }

    #endregion
}
//------------------------------EOF------------------------------\\