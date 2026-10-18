namespace SmartX.Api.Data.Entities;

using SmartX.Core.Enums;

/// <summary>
/// entity representing one logged search command or alert observation
/// </summary>
public class ActionEventEntity
{
    public long Id { get; set; }
    public DateTime OccurredUtc { get; set; }
    public ActionEventKind Kind { get; set; }
    public string Token { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string? MacAddress { get; set; }
}
