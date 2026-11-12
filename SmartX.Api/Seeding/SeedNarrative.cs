namespace SmartX.Api.Seeding;

using SmartX.Api.Contracts;
using SmartX.Api.Data.Entities;
using SmartX.Core.Enums;
using SmartX.Core.Mesh;

/// <summary>
/// helper class generating planned sensor telemetry dip/rise batches (as a narrative to show dashboard reveal ft) for ticks 0 to 89
/// </summary>
public static class SeedNarrative
{
    #region Fields

    // the below sensor id's are used to generate the telemetry batches
    public static readonly Guid SensorAmbientTemp3 = Guid.Parse("00000000-0000-0000-0000-000000000001");
    public static readonly Guid SensorAmbientTemp1 = Guid.Parse("00000000-0000-0000-0000-000000000002");
    public static readonly Guid SensorHumidity = Guid.Parse("00000000-0000-0000-0000-000000000003");
    public static readonly Guid SensorFootTraffic = Guid.Parse("00000000-0000-0000-0000-000000000004");
    public static readonly Guid SensorMotorPower = Guid.Parse("00000000-0000-0000-0000-000000000005");
    public static readonly Guid SensorStationPower = Guid.Parse("00000000-0000-0000-0000-000000000006");
    public static readonly Guid SensorGateValve = Guid.Parse("00000000-0000-0000-0000-000000000007");
    public static readonly Guid SensorSortingArm = Guid.Parse("00000000-0000-0000-0000-000000000008");
    public static readonly Guid SensorPackingSpeed = Guid.Parse("00000000-0000-0000-0000-000000000009");
    public static readonly Guid SensorFulfillmentTime = Guid.Parse("00000000-0000-0000-0000-00000000000A");
    public static readonly Guid SensorFulfillmentSuccess = Guid.Parse("00000000-0000-0000-0000-00000000000B");
    public static readonly Guid SensorCoolingFan3 = Guid.Parse("00000000-0000-0000-0000-00000000000C");
    public static readonly Guid SensorConveyorRelay = Guid.Parse("00000000-0000-0000-0000-00000000000D");
    public static readonly Guid SensorRelayShippingDock = Guid.Parse("00000000-0000-0000-0000-00000000000E");
    public static readonly Guid SensorRelayPackingEast = Guid.Parse("00000000-0000-0000-0000-00000000000F");
    public static readonly Guid SensorRelayPackingWest = Guid.Parse("00000000-0000-0000-0000-000000000010");
    public static readonly Guid SensorRelayReceivingDoor = Guid.Parse("00000000-0000-0000-0000-000000000011");
    public static readonly Guid SensorRelayConveyorA = Guid.Parse("00000000-0000-0000-0000-000000000012");
    public static readonly Guid SensorRelayConveyorB = Guid.Parse("00000000-0000-0000-0000-000000000013");

    #endregion

    #region Methods

