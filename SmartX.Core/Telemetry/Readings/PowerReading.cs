namespace SmartX.Core.Telemetry.Readings;

/// <summary>
/// represents an immutable power draw reading expressed in watts
/// </summary>
public readonly struct PowerReading : IEquatable<PowerReading>
{
    #region Properties

    public int Watts { get; }

    #endregion

    #region Constructors

    // initialises a new power reading from a raw wattage value
    public PowerReading(int watts)
    {
        this.Watts = watts;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method aggregates the wattage of two PowerReading values into a new reading
    // returnsa new PowerReading holding the summed wattage
    public static PowerReading operator +(PowerReading left, PowerReading right)
    {

        return new PowerReading(left.Watts + right.Watts);

    }

    //------------------------------
    // this method subtracts the wattage of one PowerReading from another
    // returns a new PowerReading holding the difference in wattage
    public static PowerReading operator -(PowerReading left, PowerReading right)
    {

        return new PowerReading(left.Watts - right.Watts);

    }

    //------------------------------
    // this method determines whether one PowerReading has greater wattage than another
    // returns true if left is greater than right
    public static bool operator >(PowerReading left, PowerReading right)
    {

        return left.Watts > right.Watts;

    }

    //------------------------------
    // this method determines whether one PowerReading has less wattage than another
    // returns true if left is less than right
    public static bool operator <(PowerReading left, PowerReading right)
    {

        return left.Watts < right.Watts;

    }

    //------------------------------
    // this method determines equality between two PowerReading instances
    // returns true if both readings have equal wattage
    public static bool operator ==(PowerReading left, PowerReading right)
    {

        return left.Watts == right.Watts;

    }

    //------------------------------
    // this method determines inequality between two PowerReading instances
    // returns true if both readings have unequal wattage
    public static bool operator !=(PowerReading left, PowerReading right)
    {

        return left.Watts != right.Watts;

    }

    //------------------------------
    // this method checks equality against another PowerReading instance
    // returns true if equal
    public bool Equals(PowerReading other)
    {

        return this.Watts == other.Watts;

    }

    //------------------------------
    // this method checks equality against an arbitrary object
    // returns true if obj is a PowerReading with matching wattage
    public override bool Equals(object? obj)
    {

        return obj is PowerReading other && this.Equals(other);

    }

    //------------------------------
    // this method returns the hash code for this reading
    // the hash code derived from Watts
    public override int GetHashCode()
    {

        return this.Watts.GetHashCode();

    }

    #endregion
}
//------------------------------EOF------------------------------\\