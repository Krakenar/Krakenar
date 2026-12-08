namespace Krakenar.Core.Sessions.Events;

public sealed class SessionCreated : HistoryEvent
{
  public Guid UserId { get; }
  public string? SecretHash { get; }
  public IReadOnlyDictionary<string, string> CustomAttributes { get; }

  public SessionCreated(Guid userId, string? secretHash, IReadOnlyDictionary<string, string> customAttributes)
  {
    UserId = userId;
    SecretHash = secretHash;
    CustomAttributes = customAttributes;
  }
}
