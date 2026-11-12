namespace SmartX.Core.Collections;

/// <summary>
/// generic self balancing binary search tree that keeps keys ordered and answers range queries in logarithmic time
/// </summary>
public class AvlTree<TKey, TValue>
{
    #region Fields

    private readonly IComparer<TKey> Comparer;
    private Node? Root;

    #endregion

    #region Properties

    public int Count { get; private set; }
    public int RotationCount { get; private set; }

    // height of the whole tree, zero when empty
    public int Height
    {
        get
        {
            return HeightOf(this.Root);
        }
    }

    #endregion

    #region Constructors

    // initialises an empty tree using the default comparer or a supplied one
    public AvlTree(IComparer<TKey>? comparer = null)
    {
        this.Comparer = comparer ?? Comparer<TKey>.Default;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method inserts a key or replaces the value of an existing key and rebalances the path back to the root
    // returns true when a new key was added and false when an existing value was replaced
    public bool AddOrUpdate(TKey key, TValue value)
    {

        bool added;
        this.Root = this.Insert(this.Root, key, value, out added);

        // this if statement only grows the count for new keys because replacements keep the size the same
        if (added)
        {
            this.Count++;
        }

        return added;

    }

    //------------------------------
    // this method looks up a single key by walking down one branch of the tree
    // returns true when the key exists
    public bool TryGetValue(TKey key, out TValue value)
    {

        Node? node = this.Root;

        // this loop goes left or right at each node so only one path from the root is visited
        while (node != null)
        {
            int compare = this.Comparer.Compare(key, node.Key);
            if (compare == 0)
            {
                value = node.Value;
                return true;
            }

            node = compare < 0 ? node.Left : node.Right;
        }

        value = default!;
        return false;

    }

    //------------------------------
    // this method collects every entry whose key lies between the two bounds inclusive in ascending key order
    // returns the entries plus the number of nodes visited so callers can show how little of the tree was read
    public RangeQueryResult<TKey, TValue> RangeQuery(TKey fromInclusive, TKey toInclusive)
    {

        RangeQueryResult<TKey, TValue> result = new RangeQueryResult<TKey, TValue>
        {
            TreeSize = this.Count,
            TreeHeight = this.Height
        };

        // this if statement returns an empty result for a reversed range instead of guessing what the caller meant
        if (this.Comparer.Compare(fromInclusive, toInclusive) > 0)
        {
            return result;
        }

        int visited = 0;
        this.CollectRange(this.Root, fromInclusive, toInclusive, result.Items, ref visited);
        result.NodesVisited = visited;
        return result;

    }

    //------------------------------
    // this method finds the smallest key by following left children
    // returns true when the tree is not empty
    public bool TryGetMin(out TKey key)
    {

        Node? node = this.Root;
        if (node == null)
        {
            key = default!;
            return false;
        }

        // this loop walks to the leftmost node which holds the smallest key
        while (node.Left != null)
        {
            node = node.Left;
        }

        key = node.Key;
        return true;

    }

    //------------------------------
    // this method finds the largest key by following right children
    // returns true when the tree is not empty
    public bool TryGetMax(out TKey key)
    {

        Node? node = this.Root;
        if (node == null)
        {
            key = default!;
            return false;
        }

        // this loop walks to the rightmost node which holds the largest key
        while (node.Right != null)
        {
            node = node.Right;
        }

        key = node.Key;
        return true;

    }

    //------------------------------
    // this method copies every entry in ascending key order using an explicit stack instead of recursion
    // returns the ordered entries
    public List<KeyValuePair<TKey, TValue>> ToList()
    {

        List<KeyValuePair<TKey, TValue>> items = new List<KeyValuePair<TKey, TValue>>(this.Count);
        Stack<Node> pending = new Stack<Node>();
        Node? current = this.Root;

        // this loop is an iterative in order traversal so very large trees cannot overflow the call stack
        while (current != null || pending.Count > 0)
        {
            while (current != null)
            {
                pending.Push(current);
                current = current.Left;
            }

            Node next = pending.Pop();
            items.Add(new KeyValuePair<TKey, TValue>(next.Key, next.Value));
            current = next.Right;
        }

        return items;

    }

    //------------------------------
    // this method checks the search order, the stored heights and the avl balance rule on every node
    // returns true when the tree is a valid avl tree
    public bool IsValid()
    {

        return this.Validate(this.Root, default!, false, default!, false) >= 0;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method inserts recursively and rebalances each node on the way back up
    // returns the new root of the subtree
    private Node Insert(Node? node, TKey key, TValue value, out bool added)
    {

        // this if statement creates the leaf where the search fell off the tree
        if (node == null)
        {
            added = true;
            return new Node(key, value);
        }

        int compare = this.Comparer.Compare(key, node.Key);
        if (compare < 0)
        {
            node.Left = this.Insert(node.Left, key, value, out added);
        }
        else if (compare > 0)
        {
            node.Right = this.Insert(node.Right, key, value, out added);
        }
        else
        {
            // this branch replaces a duplicate timestamp so the latest reading wins
            node.Value = value;
            added = false;
            return node;
        }

        return this.Rebalance(node);

    }

    //------------------------------
    // this helper method restores the avl rule at one node with a single or double rotation
    // returns the node that now roots this subtree
    private Node Rebalance(Node node)
    {

        UpdateHeight(node);
        int balance = BalanceOf(node);

        // this if statement fixes a left heavy node, rotating the child first for the left right case
        if (balance > 1)
        {
            if (BalanceOf(node.Left!) < 0)
            {
                node.Left = this.RotateLeft(node.Left!);
            }

            return this.RotateRight(node);
        }

        // this if statement fixes a right heavy node, rotating the child first for the right left case
        if (balance < -1)
        {
            if (BalanceOf(node.Right!) > 0)
            {
                node.Right = this.RotateRight(node.Right!);
            }

            return this.RotateLeft(node);
        }

        return node;

    }

    //------------------------------
    // this helper method lifts the left child above its parent
    // returns the new subtree root
    private Node RotateRight(Node parent)
    {

        Node child = parent.Left!;
        parent.Left = child.Right;
        child.Right = parent;
        UpdateHeight(parent);
        UpdateHeight(child);
        this.RotationCount++;
        return child;

    }

    //------------------------------
    // this helper method lifts the right child above its parent
    // returns the new subtree root
    private Node RotateLeft(Node parent)
    {

        Node child = parent.Right!;
        parent.Right = child.Left;
        child.Left = parent;
        UpdateHeight(parent);
        UpdateHeight(child);
        this.RotationCount++;
        return child;

    }

    //------------------------------
    // this helper method walks only the branches that can hold keys inside the range
    private void CollectRange(Node? node, TKey from, TKey to, List<KeyValuePair<TKey, TValue>> items, ref int visited)
    {

        if (node == null)
        {
            return;
        }

        visited++;
        int compareFrom = this.Comparer.Compare(node.Key, from);
        int compareTo = this.Comparer.Compare(node.Key, to);

        // this if statement only goes left when smaller keys could still be inside the range
        if (compareFrom > 0)
        {
            this.CollectRange(node.Left, from, to, items, ref visited);
        }

        // this if statement adds the node between its left and right subtrees so results stay in time order
        if (compareFrom >= 0 && compareTo <= 0)
        {
            items.Add(new KeyValuePair<TKey, TValue>(node.Key, node.Value));
        }

        // this if statement only goes right when larger keys could still be inside the range
        if (compareTo < 0)
        {
            this.CollectRange(node.Right, from, to, items, ref visited);
        }

    }

    //------------------------------
    // this helper method validates one subtree against the bounds its ancestors impose
    // returns the subtree height or minus one when a rule is broken
    private int Validate(Node? node, TKey lower, bool hasLower, TKey upper, bool hasUpper)
    {

        if (node == null)
        {
            return 0;
        }

        // this if statement checks the binary search order against every ancestor, not just the parent
        if ((hasLower && this.Comparer.Compare(node.Key, lower) <= 0) || (hasUpper && this.Comparer.Compare(node.Key, upper) >= 0))
        {
            return -1;
        }

        int left = this.Validate(node.Left, lower, hasLower, node.Key, true);
        int right = this.Validate(node.Right, node.Key, true, upper, hasUpper);
        if (left < 0 || right < 0 || Math.Abs(left - right) > 1)
        {
            return -1;
        }

        int height = Math.Max(left, right) + 1;
        return height == node.Height ? height : -1;

    }

    //------------------------------
    // this helper method reads a height where an empty subtree counts as zero
    // returns the height
    private static int HeightOf(Node? node)
    {

        return node == null ? 0 : node.Height;

    }

    //------------------------------
    // this helper method recalculates a node height from its children
    private static void UpdateHeight(Node node)
    {

        node.Height = Math.Max(HeightOf(node.Left), HeightOf(node.Right)) + 1;

    }

    //------------------------------
    // this helper method measures how lopsided a node is, positive means left heavy
    // returns the balance factor
    private static int BalanceOf(Node node)
    {

        return HeightOf(node.Left) - HeightOf(node.Right);

    }

    #endregion

    /// <summary>
    /// one tree node holding a key, its value, its children and its cached height
    /// </summary>
    private class Node
    {
        #region Properties

        public TKey Key { get; }
        public TValue Value { get; set; }
        public Node? Left { get; set; }
        public Node? Right { get; set; }
        public int Height { get; set; }

        #endregion

        #region Constructors

        // initialises a new leaf node
        public Node(TKey key, TValue value)
        {
            this.Key = key;
            this.Value = value;
            this.Height = 1;
        }

        #endregion
    }
}
//------------------------------EOF------------------------------\\

