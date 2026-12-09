namespace Krakenar.Core.Sessions.Events;

public sealed class SessionCreated : HistoryEvent
{
  public Guid UserId { get; }
  public IReadOnlyDictionary<string, string> CustomAttributes { get; }

  public SessionCreated(Guid userId, IReadOnlyDictionary<string, string> customAttributes)
  {
    UserId = userId;
    CustomAttributes = customAttributes;
  }
}
