namespace Krakenar.Core.Users;

public sealed class UserIsDisabledException : Exception
{
  public UserIsDisabledException(Guid? realmId, Guid userId)
    : base("The specified user is disabled.")
  {
    Data["RealmId"] = realmId;
    Data["UserId"] = userId;
  }
}
