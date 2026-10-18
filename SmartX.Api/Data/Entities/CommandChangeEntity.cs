namespace SmartX.Api.Data.Entities;

/// <summary>
/// entity representing one device change inside an override command
/// </summary>
public class CommandChangeEntity
{
    public long Id { get; set; }
    public long CommandId { get; set; }
    public CommandEntity? Command { get; set; }
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public double? PreviousState { get; set; }
    public double? NewState { get; set; }
    public int SequenceIndex { get; set; }
}
