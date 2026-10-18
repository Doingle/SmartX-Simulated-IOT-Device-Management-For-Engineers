namespace SmartX.Core.Devices;

/// <summary>
/// in memory registry of live devices keyed by MAC address for constant time lookups
/// </summary>
public class DeviceRegistry
{
    #region Fields

    // this dictionary uses an ordinal ignore case comparer so aa:bb and AA:BB resolve to the same device
    private readonly Dictionary<string, DeviceState> DevicesByMac = new Dictionary<string, DeviceState>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Guid, string> MacBySensorId = new Dictionary<Guid, string>();
    private readonly object SyncRoot = new object();

    #endregion

    #region Properties

    // count
    public int Count
    {
        get
        {
            lock (this.SyncRoot)
            {
                return this.DevicesByMac.Count;
            }
        }
    }

    #endregion

    #region Constructors

    // initialises a new device registry instance
    public DeviceRegistry()
    {
    }

    #endregion

    #region Methods

    //------------------------------
    // this method normalises a MAC address string to trimmed upper case
    // returns the normalised MAC address
    public static string NormaliseMac(string macAddress)
    {

        return (macAddress ?? string.Empty).Trim().ToUpperInvariant();

    }

    //------------------------------
    // this method registers or updates a device state keyed by its normalised MAC address
    public void Register(DeviceState device)
    {

        string normalisedMac = NormaliseMac(device.MacAddress);
        device.MacAddress = normalisedMac;

        lock (this.SyncRoot)
        {
            // this if statement removes any stale MAC entry if the sensor was previously registered with a different MAC
            if (this.MacBySensorId.TryGetValue(device.SensorId, out string? oldMac) &&
                !string.Equals(oldMac, normalisedMac, StringComparison.OrdinalIgnoreCase))
            {
                this.DevicesByMac.Remove(oldMac);
            }

            this.DevicesByMac[normalisedMac] = device;
            this.MacBySensorId[device.SensorId] = normalisedMac;
        }

    }

    //------------------------------
    // this method checks whether a device with the specified MAC address is registered
    // returns true if the MAC address is registered
    public bool ContainsMac(string macAddress)
    {

        string normalisedMac = NormaliseMac(macAddress);

        lock (this.SyncRoot)
        {
            return this.DevicesByMac.ContainsKey(normalisedMac);
        }

    }

    //------------------------------
    // this method resolves the MAC address for a given sensor identifier
    // returns true when the sensor identifier was found
    public bool TryResolveMac(Guid sensorId, out string macAddress)
    {

        lock (this.SyncRoot)
        {
            if (this.MacBySensorId.TryGetValue(sensorId, out string? foundMac))
            {
                macAddress = foundMac;
                return true;
            }
        }

        macAddress = string.Empty;
        return false;

    }

    //------------------------------
    // this method safely reads projected device state under the lock
    // returns true when the device exists
    public bool TryRead<TResult>(string macAddress, Func<DeviceState, TResult> reader, out TResult result)
    {

        string normalisedMac = NormaliseMac(macAddress);

        lock (this.SyncRoot)
        {
            if (this.DevicesByMac.TryGetValue(normalisedMac, out DeviceState? device))
            {
                result = reader(device);
                return true;
            }
        }

        result = default!;
        return false;

    }

    //------------------------------
    // this method applies an update action to a registered device state under the lock
    // returns true when the device exists and was updated
    public bool TryUpdate(string macAddress, Action<DeviceState> update)
    {

        string normalisedMac = NormaliseMac(macAddress);

        lock (this.SyncRoot)
        {
            if (this.DevicesByMac.TryGetValue(normalisedMac, out DeviceState? device))
            {
                update(device);
                return true;
            }
        }

        return false;

    }

    //------------------------------
    // this method projects all registered devices into a list under the lock
    // returns a snapshot list of projected device states
    public List<TResult> ReadAll<TResult>(Func<DeviceState, TResult> reader)
    {

        List<TResult> results = new List<TResult>();

        lock (this.SyncRoot)
        {
            // this loop projects every registered device state safely within the lock
            foreach (DeviceState device in this.DevicesByMac.Values)
            {
                results.Add(reader(device));
            }
        }

        return results;

    }

    //------------------------------
    // this method checks whether an operator is holding an on off relay at a location switched off
    // returns true when such a relay exists at the location
    public bool IsRelayHeldOff(int locationNodeId)
    {

        lock (this.SyncRoot)
        {
            // this loop is a linear scan because only a handful of actuators exist per site and it runs once per batch
            foreach (DeviceState device in this.DevicesByMac.Values)
            {
                if (device.IsActuator
                    && device.LocationNodeId == locationNodeId
                    && device.OverrideState.HasValue
                    && device.OverrideState.Value == 0
                    && string.Equals(device.Unit, "on/off", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;

    }

    #endregion
}
//------------------------------EOF------------------------------\\
