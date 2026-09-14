namespace SmartX.Interface.Contracts;

// client dto for creating a location node
public class LocationCreateDto
{
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
}

// client dto for location node responses
public class LocationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? ParentId { get; set; }
}

// client dto for registering a sensor
public class SensorRegistrationDto
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int LocationNodeId { get; set; }
}

// client dto for sensor details responses
public class SensorDto
{
    public Guid Id { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int LocationNodeId { get; set; }
    public string LocationPath { get; set; } = string.Empty;
    public DateTime? LastSeenUtc { get; set; }
    public bool IsConnected { get; set; }
    public bool HasEverReported { get; set; }
}

// client dto for batch telemetry uplinks
public class TelemetryBatchDto
{
    public Guid SensorId { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public double[][] Batches { get; set; } = Array.Empty<double[]>();
    public DateTime StartedUtc { get; set; }
    public int IntervalSeconds { get; set; }
}

// client dto for historical telemetry reading responses
public class TelemetryReadingDto
{
    public long Id { get; set; }
    public Guid SensorId { get; set; }
    public DateTime TimestampUtc { get; set; }
    public double Value { get; set; }
    public TelemetryValueKind ValueKind { get; set; }
    public bool IsAnomaly { get; set; }
    public string? AnomalyReason { get; set; }
    public Guid BatchId { get; set; }
    public int SequenceIndex { get; set; }
}

// client dto for sensor attachment responses
public class AttachmentDto
{
    public int Id { get; set; }
    public Guid SensorId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedUtc { get; set; }
}
//------------------------------EOF------------------------------\\