namespace Krakenar.Core.Sessions.Events;

public class SessionRenewed : HistoryEvent
{
  public string SecretHash { get; }
  public Change<IReadOnlyDictionary<string, string>> CustomAttibutes { get; }

  public SessionRenewed(string secretHash, Change<IReadOnlyDictionary<string, string>> customAttributes)
  {
    SecretHash = secretHash;
    CustomAttibutes = customAttributes;
  }
}
