namespace Krakenar.Core.Users.Events;

public sealed class UserUniqueNameChanged : HistoryEvent
{
  public Change<string> UniqueName { get; }

  public UserUniqueNameChanged(Change<string> uniqueName)
  {
    UniqueName = uniqueName;
  }
}
