namespace SmartX.Api.Data.Entities;

/// <summary>
/// entity representing a sensor attachment file record
/// </summary>
public class AttachmentEntity
{
    public int Id { get; set; }
    public Guid SensorId { get; set; }
    public SensorEntity? Sensor { get; set; }
    public string StoredPath { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedUtc { get; set; }
    public bool IsEncrypted { get; set; } = true;
}
