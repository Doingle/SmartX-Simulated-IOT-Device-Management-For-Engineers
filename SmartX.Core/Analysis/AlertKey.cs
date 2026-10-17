namespace SmartX.Core.Analysis;

using SmartX.Core.Enums;

/// <summary>
/// represents the unique identity of one active alert state for one device
/// </summary>
public readonly struct AlertKey : IEquatable<AlertKey>
{
    #region Properties

    public string MacAddress { get; }
    public AlertKind Kind { get; }

    #endregion

    #region Constructors

    // initialises a new alert key with a normalised upper case MAC address
    public AlertKey(string macAddress, AlertKind kind)
    {
        this.MacAddress = (macAddress ?? string.Empty).Trim().ToUpperInvariant();
        this.Kind = kind;
    }

    #endregion

    #region Methods

    //------------------------------
    // this method checks equality against another alert key
    // returns true when both the MAC address and alert kind match
    public bool Equals(AlertKey other)
    {

        return string.Equals(this.MacAddress, other.MacAddress, StringComparison.Ordinal) && this.Kind == other.Kind;

    }

    //------------------------------
    // this method checks equality against an arbitrary object
    // returns true if obj is an AlertKey with matching values
    public override bool Equals(object? obj)
    {

        return obj is AlertKey other && this.Equals(other);

    }

    //------------------------------
    // this method combines the MAC address and alert kind into one hash code
    // returns the combined hash code
    public override int GetHashCode()
    {

        return HashCode.Combine(StringComparer.Ordinal.GetHashCode(this.MacAddress ?? string.Empty), (int)this.Kind);

    }

    //------------------------------
    // this method determines equality between two alert keys
    // returns true if both keys are equal
    public static bool operator ==(AlertKey left, AlertKey right)
    {

        return left.Equals(right);

    }

    //------------------------------
    // this method determines inequality between two alert keys
    // returns true if the keys differ
    public static bool operator !=(AlertKey left, AlertKey right)
    {

        return !left.Equals(right);

    }

    //------------------------------
    // this method formats the alert key for logs
    // returns the MAC address and kind as text
    public override string ToString()
    {

        return $"{this.MacAddress} {this.Kind}";

    }

    #endregion
}
//------------------------------EOF------------------------------\\
