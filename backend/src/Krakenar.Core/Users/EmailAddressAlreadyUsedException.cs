namespace Krakenar.Core.Users;

public sealed class EmailAddressAlreadyUsedException : Exception
{
  public EmailAddressAlreadyUsedException(Guid? realmId, Guid userId, IEnumerable<Guid> conflictIds, string attemptedValue, string propertyName)
    : base("The specified email address is already used.")
  {
    Data["RealmId"] = realmId;
    Data["UserId"] = userId;
    Data["ConflictIds"] = conflictIds.Distinct().OrderBy(id => id).ToArray();
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
