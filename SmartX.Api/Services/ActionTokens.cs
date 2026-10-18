namespace SmartX.Api.Services;

using System.Globalization;
using SmartX.Core.Devices;
using SmartX.Core.Enums;

/// <summary>
/// builds and parses stable observation tokens and display labels for the action engine
/// </summary>
public static class ActionTokens
{
    #region Methods

    //------------------------------
    // this method formats a stable token representing an alert observation
    // returns the formatted alert token string
    public static string Alert(string macAddress, AlertKind kind)
    {

        string mac = DeviceRegistry.NormaliseMac(macAddress);
        return $"alert|{mac}|{kind}";

    }

    //------------------------------
    // this method constructs a human readable label describing an alert
    // returns the formatted alert label
    public static string AlertLabel(string displayName, AlertKind kind)
    {

        if (kind == AlertKind.Disconnected)
        {
            return $"{displayName} disconnected";
        }

        return $"{displayName} out of range";

    }

    //------------------------------
    // this method formats a stable token representing a manual command observation
    // returns the formatted command token string
    public static string Command(string macAddress, double? state)
    {

        string mac = DeviceRegistry.NormaliseMac(macAddress);
        string statePart = !state.HasValue ? "auto" : (state.Value >= 0.5 ? "1" : "0");
        return $"command|{mac}|{statePart}";

    }

    //------------------------------
    // this method constructs a human readable label describing a manual command
    // returns the formatted command label
    public static string CommandLabel(string displayName, string unit, double? state)
    {

        return $"Set {displayName} to {CommandService.StateLabel(unit, state)}";

    }

    //------------------------------
    // this method formats a stable token representing a device specific search
    // returns the formatted search token string
    public static string SearchDevice(string macAddress)
    {

        string mac = DeviceRegistry.NormaliseMac(macAddress);
        return $"search|{mac}";

    }

    //------------------------------
    // this method formats a stable token representing a free text search
    // returns the formatted text search token string
    public static string SearchText(string query)
    {

        string cleanQuery = (query ?? string.Empty).Trim().ToLowerInvariant().Replace('|', ' ');
        return $"search|text|{cleanQuery}";

    }

    //------------------------------
    // this method attempts to parse a command observation token into its MAC address and state
    // returns true when the token was successfully parsed
    public static bool TryParseCommand(string token, out string macAddress, out double? state)
    {

        macAddress = string.Empty;
        state = null;

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        string[] parts = token.Split('|');
        if (parts.Length == 3 && string.Equals(parts[0], "command", StringComparison.OrdinalIgnoreCase))
        {
            macAddress = DeviceRegistry.NormaliseMac(parts[1]);
            if (string.Equals(parts[2], "auto", StringComparison.OrdinalIgnoreCase))
            {
                state = null;
                return true;
            }

            if (string.Equals(parts[2], "1", StringComparison.OrdinalIgnoreCase))
            {
                state = 1.0;
                return true;
            }

            if (string.Equals(parts[2], "0", StringComparison.OrdinalIgnoreCase))
            {
                state = 0.0;
                return true;
            }

            if (double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedState))
            {
                state = parsedState;
                return true;
            }
        }

        return false;

    }

    //------------------------------
    // this method attempts to parse a device search observation token into its MAC address
    // returns true when the token was successfully parsed
    public static bool TryParseSearchDevice(string token, out string macAddress)
    {

        macAddress = string.Empty;

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        string[] parts = token.Split('|');
        if (parts.Length == 2 && string.Equals(parts[0], "search", StringComparison.OrdinalIgnoreCase))
        {
            macAddress = DeviceRegistry.NormaliseMac(parts[1]);
            return true;
        }

        return false;

    }

    //------------------------------
    // this method attempts to parse a text search observation token into its query string
    // returns true when the token was successfully parsed
    public static bool TryParseSearchText(string token, out string query)
    {

        query = string.Empty;

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        string[] parts = token.Split('|');
        if (parts.Length == 3 && string.Equals(parts[0], "search", StringComparison.OrdinalIgnoreCase) && string.Equals(parts[1], "text", StringComparison.OrdinalIgnoreCase))
        {
            query = parts[2];
            return true;
        }

        return false;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
