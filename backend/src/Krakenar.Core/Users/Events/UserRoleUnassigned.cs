namespace Krakenar.Core.Users.Events;

public class UserRoleUnassigned : HistoryEvent
{
  public Guid RoleId { get; }

  public UserRoleUnassigned(Guid roleId)
  {
    RoleId = roleId;
  }
}
