namespace Krakenar.Core.Users;

public sealed class UserNotFoundException : Exception
{
  public UserNotFoundException(Guid? realmId, string attemptedValue, string propertyName)
    : base("The specified user could not be found.")
  {
    Data["RealmId"] = realmId;
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
