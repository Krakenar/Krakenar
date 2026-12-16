namespace Krakenar.Core.Users;

public sealed class UserIsNotConfirmedException : UnauthorizedException
{
  public UserIsNotConfirmedException(User user)
    : base("The specified user is not confirmed.")
  {
    Data["RealmId"] = user.RealmId?.ToGuid();
    Data["UserId"] = user.EntityId;
  }
}
