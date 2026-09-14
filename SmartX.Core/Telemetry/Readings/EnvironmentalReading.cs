namespace SmartX.Core.Telemetry.Readings;

/// <summary>
/// represents an immutable environmental reading in degrees celsius
/// </summary>
public readonly struct EnvironmentalReading : IEquatable<EnvironmentalReading>
{
    #region Properties

    public float Celsius { get; }

    #endregion

    #region Constructors

    // initialises a new environmental reading from a raw temperature value
    public EnvironmentalReading(float celsius)
    {
        this.Celsius = celsius;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method aggregates the temperature of two EnvironmentalReading values into a new reading
    // returns a new EnvironmentalReading holding the summed temperature
    public static EnvironmentalReading operator +(EnvironmentalReading left, EnvironmentalReading right)
    {

        return new EnvironmentalReading(left.Celsius + right.Celsius);

    }

    //------------------------------
    // this method subtracts the temperature of one EnvironmentalReading from another
    // returns a new EnvironmentalReading holding the difference in temperature
    public static EnvironmentalReading operator -(EnvironmentalReading left, EnvironmentalReading right)
    {

        return new EnvironmentalReading(left.Celsius - right.Celsius);

    }

    //------------------------------
    // this method determines whether one EnvironmentalReading has greater temperature than another
    // returns true if left is greater than right
    public static bool operator >(EnvironmentalReading left, EnvironmentalReading right)
    {

        return left.Celsius > right.Celsius;

    }

    //------------------------------
    // this method determines whether one EnvironmentalReading has less temperature than another
    // retruns true if left is less than right
    public static bool operator <(EnvironmentalReading left, EnvironmentalReading right)
    {

        return left.Celsius < right.Celsius;

    }

    //------------------------------
    // this method determines equality between two EnvironmentalReading instances
    // returns true if both readings have equal temperature
    public static bool operator ==(EnvironmentalReading left, EnvironmentalReading right)
    {

        return left.Celsius == right.Celsius;

    }

    //------------------------------
    // this method determines inequality between two EnvironmentalReading instances
    //returns true if both readings have unequal temperature
    public static bool operator !=(EnvironmentalReading left, EnvironmentalReading right)
    {

        return left.Celsius != right.Celsius;

    }

    //------------------------------
    // this method checks equality against another EnvironmentalReading instance
    // returns true if equal
    public bool Equals(EnvironmentalReading other)
    {

        return this.Celsius == other.Celsius;

    }

    //------------------------------
    // this method checks equality against an arbitrary object
    // returns true if obj is an EnvironmentalReading with matching temperature
    public override bool Equals(object? obj)
    {

        return obj is EnvironmentalReading other && this.Equals(other);

    }

    //------------------------------
    // this method returns the hash code for this reading
    // returns the hash code derived from celsius
    public override int GetHashCode()
    {

        return this.Celsius.GetHashCode();

    }

    #endregion
}
//------------------------------EOF------------------------------\\