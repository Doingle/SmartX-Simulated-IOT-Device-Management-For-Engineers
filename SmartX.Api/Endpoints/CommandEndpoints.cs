namespace SmartX.Api.Endpoints;

using SmartX.Api.Contracts;
using SmartX.Api.Realtime;
using SmartX.Api.Services;
using SmartX.Core.Devices;

/// <summary>
/// provides extension methods for mapping command and override HTTP endpoints
/// </summary>
public static class CommandEndpoints
{
    #region Methods

    //------------------------------
    // this method maps command and device override HTTP endpoint routes to the web application
    public static IEndpointRouteBuilder MapCommandEndpoints(this IEndpointRouteBuilder app)
    {

        // POST /api/commands
        app.MapPost("/api/commands", async (CommandRequestDto request, ICommandService service, LiveNotifier notifier, CancellationToken ct) =>
        {
            CommandResult result = await service.IssueAsync(request, ct);
            if (result.Command == null || !string.IsNullOrEmpty(result.Error))
            {
                return Results.BadRequest(new { error = result.Error });
            }

            await notifier.PublishCommandAsync(result.Command.Label, false);
            return Results.Created($"/api/commands/{result.Command.Id}", result.Command);
        });

        // POST /api/commands/undo
        app.MapPost("/api/commands/undo", async (ICommandService service, LiveNotifier notifier, CancellationToken ct) =>
        {
            CommandDto? command = await service.UndoAsync(ct);
            if (command == null)
            {
                return Results.Conflict(new { error = "there is no command to undo" });
            }

            await notifier.PublishCommandAsync(command.Label, true);
            return Results.Ok(command);
        });

        // GET /api/commands/history
        app.MapGet("/api/commands/history", async (int? take, ICommandService service, CancellationToken ct) =>
        {
            int limit = take.HasValue ? Math.Min(Math.Max(1, take.Value), 50) : 20;
            CommandHistoryDto history = await service.GetHistoryAsync(limit, ct);
            return Results.Ok(history);
        });

        // GET /api/devices/overrides
        app.MapGet("/api/devices/overrides", (DeviceRegistry registry) =>
        {
            // this method reads all registered overrides; devices poll this on every tick, a missing MAC means automatic
            List<DeviceOverrideDto> overrides = registry.ReadAll(d => new DeviceOverrideDto
            {
                MacAddress = d.MacAddress,
                OverrideState = d.OverrideState
            });

            List<DeviceOverrideDto> activeOverrides = new List<DeviceOverrideDto>();
            for (int i = 0; i < overrides.Count; i++)
            {
                if (overrides[i].OverrideState.HasValue)
                {
                    activeOverrides.Add(overrides[i]);
                }
            }

            return Results.Ok(activeOverrides);
        });

        return app;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
