namespace SmartX.Core.Mesh;

using System.Globalization;

/// <summary>
/// represents the energy in microjoules spent moving one telemetry packet across one or more mesh links
/// </summary>
public readonly struct EnergyCost : IEquatable<EnergyCost>, IComparable<EnergyCost>
{
    #region Properties

    public double Microjoules { get; }

    // a cost of nothing, used for the gateway itself
    public static EnergyCost Zero
    {
        get
        {
            return new EnergyCost(0);
        }
    }

    // a cost that can never be paid, used for nodes that cannot reach the gateway
    public static EnergyCost Infinite
    {
        get
        {
            return new EnergyCost(double.PositiveInfinity);
        }
    }

    // is infinite
    public bool IsInfinite
    {
        get
        {
            return double.IsPositiveInfinity(this.Microjoules);
        }
    }

    #endregion

    #region Constructors

    // initialises a new energy cost and rejects negative or missing values
    public EnergyCost(double microjoules)
    {
        if (double.IsNaN(microjoules) || microjoules < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(microjoules), "energy cost must be zero or positive");
        }

        this.Microjoules = microjoules;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method adds the energy of two hops so a route total is built hop by hop
    // returns a new EnergyCost holding the summed energy
    public static EnergyCost operator +(EnergyCost left, EnergyCost right)
    {

        return new EnergyCost(left.Microjoules + right.Microjoules);

    }

    //------------------------------
    // this method determines whether one cost is cheaper than another
    // returns true if left is less than right
    public static bool operator <(EnergyCost left, EnergyCost right)
    {

        return left.Microjoules < right.Microjoules;

    }

    //------------------------------
    // this method determines whether one cost is more expensive than another
    // returns true if left is greater than right
    public static bool operator >(EnergyCost left, EnergyCost right)
    {

        return left.Microjoules > right.Microjoules;

    }

    //------------------------------
    // this method determines whether one cost is cheaper than or equal to another
    // returns true if left is less than or equal to right
    public static bool operator <=(EnergyCost left, EnergyCost right)
    {

        return left.Microjoules <= right.Microjoules;

    }

    //------------------------------
    // this method determines whether one cost is more expensive than or equal to another
    // returns true if left is greater than or equal to right
    public static bool operator >=(EnergyCost left, EnergyCost right)
    {

        return left.Microjoules >= right.Microjoules;

    }

    //------------------------------
    // this method determines equality between two costs
    // returns true if both costs hold the same energy
    public static bool operator ==(EnergyCost left, EnergyCost right)
    {

        return left.Microjoules == right.Microjoules;

    }

    //------------------------------
    // this method determines inequality between two costs
    // returns true if the costs hold different energy
    public static bool operator !=(EnergyCost left, EnergyCost right)
    {

        return left.Microjoules != right.Microjoules;

    }

    //------------------------------
    // this method orders costs so the heap can compare priorities
    // returns a negative number when this cost is cheaper
    public int CompareTo(EnergyCost other)
    {

        return this.Microjoules.CompareTo(other.Microjoules);

    }

    //------------------------------
    // this method checks equality against another EnergyCost instance
    // returns true if equal
    public bool Equals(EnergyCost other)
    {

        return this.Microjoules == other.Microjoules;

    }

    //------------------------------
    // this method checks equality against an arbitrary object
    // returns true if obj is an EnergyCost with matching energy
    public override bool Equals(object? obj)
    {

        return obj is EnergyCost other && this.Equals(other);

    }

    //------------------------------
    // this method returns the hash code for this cost
    // returns the hash code derived from Microjoules
    public override int GetHashCode()
    {

        return this.Microjoules.GetHashCode();

    }

    //------------------------------
    // this method formats the cost for display
    // returns the energy with its unit or unreachable
    public override string ToString()
    {

        return this.IsInfinite ? "unreachable" : this.Microjoules.ToString("0.0", CultureInfo.InvariantCulture) + " uJ";

    }

    #endregion
}
//------------------------------EOF------------------------------\\

