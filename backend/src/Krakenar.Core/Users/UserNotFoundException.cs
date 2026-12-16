using Krakenar.Core.Realms;

namespace Krakenar.Core.Users;

public sealed class UserNotFoundException : UnauthorizedException
{
  public UserNotFoundException(RealmId? realmId, string attemptedValue, string propertyName)
    : base("The specified user was not found.")
  {
    Data["RealmId"] = realmId?.ToGuid();
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
