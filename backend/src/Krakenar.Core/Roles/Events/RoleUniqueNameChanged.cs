namespace Krakenar.Core.Roles.Events;

public sealed class RoleUniqueNameChanged : HistoryEvent
{
  public Change<string> UniqueName { get; }

  public RoleUniqueNameChanged(Change<string> uniqueName)
  {
    UniqueName = uniqueName;
  }
}
