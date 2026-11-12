namespace SmartX.Core.Mesh;

/// <summary>
/// scripted battery levels for the warehouse relay nodes so the api backfill and the simulator report the same values
/// </summary>
public static class RelayBatteryProfile
{
    #region Fields

    public const string ShippingDock = "AA:BB:CC:00:01:01";
    public const string PackingEast = "AA:BB:CC:00:01:02";
    public const string PackingWest = "AA:BB:CC:00:01:03";
    public const string ReceivingDoor = "AA:BB:CC:00:01:04";
    public const string ConveyorA = "AA:BB:CC:00:01:05";
    public const string ConveyorB = "AA:BB:CC:00:01:06";

    #endregion

    #region Methods

    //------------------------------
    // this method gives a relay's battery level for a storyline tick without using any random numbers
    // returns the battery percentage, packing east drains below 25 percent from tick 47 until its battery is swapped at tick 75
    public static double BatteryPercent(string macAddress, int tick)
    {

        int t = ((tick % 90) + 90) % 90;

        // this if statement scripts the packing east relay running flat and being swapped
        if (string.Equals(macAddress, PackingEast, StringComparison.OrdinalIgnoreCase))
        {
            return t < 75 ? Math.Max(19.0, 46.0 - (0.45 * t)) : 100.0 - (0.1 * (t - 75));
        }

        double start = macAddress.ToUpperInvariant() switch
        {
            ShippingDock => 95.0,
            PackingWest => 88.0,
            ReceivingDoor => 82.0,
            ConveyorA => 91.0,
            ConveyorB => 86.0,
            _ => 90.0
        };

        return Math.Round(start - (0.05 * t), 1);

    }

    #endregion
}
//------------------------------EOF------------------------------\\

