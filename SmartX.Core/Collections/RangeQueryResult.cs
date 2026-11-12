namespace SmartX.Core.Collections;

/// <summary>
/// holds the entries returned by a tree range query together with how much of the tree was touched
/// </summary>
public class RangeQueryResult<TKey, TValue>
{
    #region Properties

    public List<KeyValuePair<TKey, TValue>> Items { get; } = new List<KeyValuePair<TKey, TValue>>();
    public int NodesVisited { get; set; }
    public int TreeSize { get; set; }
    public int TreeHeight { get; set; }

    #endregion

    #region Constructors

    // initialises an empty range query result
    public RangeQueryResult()
    {
    }

    #endregion
}
//------------------------------EOF------------------------------\\

