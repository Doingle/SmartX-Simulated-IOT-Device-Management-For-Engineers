namespace SmartX.DeviceSimulator.Contracts;

using SmartX.Core.Enums;

/// <summary>
/// dto representing a batch of readings posted by a simulated device
/// </summary>
public class TelemetryBatchDto
{
    public string MacAddress { get; set; } = string.Empty;
    public TelemetryValueKind ValueKind { get; set; }
    public double[][] Batches { get; set; } = Array.Empty<double[]>();
    public DateTime StartedUtc { get; set; }
    public int IntervalSeconds { get; set; }
    public PacketPriority Priority { get; set; }
}

/// <summary>
/// dto representing an accepted telemetry response from the gateway api
/// </summary>
public class TelemetryAcceptedDto
{
    public string Lane { get; set; } = string.Empty;
    public int Severity { get; set; }
    public int StandardQueueDepth { get; set; }
    public int CriticalQueueDepth { get; set; }
}

/// <summary>
/// dto representing the gateway simulation clock state
/// </summary>
public class SimulationClockDto
{
    public DateTime CurrentUtc { get; set; }
    public int IntervalSeconds { get; set; }
}

/// <summary>
/// dto representing a device override commanded by an operator
/// </summary>
public class DeviceOverrideDto
{
    public string MacAddress { get; set; } = string.Empty;
    public double? OverrideState { get; set; }
}

/// <summary>
/// dto representing unreachable devices returned by the gateway reachability endpoint
/// </summary>
public class ReachabilityDto
{
    public List<string> UnreachableIds { get; set; } = new List<string>();
}
