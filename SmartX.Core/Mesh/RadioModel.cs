namespace SmartX.Core.Mesh;

/// <summary>
/// first order radio energy model used to price each mesh link in microjoules per packet
/// </summary>
public static class RadioModel
{
    #region Fields

    // a 250 byte telemetry packet
    public const int PacketBits = 2000;
    // energy the radio electronics spend per bit to transmit or receive
    public const double ElectronicsNanojoulesPerBit = 50.0;
    // extra amplifier energy per bit per square metre of distance
    public const double AmplifierPicojoulesPerBitSquareMetre = 100.0;
    // indoor range of an esp32 link through shelving
    public const double MaxRangeMetres = 30.0;
    public const double LowBatteryPercent = 25.0;
    public const double LowBatteryPenalty = 1.5;

    #endregion

    #region Methods

    //------------------------------
    // this method prices one packet hop as transmit plus receive energy, divided by link quality for retries
    // returns the hop cost, made more expensive when either end is running low on battery
    public static EnergyCost LinkCost(double distanceMetres, double linkQuality, double? weakestBatteryPercent)
    {

        double electronics = ElectronicsNanojoulesPerBit * PacketBits / 1000.0;
        double amplifier = AmplifierPicojoulesPerBitSquareMetre * PacketBits * distanceMetres * distanceMetres / 1000000.0;
        double transmit = electronics + amplifier;
        double receive = electronics;

        // a link that delivers half its packets needs two attempts on average, so quality divides the cost
        double quality = Math.Clamp(linkQuality, 0.05, 1.0);
        double microjoules = (transmit + receive) / quality;

        // this if statement steers routes away from relays that are about to go flat
        if (weakestBatteryPercent.HasValue && weakestBatteryPercent.Value < LowBatteryPercent)
        {
            microjoules *= LowBatteryPenalty;
        }

        return new EnergyCost(microjoules);

    }

    //------------------------------
    // this method measures the straight line distance between two nodes on the floor plan
    // returns the distance in metres
    public static double Distance(MeshVertex a, MeshVertex b)
    {

        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));

    }

    #endregion
}
//------------------------------EOF------------------------------\\