    //------------------------------
    // this method generates telemetry batches for all sensors for a given tick index
    // returns a list of TelemetryBatchDto objects for each reporting sensor
    public static List<TelemetryBatchDto> GenerateTickBatches(int tick, DateTime timestampUtc)
    {

        List<TelemetryBatchDto> list = new List<TelemetryBatchDto>();
        Random rng = new Random(tick * 7919);

        // this seed trajectory defines ambient temperature for pack station 3
        double temp3;
        if (tick < 30)
        {
            temp3 = 20.5 + (rng.NextDouble() * 1.0);
        }
        else if (tick < 45)
        {
            double progress = (tick - 30) / 14.0;
            temp3 = 21.0 + (progress * 8.5) + (rng.NextDouble() * 0.4 - 0.2);
        }
        else if (tick < 60)
        {
            temp3 = 28.0 + (rng.NextDouble() * 2.0);
        }
        else if (tick < 67)
        {
            temp3 = 27.5 + (rng.NextDouble() * 1.5);
        }
        else
        {
            double progress = (tick - 67) / 22.0;
            temp3 = 28.0 - (progress * 6.8) + (rng.NextDouble() * 0.4 - 0.2);
        }

        list.Add(CreateBatch(SensorAmbientTemp3, TelemetryValueKind.Float, temp3, timestampUtc));

        // this seed entry defines ambient temperature for pack station 1 which stays nominal between 20.5 and 21.5
        double temp1 = 20.5 + (rng.NextDouble() * 1.0);
        list.Add(CreateBatch(SensorAmbientTemp1, TelemetryValueKind.Float, temp1, timestampUtc));

        // this seed entry defines relative humidity on the packing floor which stays nominal between 44 and 48
        double humidity = 44.0 + (rng.NextDouble() * 4.0);
        list.Add(CreateBatch(SensorHumidity, TelemetryValueKind.Float, humidity, timestampUtc));

        // this seed entry defines foot traffic count on the packing floor which stays nominal between 12 and 25
        double footTraffic = rng.Next(12, 26);
        list.Add(CreateBatch(SensorFootTraffic, TelemetryValueKind.Int, footTraffic, timestampUtc));

        // this seed trajectory defines conveyor motor power draw for segment B
        double motorPower;
        if (tick >= 60 && tick <= 61)
        {
            motorPower = 1450 + rng.Next(-20, 20);
        }
        else if (tick >= 62 && tick <= 66)
        {
            motorPower = 0;
        }
        else
        {
            motorPower = 820 + rng.Next(0, 61);
        }
        list.Add(CreateBatch(SensorMotorPower, TelemetryValueKind.Int, motorPower, timestampUtc));

        // this seed entry defines station power draw for pack station 3 which stays nominal between 300 and 350
        double stationPower = 300 + rng.Next(0, 51);
        list.Add(CreateBatch(SensorStationPower, TelemetryValueKind.Int, stationPower, timestampUtc));

        // this seed trajectory defines gate valve actuator state which disconnects between ticks 63 and 66
        if (!(tick >= 63 && tick <= 66))
        {
            double gateValve = (tick >= 60 && tick <= 62) ? 0.0 : ((tick % 2 == 0) ? 1.0 : 0.0);
            list.Add(CreateBatch(SensorGateValve, TelemetryValueKind.Bool, gateValve, timestampUtc));
        }

        // this seed entry defines sorting arm trigger state
        double sortingArm = (rng.NextDouble() > 0.5) ? 1.0 : 0.0;
        list.Add(CreateBatch(SensorSortingArm, TelemetryValueKind.Bool, sortingArm, timestampUtc));

        // this seed trajectory defines through packing speed for pack station 3
        double packingSpeed;
        if (tick < 45)
        {
            packingSpeed = 118 + rng.Next(0, 7);
        }
        else if (tick < 60)
        {
            double progress = (tick - 45) / 14.0;
            packingSpeed = 120 - (progress * 52) + rng.Next(-2, 3);
        }
        else if (tick < 67)
        {
            packingSpeed = 65 + rng.Next(-3, 4);
        }
        else
        {
            double progress = (tick - 67) / 22.0;
            packingSpeed = 68 + (progress * 51) + rng.Next(-2, 3);
        }
        list.Add(CreateBatch(SensorPackingSpeed, TelemetryValueKind.Int, packingSpeed, timestampUtc));

        // this seed trajectory defines order fulfillment time for dispatch lane 1
        double fulfillmentTime;
        if (tick < 45)
        {
            fulfillmentTime = 41.0 + (rng.NextDouble() * 6.0);
        }
        else if (tick < 60)
        {
            double progress = (tick - 45) / 14.0;
            fulfillmentTime = 44.0 + (progress * 27.0) + (rng.NextDouble() * 2.0);
        }
        else
        {
            fulfillmentTime = 43.0 + (rng.NextDouble() * 5.0);
        }
        list.Add(CreateBatch(SensorFulfillmentTime, TelemetryValueKind.Float, fulfillmentTime, timestampUtc));

        // this seed trajectory defines order fulfillment success rate for dispatch lane 1
        double successVal;
        if (tick < 45 || tick >= 67)
        {
            successVal = (rng.NextDouble() > 0.033) ? 1.0 : 0.0;
        }
        else
        {
            successVal = (rng.NextDouble() > 0.25) ? 1.0 : 0.0;
        }
        list.Add(CreateBatch(SensorFulfillmentSuccess, TelemetryValueKind.Bool, successVal, timestampUtc));

        // this seed entry keeps the pack station 3 cooling fan off because operators switch it on
        list.Add(CreateBatch(SensorCoolingFan3, TelemetryValueKind.Bool, 0.0, timestampUtc));

        // this seed entry keeps the segment B conveyor relay closed so the motor stays powered
        list.Add(CreateBatch(SensorConveyorRelay, TelemetryValueKind.Bool, 1.0, timestampUtc));

        // relay batteries come from a scripted profile, not the random generator, so the simulator's random sequence still matches
        list.Add(CreateBatch(SensorRelayShippingDock, TelemetryValueKind.Float, RelayBatteryProfile.BatteryPercent(RelayBatteryProfile.ShippingDock, tick), timestampUtc));
        list.Add(CreateBatch(SensorRelayPackingEast, TelemetryValueKind.Float, RelayBatteryProfile.BatteryPercent(RelayBatteryProfile.PackingEast, tick), timestampUtc));
        list.Add(CreateBatch(SensorRelayPackingWest, TelemetryValueKind.Float, RelayBatteryProfile.BatteryPercent(RelayBatteryProfile.PackingWest, tick), timestampUtc));
        list.Add(CreateBatch(SensorRelayReceivingDoor, TelemetryValueKind.Float, RelayBatteryProfile.BatteryPercent(RelayBatteryProfile.ReceivingDoor, tick), timestampUtc));
        list.Add(CreateBatch(SensorRelayConveyorA, TelemetryValueKind.Float, RelayBatteryProfile.BatteryPercent(RelayBatteryProfile.ConveyorA, tick), timestampUtc));
        list.Add(CreateBatch(SensorRelayConveyorB, TelemetryValueKind.Float, RelayBatteryProfile.BatteryPercent(RelayBatteryProfile.ConveyorB, tick), timestampUtc));

        return list;

    }

