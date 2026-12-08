namespace Krakenar.Core.Users;

public sealed class IncorrectUserPasswordException : Exception
{
  public IncorrectUserPasswordException(Guid? realmId, Guid userId, string attemptedPassword)
    : base("The specified password did not match the user.")
  {
    Data["RealmId"] = realmId;
    Data["UserId"] = userId;
    Data["AttemptedPassword"] = attemptedPassword;
  }
}
