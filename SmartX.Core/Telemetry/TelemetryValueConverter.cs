namespace SmartX.Core.Telemetry;

/// <summary>
/// converts a typed telemetry value to a number through a delegate cached once per type so no value is boxed
/// </summary>
public static class TelemetryValueConverter<T> where T : struct
{
    #region Properties

    // the delegate is chosen once per closed generic type by the static constructor
    public static Func<T, double> ToNumeric { get; }

    #endregion

    #region Constructors

    // initialises the converter for the closed type
    static TelemetryValueConverter()
    {
        // the cast happens once on the delegate, not on every value, which is why the readings themselves are never boxed
        if (typeof(T) == typeof(double))
        {
            ToNumeric = (Func<T, double>)(object)(Func<double, double>)(value => value);
        }
        else if (typeof(T) == typeof(int))
        {
            ToNumeric = (Func<T, double>)(object)(Func<int, double>)(value => value);
        }
        else if (typeof(T) == typeof(bool))
        {
            ToNumeric = (Func<T, double>)(object)(Func<bool, double>)(value => value ? 1.0 : 0.0);
        }
        else
        {
            throw new NotSupportedException($"telemetry values of type {typeof(T).Name} are not supported");
        }
    }

    #endregion
}
//------------------------------EOF------------------------------\\

