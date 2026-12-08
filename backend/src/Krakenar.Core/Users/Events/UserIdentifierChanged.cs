namespace Krakenar.Core.Users.Events;

public class UserIdentifierChanged : HistoryEvent
{
  public string Key { get; }
  public Change<string> Value { get; }

  public UserIdentifierChanged(string key, Change<string> value)
  {
    Key = key;
    Value = value;
  }
}
