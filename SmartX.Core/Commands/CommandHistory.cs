namespace SmartX.Core.Commands;

/// <summary>
/// keeps issued override commands on a stack so the newest command is undone first
/// </summary>
public class CommandHistory
{
    #region Fields

    private readonly Stack<CommandEntry> Commands = new Stack<CommandEntry>();
    private readonly object SyncRoot = new object();

    #endregion

    #region Properties

    // count
    public int Count
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.Commands.Count;
            }
        }
    }

    #endregion

    #region Constructors

    // initialises a new command history instance
    public CommandHistory()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method pushes a command entry onto the history stack
    public void Push(CommandEntry entry)
    {

        lock (this.SyncRoot)
        {
            this.Commands.Push(entry);
        }

    }

    //------------------------------
    // this method peeks at the top command entry without removing it
    // returns true when an entry is available
    public bool TryPeek(out CommandEntry entry)
    {

        lock (this.SyncRoot)
        {
            if (this.Commands.TryPeek(out CommandEntry? topEntry))
            {
                entry = topEntry;
                return true;
            }
        }

        entry = null!;
        return false;

    }

    //------------------------------
    // this method pops the most recent command entry from the history stack
    // returns true when an entry was popped
    public bool TryPop(out CommandEntry entry)
    {

        lock (this.SyncRoot)
        {
            if (this.Commands.TryPop(out CommandEntry? topEntry))
            {
                entry = topEntry;
                return true;
            }
        }

        entry = null!;
        return false;

    }

    //------------------------------
    // this method returns a snapshot of the most recently issued commands
    // returns a list of up to take commands starting with the most recent
    public List<CommandEntry> Snapshot(int take)
    {

        List<CommandEntry> snapshot = new List<CommandEntry>();

        lock (this.SyncRoot)
        {
            // this loop enumerates the stack which yields items starting at the most recent push
            foreach (CommandEntry command in this.Commands)
            {
                if (snapshot.Count >= take)
                {
                    break;
                }

                snapshot.Add(command);
            }
        }

        return snapshot;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
