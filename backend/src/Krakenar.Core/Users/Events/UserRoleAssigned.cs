namespace Krakenar.Core.Users.Events;

public sealed class UserRoleAssigned : HistoryEvent
{
  public Guid RoleId { get; }

  public UserRoleAssigned(Guid roleId)
  {
    RoleId = roleId;
  }
}
