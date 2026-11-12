namespace SmartX.DeviceSimulator.Devices;

using SmartX.Core.Mesh;

/// <summary>
/// mac addresses burned into the simulated warehouse east devices
/// </summary>
public static class DeviceMacs
{
    #region Fields

    public const string AmbientTemp3 = "AA:BB:CC:00:00:01";
    public const string AmbientTemp1 = "AA:BB:CC:00:00:02";
    public const string Humidity = "AA:BB:CC:00:00:03";
    public const string FootTraffic = "AA:BB:CC:00:00:04";
    public const string MotorPower = "AA:BB:CC:00:00:05";
    public const string StationPower = "AA:BB:CC:00:00:06";
    public const string GateValve = "AA:BB:CC:00:00:07";
    public const string SortingArm = "AA:BB:CC:00:00:08";
    public const string PackingSpeed = "AA:BB:CC:00:00:09";
    public const string FulfillmentTime = "AA:BB:CC:00:00:0A";
    public const string FulfillmentSuccess = "AA:BB:CC:00:00:0B";
    public const string CoolingFan3 = "AA:BB:CC:00:00:0C";
    public const string ConveyorRelay = "AA:BB:CC:00:00:0D";
    public const string RelayShippingDock = RelayBatteryProfile.ShippingDock;
    public const string RelayPackingEast = RelayBatteryProfile.PackingEast;
    public const string RelayPackingWest = RelayBatteryProfile.PackingWest;
    public const string RelayReceivingDoor = RelayBatteryProfile.ReceivingDoor;
    public const string RelayConveyorA = RelayBatteryProfile.ConveyorA;
    public const string RelayConveyorB = RelayBatteryProfile.ConveyorB;

    public static readonly string[] Relays = new string[]
    {
        RelayShippingDock,
        RelayPackingEast,
        RelayPackingWest,
        RelayReceivingDoor,
        RelayConveyorA,
        RelayConveyorB
    };

    #endregion
}
//------------------------------EOF------------------------------\\
