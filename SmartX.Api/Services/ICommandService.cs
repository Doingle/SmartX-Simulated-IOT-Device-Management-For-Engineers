namespace SmartX.Api.Services;

using SmartX.Api.Contracts;

/// <summary>
/// service contract for issuing and undoing device override commands
/// </summary>
public interface ICommandService
{
    //------------------------------
    // this method validates and applies an override command then pushes it on the undo stack
    Task<CommandResult> IssueAsync(CommandRequestDto request, CancellationToken ct = default);

    //------------------------------
    // this method undoes the newest command on the stack
    Task<CommandDto?> UndoAsync(CancellationToken ct = default);

    //------------------------------
    // this method reads the undo stack and the most recently undone commands
    Task<CommandHistoryDto> GetHistoryAsync(int take, CancellationToken ct = default);
}
//------------------------------EOF------------------------------\\
