namespace SmartX.Api.Contracts;

/// <summary>
/// dto representing file attachment details for a sensor
/// </summary>
public class AttachmentDto
{
    public int Id { get; set; }
    public Guid SensorId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedUtc { get; set; }
}
