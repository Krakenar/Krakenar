namespace Krakenar.EventSourcing;

public abstract record DomainEvent
{
  public long Version { get; set; }
  public DateTime OccurredOn { get; set; }
  public ActorId? Principal { get; set; }
  public ActorId? Subject { get; set; } // TODO(fpion): should be a UserId
}
