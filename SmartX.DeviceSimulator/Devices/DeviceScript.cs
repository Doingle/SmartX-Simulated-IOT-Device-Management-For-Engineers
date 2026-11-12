namespace SmartX.DeviceSimulator.Devices;

using SmartX.Core.Enums;
using SmartX.Core.Mesh;
using SmartX.DeviceSimulator.Contracts;

/// <summary>
/// generates one tick of warehouse east device readings and obeys operator overrides
/// </summary>
public class DeviceScript
{
    #region Fields

    private double CoolingOffset;
    // minus one means the dock door is closed, otherwise it counts the minutes it has been open
    private int DockDoorStep = -1;

    #endregion

    #region Properties

    public bool FanOn { get; private set; }
    public bool RelayOn { get; private set; } = true;
    public bool DockDoorOpenThisTick { get; private set; }
    public double LastHumidity { get; private set; }
    public double PackingEastBattery { get; private set; }

    #endregion

    #region Constructors

    // initialises a new device script
    public DeviceScript()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method generates the readings every connected device reports for a tick
    // returns one telemetry batch per reporting device
    public List<TelemetryBatchDto> GenerateTick(int tick, DateTime timestampUtc, IReadOnlyDictionary<string, double> overrides, HashSet<string> droppedMacs)
    {

        List<TelemetryBatchDto> list = new List<TelemetryBatchDto>();
        Random rng = new Random(tick * 7919);

        // this reads the actuator overrides first because the fan and relay change other readings
        this.FanOn = ReadOverride(overrides, DeviceMacs.CoolingFan3, 0.0) >= 0.5;
        this.RelayOn = ReadOverride(overrides, DeviceMacs.ConveyorRelay, 1.0) >= 0.5;

        // this if statement ramps the cooling effect up while the fan runs and lets it decay once it stops
        if (this.FanOn)
        {
            this.CoolingOffset = Math.Min(this.CoolingOffset + 0.8, 8.0);
        }
        else
        {
            this.CoolingOffset = Math.Max(this.CoolingOffset - 0.4, 0.0);
        }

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

        temp3 -= this.CoolingOffset;
        AddReading(list, droppedMacs, DeviceMacs.AmbientTemp3, TelemetryValueKind.Float, temp3, timestampUtc);

        // this seed entry defines ambient temperature for pack station 1 which stays nominal between 20.5 and 21.5
        double temp1 = 20.5 + (rng.NextDouble() * 1.0);
        AddReading(list, droppedMacs, DeviceMacs.AmbientTemp1, TelemetryValueKind.Float, temp1, timestampUtc);

        // this seed entry defines relative humidity on the packing floor which stays nominal between 44 and 48
        double humidity = 44.0 + (rng.NextDouble() * 4.0);

        // this if statement opens the dock door on its storyline tick so humidity errors happen without a key press
        if (tick == 40)
        {
            this.OpenDockDoor();
        }

        this.DockDoorOpenThisTick = this.DockDoorStep >= 0;
        // this if statement adds the damp outside air while the dock door is open and closes it after ten minutes
        if (this.DockDoorStep >= 0)
        {
            humidity += DockDoorLift(this.DockDoorStep);
            this.DockDoorStep++;
            if (this.DockDoorStep >= 10)
            {
                this.DockDoorStep = -1;
            }
        }

        this.LastHumidity = humidity;
        AddReading(list, droppedMacs, DeviceMacs.Humidity, TelemetryValueKind.Float, humidity, timestampUtc);

        // this seed entry defines foot traffic count on the packing floor which stays nominal between 12 and 25
        double footTraffic = rng.Next(12, 26);
        AddReading(list, droppedMacs, DeviceMacs.FootTraffic, TelemetryValueKind.Int, footTraffic, timestampUtc);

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

        // this if statement cuts motor power while the relay is held off
        if (!this.RelayOn)
        {
            motorPower = 0;
        }

        AddReading(list, droppedMacs, DeviceMacs.MotorPower, TelemetryValueKind.Int, motorPower, timestampUtc);

        // this seed entry defines station power draw for pack station 3 which stays nominal between 300 and 350
        double stationPower = 300 + rng.Next(0, 51);
        // this if statement adds 120 watts to station power because the cooling fan draws power when switched on
        if (this.FanOn)
        {
            stationPower += 120;
        }

        AddReading(list, droppedMacs, DeviceMacs.StationPower, TelemetryValueKind.Int, stationPower, timestampUtc);

        // this seed trajectory defines gate valve actuator state which disconnects between ticks 63 and 66
        if (!(tick >= 63 && tick <= 66))
        {
            double gateValve = (tick >= 60 && tick <= 62) ? 0.0 : ((tick % 2 == 0) ? 1.0 : 0.0);
            gateValve = ReadOverride(overrides, DeviceMacs.GateValve, gateValve);
            AddReading(list, droppedMacs, DeviceMacs.GateValve, TelemetryValueKind.Bool, gateValve, timestampUtc);
        }

        // this seed entry defines sorting arm trigger state
        double sortingArm = (rng.NextDouble() > 0.5) ? 1.0 : 0.0;
        sortingArm = ReadOverride(overrides, DeviceMacs.SortingArm, sortingArm);
        AddReading(list, droppedMacs, DeviceMacs.SortingArm, TelemetryValueKind.Bool, sortingArm, timestampUtc);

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

        AddReading(list, droppedMacs, DeviceMacs.PackingSpeed, TelemetryValueKind.Int, packingSpeed, timestampUtc);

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

        AddReading(list, droppedMacs, DeviceMacs.FulfillmentTime, TelemetryValueKind.Float, fulfillmentTime, timestampUtc);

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

        AddReading(list, droppedMacs, DeviceMacs.FulfillmentSuccess, TelemetryValueKind.Bool, successVal, timestampUtc);

        AddReading(list, droppedMacs, DeviceMacs.CoolingFan3, TelemetryValueKind.Bool, this.FanOn ? 1.0 : 0.0, timestampUtc);
        AddReading(list, droppedMacs, DeviceMacs.ConveyorRelay, TelemetryValueKind.Bool, this.RelayOn ? 1.0 : 0.0, timestampUtc);

        // this loop reports every relay battery from the scripted profile so no random numbers are used and the curves still match the backfill
        for (int i = 0; i < DeviceMacs.Relays.Length; i++)
        {
            string relayMac = DeviceMacs.Relays[i];
            AddReading(list, droppedMacs, relayMac, TelemetryValueKind.Float, RelayBatteryProfile.BatteryPercent(relayMac, tick), timestampUtc);
        }

        this.PackingEastBattery = RelayBatteryProfile.BatteryPercent(DeviceMacs.RelayPackingEast, tick);

        return list;

    }

