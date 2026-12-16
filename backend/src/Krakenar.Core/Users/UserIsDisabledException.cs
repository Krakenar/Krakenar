namespace Krakenar.Core.Users;

public sealed class UserIsDisabledException : UnauthorizedException
{
  public UserIsDisabledException(User user)
    : base("The specified user is disabled.")
  {
    Data["RealmId"] = user.RealmId?.ToGuid();
    Data["UserId"] = user.EntityId;
  }
}
