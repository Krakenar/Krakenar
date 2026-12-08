namespace Krakenar.Core.Roles.Events;

public sealed class RoleCreated : HistoryEvent
{
  public Guid? RealmId { get; }
  public string UniqueName { get; }

  public RoleCreated(Guid? realmId, string uniqueName)
  {
    RealmId = realmId;
    UniqueName = uniqueName;
  }
}
