namespace SmartX.Api.Services;

using SmartX.Api.Contracts;

/// <summary>
/// describes the outcome of issuing an override command
/// </summary>
public class CommandResult
{
    #region Properties

    public CommandDto? Command { get; set; }
    public string? Error { get; set; }

    #endregion

    #region Methods

    //------------------------------
    // this method creates a successful command result
    // returns a successful CommandResult containing the command
    public static CommandResult Ok(CommandDto command)
    {

        return new CommandResult
        {
            Command = command
        };

    }

    //------------------------------
    // this method creates a failed command result with an error message
    // returns a failed CommandResult containing the error
    public static CommandResult Fail(string error)
    {

        return new CommandResult
        {
            Error = error
        };

    }

    #endregion
}
//------------------------------EOF------------------------------\\
