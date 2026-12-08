namespace Krakenar.Core.Users;

public sealed class UserIsNotConfirmedException : Exception
{
  public UserIsNotConfirmedException(Guid? realmId, Guid userId)
    : base("The specified user is not confirmed.")
  {
    Data["RealmId"] = realmId;
    Data["UserId"] = userId;
  }
}
