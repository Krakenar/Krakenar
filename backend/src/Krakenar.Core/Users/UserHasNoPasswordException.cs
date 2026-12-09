namespace Krakenar.Core.Users;

public sealed class UserHasNoPasswordException : Exception
{
  public UserHasNoPasswordException(UserAggregate user)
  {
    // TODO(fpion): implement
  }

  public UserHasNoPasswordException(Guid? realmId, Guid userId)
    : base("The specified user has no password.")
  {
    Data["RealmId"] = realmId;
    Data["UserId"] = userId;
  }
}
