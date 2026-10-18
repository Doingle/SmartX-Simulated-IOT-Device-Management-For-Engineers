namespace SmartX.Api.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SmartX.Api.Contracts;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Core.Analysis;
using SmartX.Core.Commands;
using SmartX.Core.Devices;
using SmartX.Core.Enums;

/// <summary>
/// coordinates issuing and undoing device override commands with database and registry synchronisation
/// </summary>
public class CommandService : ICommandService
{
    #region Fields

    // this gate lets one command or undo run at a time so the stack registry and database never disagree
    private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);

    private readonly SmartXDbContext DbContext;
    private readonly DeviceRegistry Registry;
    private readonly CommandHistory History;
    private readonly InsightsEngine Insights;
    private readonly ILogger<CommandService> Logger;

    #endregion

    #region Constructors

    // initialises a new command service instance
    public CommandService(
        SmartXDbContext dbContext,
        DeviceRegistry registry,
        CommandHistory history,
        InsightsEngine insights,
        ILogger<CommandService> logger)
    {
        this.DbContext = dbContext;
        this.Registry = registry;
        this.History = history;
        this.Insights = insights;
        this.Logger = logger;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method validates and applies an override command then pushes it on the undo stack
    // returns the result containing the issued command or validation error
    public async Task<CommandResult> IssueAsync(CommandRequestDto request, CancellationToken ct = default)
    {

        // this if statement rejects empty commands
        if (request == null || request.Changes == null || request.Changes.Count == 0)
        {
            return CommandResult.Fail("a command needs at least one device change");
        }

        await Gate.WaitAsync(ct);
        try
        {
            HashSet<string> seenMacs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<(DeviceChange Change, Guid SensorId, string Unit)> planned = new List<(DeviceChange Change, Guid SensorId, string Unit)>();

            // this loop validates every change against the live registry before anything is written
            for (int i = 0; i < request.Changes.Count; i++)
            {
                CommandChangeRequestDto requested = request.Changes[i];
                string macAddress = DeviceRegistry.NormaliseMac(requested.MacAddress);

                // this if statement uses the set to reject the same device twice in one command
                if (!seenMacs.Add(macAddress))
                {
                    return CommandResult.Fail("each device may only appear once in a command");
                }

                if (requested.State.HasValue && requested.State.Value != 0 && requested.State.Value != 1)
                {
                    return CommandResult.Fail("state must be 1 for on 0 for off or empty for automatic");
                }

                bool found = this.Registry.TryRead(
                    macAddress,
                    d => (d.SensorId, d.DisplayName, d.IsActuator, d.OverrideState, d.Unit),
                    out (Guid SensorId, string DisplayName, bool IsActuator, double? OverrideState, string Unit) device);

                if (!found)
                {
                    return CommandResult.Fail($"unknown device {macAddress}");
                }

                if (!device.IsActuator)
                {
                    return CommandResult.Fail($"{device.DisplayName} is not an actuator and cannot be overridden");
                }

                planned.Add((new DeviceChange
                {
                    MacAddress = macAddress,
                    DisplayName = device.DisplayName,
                    PreviousState = device.OverrideState,
                    NewState = requested.State
                }, device.SensorId, device.Unit));
            }

            CommandEntity entity = new CommandEntity
            {
                Label = string.IsNullOrWhiteSpace(request.Label) ? BuildLabel(planned) : request.Label.Trim(),
                IssuedUtc = DateTime.UtcNow
            };

            for (int i = 0; i < planned.Count; i++)
            {
                entity.Changes.Add(new CommandChangeEntity
                {
                    SensorId = planned[i].SensorId,
                    MacAddress = planned[i].Change.MacAddress,
                    DisplayName = planned[i].Change.DisplayName,
                    PreviousState = planned[i].Change.PreviousState,
                    NewState = planned[i].Change.NewState,
                    SequenceIndex = i
                });
            }

            // this transaction keeps the command rows and the sensor override columns in step
            await using IDbContextTransaction transaction = await this.DbContext.Database.BeginTransactionAsync(ct);
            this.DbContext.Commands.Add(entity);
            await this.DbContext.SaveChangesAsync(ct);
            for (int i = 0; i < planned.Count; i++)
            {
                Guid sensorId = planned[i].SensorId;
                double? newState = planned[i].Change.NewState;
                await this.DbContext.Sensors
                    .Where(s => s.Id == sensorId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.OverrideState, newState), ct);
            }
            await transaction.CommitAsync(ct);

            // this loop applies the new states to the live registry once the database has accepted them
            for (int i = 0; i < planned.Count; i++)
            {
                double? newState = planned[i].Change.NewState;
                this.Registry.TryUpdate(planned[i].Change.MacAddress, d => d.OverrideState = newState);
            }

            this.History.Push(ToEntry(entity));
            this.Logger.LogInformation("command issued: {Label}", entity.Label);

            // this loop teaches the engine which commands operators choose
            for (int i = 0; i < planned.Count; i++)
            {
                DeviceChange change = planned[i].Change;
                await this.Insights.RecordAsync(new ActionObservation
                {
                    Token = ActionTokens.Command(change.MacAddress, change.NewState),
                    Label = ActionTokens.CommandLabel(change.DisplayName, planned[i].Unit, change.NewState),
                    Kind = ActionEventKind.Command,
                    OccurredUtc = entity.IssuedUtc,
                    MacAddress = change.MacAddress
                }, ct);
            }

            return CommandResult.Ok(this.ToDto(entity));
        }
        finally
        {
            Gate.Release();
        }

    }

    //------------------------------
    // this method pops the newest command and restores each device's previous state
    // returns the undone command or null when the stack is empty
    public async Task<CommandDto?> UndoAsync(CancellationToken ct = default)
    {

        await Gate.WaitAsync(ct);
        try
        {
            // this if statement stops early when there is nothing to undo
            if (!this.History.TryPeek(out CommandEntry entry))
            {
                return null;
            }

            CommandEntity? entity = await this.DbContext.Commands
                .Include(c => c.Changes)
                .FirstOrDefaultAsync(c => c.Id == entry.Id, ct);

            // this if statement pops a ghost entry whose database row was deleted
            if (entity == null)
            {
                this.History.TryPop(out _);
                this.Logger.LogWarning("popped orphaned command {Id} from undo stack", entry.Id);
                return null;
            }

            // sort changes in descending sequence index for reversing
            List<CommandChangeEntity> orderedChanges = entity.Changes.OrderByDescending(c => c.SequenceIndex).ToList();

            // this transaction reverts each sensor's override state and marks the command undone
            // peek then pop means a failed database write leaves the stack untouched
            await using IDbContextTransaction transaction = await this.DbContext.Database.BeginTransactionAsync(ct);
            for (int i = 0; i < orderedChanges.Count; i++)
            {
                CommandChangeEntity change = orderedChanges[i];
                Guid sensorId = change.SensorId;
                double? previousState = change.PreviousState;
                await this.DbContext.Sensors
                    .Where(s => s.Id == sensorId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.OverrideState, previousState), ct);
            }

            entity.IsUndone = true;
            entity.UndoneUtc = DateTime.UtcNow;
            await this.DbContext.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            // this loop applies the restored states to the live registry in reverse order
            for (int i = 0; i < orderedChanges.Count; i++)
            {
                CommandChangeEntity change = orderedChanges[i];
                double? previousState = change.PreviousState;
                this.Registry.TryUpdate(change.MacAddress, d => d.OverrideState = previousState);
            }

            // peek then pop ensures the stack entry is only removed after database and registry succeed
            this.History.TryPop(out _);
            this.Logger.LogInformation("command undone: {Label}", entity.Label);
            return this.ToDto(entity);
        }
        finally
        {
            Gate.Release();
        }

    }

    //------------------------------
    // this method reads the undo stack and the most recently undone commands
    // returns the command history snapshot
    public async Task<CommandHistoryDto> GetHistoryAsync(int take, CancellationToken ct = default)
    {

        List<CommandEntry> snapshot = this.History.Snapshot(take);
        List<CommandDto> undoStack = new List<CommandDto>(snapshot.Count);
        for (int i = 0; i < snapshot.Count; i++)
        {
            undoStack.Add(this.ToDto(snapshot[i]));
        }

        List<CommandEntity> recentlyUndoneEntities = await this.DbContext.Commands
            .AsNoTracking()
            .Include(c => c.Changes)
            .Where(c => c.IsUndone)
            .OrderByDescending(c => c.UndoneUtc)
            .Take(5)
            .ToListAsync(ct);

        List<CommandDto> recentlyUndone = new List<CommandDto>(recentlyUndoneEntities.Count);
        for (int i = 0; i < recentlyUndoneEntities.Count; i++)
        {
            recentlyUndone.Add(this.ToDto(recentlyUndoneEntities[i]));
        }

        return new CommandHistoryDto
        {
            StackDepth = this.History.Count,
            UndoStack = undoStack,
            RecentlyUndone = recentlyUndone
        };

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method turns a numeric override state into words using the device unit
    // returns open or closed for open/closed units, on or off for on/off units and automatic for null
    public static string StateLabel(string unit, double? state)
    {

        if (!state.HasValue)
        {
            return "automatic";
        }

        string[] parts = (unit ?? string.Empty).Split('/');
        // this if statement reads the word pair straight from units such as open/closed or triggered/idle
        if (parts.Length == 2)
        {
            return state.Value >= 0.5 ? parts[0].Trim() : parts[1].Trim();
        }

        return state.Value >= 0.5 ? "on" : "off";

    }

    //------------------------------
    // this helper method maps a stored command into a stack entry
    // returns a new CommandEntry
    public static CommandEntry ToEntry(CommandEntity entity)
    {

        CommandEntry entry = new CommandEntry
        {
            Id = entity.Id,
            Label = entity.Label,
            IssuedUtc = entity.IssuedUtc
        };

        List<CommandChangeEntity> sorted = entity.Changes.OrderBy(c => c.SequenceIndex).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            entry.Changes.Add(new DeviceChange
            {
                MacAddress = sorted[i].MacAddress,
                DisplayName = sorted[i].DisplayName,
                PreviousState = sorted[i].PreviousState,
                NewState = sorted[i].NewState
            });
        }

        return entry;

    }

    //------------------------------
    // this helper method constructs a human readable label describing the changes in a command
    // returns the formatted label string
    private static string BuildLabel(List<(DeviceChange Change, Guid SensorId, string Unit)> planned)
    {

        List<string> parts = new List<string>(planned.Count);
        for (int i = 0; i < planned.Count; i++)
        {
            string state = StateLabel(planned[i].Unit, planned[i].Change.NewState);
            parts.Add($"{planned[i].Change.DisplayName} set to {state}");
        }

        return string.Join("; ", parts);

    }

    //------------------------------
    // this helper method maps a command entity to a DTO
    // returns the mapped CommandDto
    private CommandDto ToDto(CommandEntity entity)
    {

        CommandDto dto = new CommandDto
        {
            Id = entity.Id,
            Label = entity.Label,
            IssuedUtc = entity.IssuedUtc,
            IsUndone = entity.IsUndone,
            UndoneUtc = entity.UndoneUtc
        };

        List<CommandChangeEntity> sorted = entity.Changes.OrderBy(c => c.SequenceIndex).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            CommandChangeEntity change = sorted[i];
            string unit = string.Empty;
            if (this.Registry.TryRead(change.MacAddress, d => d.Unit, out string? readUnit) && readUnit != null)
            {
                unit = readUnit;
            }

            dto.Changes.Add(new CommandChangeDto
            {
                MacAddress = change.MacAddress,
                DisplayName = change.DisplayName,
                PreviousState = change.PreviousState,
                NewState = change.NewState,
                PreviousLabel = StateLabel(unit, change.PreviousState),
                NewLabel = StateLabel(unit, change.NewState)
            });
        }

        return dto;

    }

    //------------------------------
    // this helper method maps a command entry from the undo stack to a DTO
    // returns the mapped CommandDto
    private CommandDto ToDto(CommandEntry entry)
    {

        CommandDto dto = new CommandDto
        {
            Id = entry.Id,
            Label = entry.Label,
            IssuedUtc = entry.IssuedUtc,
            IsUndone = false,
            UndoneUtc = null
        };

        for (int i = 0; i < entry.Changes.Count; i++)
        {
            DeviceChange change = entry.Changes[i];
            string unit = string.Empty;
            if (this.Registry.TryRead(change.MacAddress, d => d.Unit, out string? readUnit) && readUnit != null)
            {
                unit = readUnit;
            }

            dto.Changes.Add(new CommandChangeDto
            {
                MacAddress = change.MacAddress,
                DisplayName = change.DisplayName,
                PreviousState = change.PreviousState,
                NewState = change.NewState,
                PreviousLabel = StateLabel(unit, change.PreviousState),
                NewLabel = StateLabel(unit, change.NewState)
            });
        }

        return dto;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
