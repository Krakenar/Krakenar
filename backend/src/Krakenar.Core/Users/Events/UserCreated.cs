namespace Krakenar.Core.Users.Events;

public class UserCreated : HistoryEvent
{
  public Guid? RealmId { get; }
  public string UniqueName { get; }

  public UserCreated(Guid? realmId, string uniqueName)
  {
    RealmId = realmId;
    UniqueName = uniqueName;
  }
}
