namespace Krakenar.Core.Roles.Events;

public class RoleUniqueNameChanged : HistoryEvent
{
  public Change<string> UniqueName { get; }

  public RoleUniqueNameChanged(Change<string> uniqueName)
  {
    UniqueName = uniqueName;
  }
}
