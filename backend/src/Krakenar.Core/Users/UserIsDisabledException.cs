namespace Krakenar.Core.Users;

public sealed class UserIsDisabledException : Exception
{
  public UserIsDisabledException(UserAggregate user)
    : base("The specified user is disabled.")
  {
    Data["RealmId"] = user.RealmId?.ToGuid();
    Data["UserId"] = user.EntityId;
  }
}
