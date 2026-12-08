namespace Krakenar.Core.Users.Events;

public class UserRoleAssigned : HistoryEvent
{
  public Guid RoleId { get; }

  public UserRoleAssigned(Guid roleId)
  {
    RoleId = roleId;
  }
}
