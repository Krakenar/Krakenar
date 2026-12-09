namespace Krakenar.Core.Sessions.Events;

public sealed class SessionRenewed : HistoryEvent
{
  public Change<IReadOnlyDictionary<string, string>> CustomAttibutes { get; }

  public SessionRenewed(Change<IReadOnlyDictionary<string, string>> customAttributes)
  {
    CustomAttibutes = customAttributes;
  }
}
