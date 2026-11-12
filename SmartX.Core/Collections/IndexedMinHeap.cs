namespace SmartX.Core.Collections;

/// <summary>
/// binary min heap that remembers where each item sits so its priority can be lowered in logarithmic time
/// </summary>
public class IndexedMinHeap<TItem, TPriority>
    where TItem : notnull
    where TPriority : IComparable<TPriority>
{
    #region Fields

    private readonly List<TItem> Items = new List<TItem>();
    private readonly List<TPriority> Priorities = new List<TPriority>();
    // the position index is what the built in PriorityQueue lacks: it lets decrease key find an item without a scan
    private readonly Dictionary<TItem, int> Positions;

    #endregion

    #region Properties

    public long SwapCount { get; private set; }

    // count
    public int Count
    {
        get
        {
            return this.Items.Count;
        }
    }

    #endregion

    #region Constructors

    // initialises an empty heap with an optional comparer for the items
    public IndexedMinHeap(IEqualityComparer<TItem>? itemComparer = null)
    {
        this.Positions = new Dictionary<TItem, int>(itemComparer);
    }

    #endregion

    #region Methods

    //------------------------------
    // this method checks whether an item is waiting in the heap
    // returns true when it is
    public bool Contains(TItem item)
    {

        return this.Positions.ContainsKey(item);

    }

    //------------------------------
    // this method adds an item at the bottom and lifts it to its place
    public void Insert(TItem item, TPriority priority)
    {

        if (this.Positions.ContainsKey(item))
        {
            throw new InvalidOperationException("the item is already in the heap");
        }

        this.Items.Add(item);
        this.Priorities.Add(priority);
        this.Positions[item] = this.Items.Count - 1;
        this.SiftUp(this.Items.Count - 1);

    }

    //------------------------------
    // this method lowers an item's priority when a cheaper value is found and lifts it towards the top
    // returns true when the priority was lowered
    public bool TryDecreasePriority(TItem item, TPriority priority)
    {

        // this if statement ignores unknown items and values that are not cheaper
        if (!this.Positions.TryGetValue(item, out int index) || priority.CompareTo(this.Priorities[index]) >= 0)
        {
            return false;
        }

        this.Priorities[index] = priority;
        this.SiftUp(index);
        return true;

    }

    //------------------------------
    // this method removes the cheapest item by moving the last item to the top and sinking it
    // returns true when an item was removed
    public bool TryExtractMin(out TItem item, out TPriority priority)
    {

        if (this.Items.Count == 0)
        {
            item = default!;
            priority = default!;
            return false;
        }

        item = this.Items[0];
        priority = this.Priorities[0];
        int last = this.Items.Count - 1;
        this.Swap(0, last);
        this.Items.RemoveAt(last);
        this.Priorities.RemoveAt(last);
        this.Positions.Remove(item);

        // this if statement restores the heap order unless the heap is now empty
        if (this.Items.Count > 0)
        {
            this.SiftDown(0);
        }

        return true;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method moves an item up while it is cheaper than its parent
    private void SiftUp(int index)
    {

        while (index > 0)
        {
            int parent = (index - 1) / 2;
            if (this.Priorities[index].CompareTo(this.Priorities[parent]) >= 0)
            {
                break;
            }

            this.Swap(index, parent);
            index = parent;
        }

    }

    //------------------------------
    // this helper method moves an item down while a child is cheaper
    private void SiftDown(int index)
    {

        while (true)
        {
            int left = (2 * index) + 1;
            int right = left + 1;
            int smallest = index;

            if (left < this.Items.Count && this.Priorities[left].CompareTo(this.Priorities[smallest]) < 0)
            {
                smallest = left;
            }

            if (right < this.Items.Count && this.Priorities[right].CompareTo(this.Priorities[smallest]) < 0)
            {
                smallest = right;
            }

            if (smallest == index)
            {
                break;
            }

            this.Swap(index, smallest);
            index = smallest;
        }

    }

    //------------------------------
    // this helper method swaps two slots and keeps the position index in step
    private void Swap(int a, int b)
    {

        if (a == b)
        {
            return;
        }

        (this.Items[a], this.Items[b]) = (this.Items[b], this.Items[a]);
        (this.Priorities[a], this.Priorities[b]) = (this.Priorities[b], this.Priorities[a]);
        this.Positions[this.Items[a]] = a;
        this.Positions[this.Items[b]] = b;
        this.SwapCount++;

    }

    #endregion
}
//------------------------------EOF------------------------------\\

