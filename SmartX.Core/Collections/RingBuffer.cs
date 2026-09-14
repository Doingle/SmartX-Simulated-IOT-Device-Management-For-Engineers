namespace SmartX.Core.Collections;

using System.Collections;

///<summary>
/// represents a fixed capacity circular buffer that overwrites its oldest entry once full
///</summary>
public class RingBuffer<T> : IEnumerable<T>
{
    #region Fields

    private readonly T[] Items;
    private int Head;
    private int Occupied;

    #endregion

    #region Properties

    // capacity
    public int Capacity
    {
        get
        {
            return this.Items.Length;
        }
    }

    // count
    public int Count
    {
        get
        {
            return this.Occupied;
        }
    }

    // is full
    public bool IsFull
    {
        get
        {
            return this.Occupied == this.Items.Length;
        }
    }

    #endregion

    #region Constructors

    // initialises a new ring buffer with a fixed capacity
    public RingBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        this.Items = new T[capacity];
        this.Head = 0;
        this.Occupied = 0;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method appends an item and overwrites the oldest entry once capacity is reached
    public void Add(T item)
    {

        this.Items[this.Head] = item;
        this.Head = (this.Head + 1) % this.Items.Length;

        if (this.Occupied < this.Items.Length)
        {
            this.Occupied++;
        }

    }

    //------------------------------
    // this method clears all retained items without reallocating the backing array
    public void Clear()
    {

        Array.Clear(this.Items, 0, this.Items.Length);
        this.Head = 0;
        this.Occupied = 0;

    }

    //------------------------------
    // this method enumerates retained items from oldest to newest
    // returns an enumerator over the retained items
    public IEnumerator<T> GetEnumerator()
    {

        int start = this.IsFull ? this.Head : 0;

        for (int offset = 0; offset < this.Occupied; offset++)
        {
            yield return this.Items[(start + offset) % this.Items.Length];
        }

    }

    //------------------------------
    // this method enumerates retained items through the interface
    IEnumerator IEnumerable.GetEnumerator()
    {

        return this.GetEnumerator();

    }

    #endregion
}
//------------------------------EOF------------------------------\\