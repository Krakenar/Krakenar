namespace Krakenar.Core.Users;

public sealed class IncorrectUserPasswordException : Exception
{
  public IncorrectUserPasswordException(UserAggregate user)
    : base("The specified password did not match the user.")
  {
    Data["RealmId"] = user.RealmId?.ToGuid();
    Data["UserId"] = user.EntityId;
  }
}
