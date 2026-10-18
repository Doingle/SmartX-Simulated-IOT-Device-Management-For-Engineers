namespace SmartX.Api.Data.Entities;

/// <summary>
/// entity representing one manual override command issued by an operator
/// </summary>
public class CommandEntity
{
    public long Id { get; set; }
    public string Label { get; set; } = string.Empty;
    public DateTime IssuedUtc { get; set; }
    public bool IsUndone { get; set; }
    public DateTime? UndoneUtc { get; set; }
    public List<CommandChangeEntity> Changes { get; set; } = new List<CommandChangeEntity>();
}
