namespace SmartX.Interface.Views;

using System.Globalization;
using SmartX.Interface.Contracts;

/// <summary>
/// provides static display formatting helpers for telemetry readings categories and device states
/// </summary>
public static class DisplayFormat
{
    #region Methods

    //------------------------------
    // this method turns a numeric state into words using a unit such as open/closed or on/off
    // returns the word for the state or automatic when there is no state
    public static string StateText(string unit, double? state)
    {

        if (!state.HasValue)
        {
            return "automatic";
        }

        string[] parts = (unit ?? string.Empty).Split('/');
        // this if statement reads the word pair straight from units such as open/closed or triggered/idle
        if (parts.Length == 2)
        {
            return state.Value >= 0.5 ? parts[0].Trim() : parts[1].Trim();
        }

        return state.Value >= 0.5 ? "on" : "off";

    }

    //------------------------------
    // this method formats a reading for display based on its value kind
    // returns the formatted reading with its unit
    public static string Reading(TelemetryValueKind kind, string unit, double? value)
    {

        if (!value.HasValue)
        {
            return "-";
        }

        if (kind == TelemetryValueKind.Bool)
        {
            return StateText(unit, value);
        }

        string formattedNumber = kind == TelemetryValueKind.Float
            ? value.Value.ToString("0.0", CultureInfo.InvariantCulture)
            : value.Value.ToString("0", CultureInfo.InvariantCulture);

        if (string.IsNullOrWhiteSpace(unit))
        {
            return formattedNumber;
        }

        return $"{formattedNumber} {unit}";

    }

    //------------------------------
    // this method formats a category enum for display
    // returns the category with spaces between words
    public static string Category(SensorCategory category)
    {

        switch (category)
        {
            case SensorCategory.PowerConsumption:
                return "Power Consumption";

            case SensorCategory.PerformanceMetric:
                return "Performance Metric";

            case SensorCategory.NetworkRelay:
                return "Network Relay";

            default:
                return category.ToString();
        }

    }

    #endregion
}
//------------------------------EOF------------------------------\\