    //------------------------------
    // this method opens the packing floor dock door so damp air pushes humidity out of its safe range
    public void OpenDockDoor()
    {

        // this if statement ignores the trigger while the door is already open
        if (this.DockDoorStep < 0)
        {
            this.DockDoorStep = 0;
        }

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method gives the humidity lift for each minute the dock door has been open
    // returns a lift that climbs 4 points a minute up to 24 and then falls back to 0
    private static double DockDoorLift(int step)
    {

        // this if statement climbs while the door stands open
        if (step <= 5)
        {
            return (step + 1) * 4.0;
        }

        return Math.Max(24.0 - ((step - 5) * 6.0), 0.0);

    }

    //------------------------------
    // this helper method adds a single reading batch unless the device has been dropped offline
    private static void AddReading(List<TelemetryBatchDto> list, HashSet<string> droppedMacs, string macAddress, TelemetryValueKind kind, double value, DateTime timestampUtc)
    {

        // this if statement skips sending readings for a device that has been taken offline
        if (droppedMacs.Contains(macAddress))
        {
            return;
        }

        list.Add(new TelemetryBatchDto
        {
            MacAddress = macAddress,
            ValueKind = kind,
            Batches = new double[][] { new double[] { value } },
            StartedUtc = timestampUtc,
            IntervalSeconds = 60,
            Priority = PacketPriority.Standard
        });

    }

    //------------------------------
    // this method reads an override for a device or falls back to the scripted value
    // returns the value the device should report
    private static double ReadOverride(IReadOnlyDictionary<string, double> overrides, string macAddress, double scripted)
    {

        // this if statement lets an operator command win over the device script
        if (overrides.TryGetValue(macAddress, out double commanded))
        {
            return commanded;
        }

        return scripted;

    }

    //------------------------------
    // this method builds a deliberate power spike packet flagged critical by the device
    // returns the spike batch
    public static TelemetryBatchDto CreatePowerSpike(DateTime timestampUtc)
    {

        return new TelemetryBatchDto
        {
            MacAddress = DeviceMacs.MotorPower,
            ValueKind = TelemetryValueKind.Int,
            Batches = new double[][] { new double[] { 1650 } },
            StartedUtc = timestampUtc,
            IntervalSeconds = 60,
            Priority = PacketPriority.Critical
        };

    }

    //------------------------------
    // this method builds a burst of standard foot traffic packets spread across one simulated minute
    // returns the burst batches
    public static List<TelemetryBatchDto> CreateBurst(DateTime tickTimestampUtc, int size)
    {

        List<TelemetryBatchDto> burst = new List<TelemetryBatchDto>(size);
        // this loop creates staggered readings spread across the simulated minute
        for (int i = 0; i < size; i++)
        {
            double value = 12 + (i % 14);
            DateTime readingTime = tickTimestampUtc.AddMilliseconds(i * (55000.0 / size));
            burst.Add(new TelemetryBatchDto
            {
                MacAddress = DeviceMacs.FootTraffic,
                ValueKind = TelemetryValueKind.Int,
                Batches = new double[][] { new double[] { value } },
                StartedUtc = readingTime,
                IntervalSeconds = 60,
                Priority = PacketPriority.Standard
            });
        }

        return burst;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
