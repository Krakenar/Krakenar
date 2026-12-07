namespace Krakenar.Core;

public abstract class HistoryEvent
{
  public Guid Id { get; set; } = Guid.NewGuid();

  public string EntityId { get; set; } = string.Empty;
  public long Version { get; set; }

  public DateTime OccurredOn { get; set; } = DateTime.Now;
  public string? Principal { get; set; }
  public string? Subject { get; set; }

  public override bool Equals(object? obj) => obj is HistoryEvent @event && @event.Id == Id;
  public override int GetHashCode() => Id.GetHashCode();
  public override string ToString() => $"{base.ToString()} (Id={Id})";
}