    //------------------------------
    // this method builds the seeded sensor catalogue for warehouse east
    // returns a new list of sensor entities
    public static List<SensorEntity> BuildSensorCatalogue()
    {

        return new List<SensorEntity>
        {
            new SensorEntity { Id = SensorAmbientTemp3, MacAddress = "AA:BB:CC:00:00:01", DisplayName = "Ambient Temp - Pack Station 3", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Float, Unit = "degrees C", LocationNodeId = 5 },
            new SensorEntity { Id = SensorAmbientTemp1, MacAddress = "AA:BB:CC:00:00:02", DisplayName = "Ambient Temp - Pack Station 1", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Float, Unit = "degrees C", LocationNodeId = 3 },
            new SensorEntity { Id = SensorHumidity, MacAddress = "AA:BB:CC:00:00:03", DisplayName = "Humidity - Packing Floor", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Float, Unit = "percent", LocationNodeId = 2 },
            new SensorEntity { Id = SensorFootTraffic, MacAddress = "AA:BB:CC:00:00:04", DisplayName = "Foot Traffic - Packing Floor", Category = SensorCategory.Environmental, ValueKind = TelemetryValueKind.Int, Unit = "count", LocationNodeId = 2 },
            new SensorEntity { Id = SensorMotorPower, MacAddress = "AA:BB:CC:00:00:05", DisplayName = "Conveyor Motor Power - Segment B", Category = SensorCategory.PowerConsumption, ValueKind = TelemetryValueKind.Int, Unit = "Watts", LocationNodeId = 8 },
            new SensorEntity { Id = SensorStationPower, MacAddress = "AA:BB:CC:00:00:06", DisplayName = "Station Power - Pack Station 3", Category = SensorCategory.PowerConsumption, ValueKind = TelemetryValueKind.Int, Unit = "Watts", LocationNodeId = 5 },
            new SensorEntity { Id = SensorGateValve, MacAddress = "AA:BB:CC:00:00:07", DisplayName = "Gate Valve - Segment B", Category = SensorCategory.Actuator, ValueKind = TelemetryValueKind.Bool, Unit = "open/closed", LocationNodeId = 8 },
            new SensorEntity { Id = SensorSortingArm, MacAddress = "AA:BB:CC:00:00:08", DisplayName = "Sorting Arm - Segment A", Category = SensorCategory.Actuator, ValueKind = TelemetryValueKind.Bool, Unit = "triggered/idle", LocationNodeId = 7 },
            new SensorEntity { Id = SensorPackingSpeed, MacAddress = "AA:BB:CC:00:00:09", DisplayName = "Packing Speed - Pack Station 3", Category = SensorCategory.PerformanceMetric, ValueKind = TelemetryValueKind.Int, Unit = "items/hour", LocationNodeId = 5 },
            new SensorEntity { Id = SensorFulfillmentTime, MacAddress = "AA:BB:CC:00:00:0A", DisplayName = "Fulfillment Time - Dispatch Lane 1", Category = SensorCategory.PerformanceMetric, ValueKind = TelemetryValueKind.Float, Unit = "seconds", LocationNodeId = 10 },
            new SensorEntity { Id = SensorFulfillmentSuccess, MacAddress = "AA:BB:CC:00:00:0B", DisplayName = "Fulfillment Success - Dispatch Lane 1", Category = SensorCategory.PerformanceMetric, ValueKind = TelemetryValueKind.Bool, Unit = "pass/fail", LocationNodeId = 10 },
            new SensorEntity { Id = SensorCoolingFan3, MacAddress = "AA:BB:CC:00:00:0C", DisplayName = "Cooling Fan - Pack Station 3", Category = SensorCategory.Actuator, ValueKind = TelemetryValueKind.Bool, Unit = "on/off", LocationNodeId = 5 },
            new SensorEntity { Id = SensorConveyorRelay, MacAddress = "AA:BB:CC:00:00:0D", DisplayName = "Conveyor Relay - Segment B", Category = SensorCategory.Actuator, ValueKind = TelemetryValueKind.Bool, Unit = "on/off", LocationNodeId = 8 },
            new SensorEntity { Id = SensorRelayShippingDock, MacAddress = RelayBatteryProfile.ShippingDock, DisplayName = "Relay - Shipping Dock", Category = SensorCategory.NetworkRelay, ValueKind = TelemetryValueKind.Float, Unit = "battery percent", LocationNodeId = 9 },
            new SensorEntity { Id = SensorRelayPackingEast, MacAddress = RelayBatteryProfile.PackingEast, DisplayName = "Relay - Packing East", Category = SensorCategory.NetworkRelay, ValueKind = TelemetryValueKind.Float, Unit = "battery percent", LocationNodeId = 2 },
            new SensorEntity { Id = SensorRelayPackingWest, MacAddress = RelayBatteryProfile.PackingWest, DisplayName = "Relay - Packing West", Category = SensorCategory.NetworkRelay, ValueKind = TelemetryValueKind.Float, Unit = "battery percent", LocationNodeId = 2 },
            new SensorEntity { Id = SensorRelayReceivingDoor, MacAddress = RelayBatteryProfile.ReceivingDoor, DisplayName = "Relay - Receiving Door", Category = SensorCategory.NetworkRelay, ValueKind = TelemetryValueKind.Float, Unit = "battery percent", LocationNodeId = 6 },
            new SensorEntity { Id = SensorRelayConveyorA, MacAddress = RelayBatteryProfile.ConveyorA, DisplayName = "Relay - Conveyor Segment A", Category = SensorCategory.NetworkRelay, ValueKind = TelemetryValueKind.Float, Unit = "battery percent", LocationNodeId = 7 },
            new SensorEntity { Id = SensorRelayConveyorB, MacAddress = RelayBatteryProfile.ConveyorB, DisplayName = "Relay - Conveyor Segment B", Category = SensorCategory.NetworkRelay, ValueKind = TelemetryValueKind.Float, Unit = "battery percent", LocationNodeId = 8 }
        };

    }

    //------------------------------
    // this method constructs a single TelemetryBatchDto wrapper for one reading value
    // returnsa new TelemetryBatchDto
    private static TelemetryBatchDto CreateBatch(Guid sensorId, TelemetryValueKind kind, double val, DateTime timestampUtc)
    {

        return new TelemetryBatchDto
        {
            SensorId = sensorId,
            ValueKind = kind,
            Batches = new double[][] { new double[] { val } },
            StartedUtc = timestampUtc,
            IntervalSeconds = 60
        };

    }

    #endregion
}
//------------------------------EOF------------------------------\\