namespace SmartX.Core.Collections;

/// <summary>
/// union find structure with path compression and union by rank used by kruskal to detect cycles
/// </summary>
public class DisjointSet<T> where T : notnull
{
    #region Fields

    private readonly IEqualityComparer<T> Comparer;
    private readonly Dictionary<T, T> Parent;
    private readonly Dictionary<T, int> Rank;

    #endregion

    #region Constructors

    // initialises an empty disjoint set with an optional equality comparer
    public DisjointSet(IEqualityComparer<T>? comparer = null)
    {
        this.Comparer = comparer ?? EqualityComparer<T>.Default;
        this.Parent = new Dictionary<T, T>(this.Comparer);
        this.Rank = new Dictionary<T, int>(this.Comparer);
    }

    #endregion

    #region Methods

    //------------------------------
    // this method adds an item as its own singleton set when not already present
    public void Add(T item)
    {

        // this if statement skips items already registered in the disjoint set
        if (this.Parent.ContainsKey(item))
        {
            return;
        }

        this.Parent[item] = item;
        this.Rank[item] = 0;

    }

    //------------------------------
    // this method locates the representative of an item's set and compresses the path on the way
    // returns the root representative
    public T Find(T item)
    {

        if (!this.Parent.TryGetValue(item, out T? next))
        {
            throw new KeyNotFoundException($"item '{item}' is not in the disjoint set");
        }

        T root = item;

        // this loop walks up parent links until reaching a self-parented root
        while (!this.Comparer.Equals(root, next))
        {
            root = next;
            next = this.Parent[root];
        }

        T current = item;

        // this loop points every visited node directly at the root for path compression
        while (!this.Comparer.Equals(current, root))
        {
            T parent = this.Parent[current];
            this.Parent[current] = root;
            current = parent;
        }

        return root;

    }

    //------------------------------
    // this method merges two sets by rank when their representatives differ
    // returns true if the sets were merged and false if they already belonged to the same set
    public bool Union(T a, T b)
    {

        T rootA = this.Find(a);
        T rootB = this.Find(b);

        // this if statement rejects links whose endpoints already share a root to avoid creating a cycle
        if (this.Comparer.Equals(rootA, rootB))
        {
            return false;
        }

        int rankA = this.Rank[rootA];
        int rankB = this.Rank[rootB];

        if (rankA < rankB)
        {
            this.Parent[rootA] = rootB;
        }
        else if (rankA > rankB)
        {
            this.Parent[rootB] = rootA;
        }
        else
        {
            this.Parent[rootB] = rootA;
            this.Rank[rootA] = rankA + 1;
        }

        return true;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

