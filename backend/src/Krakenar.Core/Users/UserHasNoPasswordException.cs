namespace Krakenar.Core.Users;

public sealed class UserHasNoPasswordException : Exception
{
  public UserHasNoPasswordException(User user)
    : base("The specified user has no password.")
  {
    Data["RealmId"] = user.RealmId?.ToGuid();
    Data["UserId"] = user.EntityId;
  }
}
