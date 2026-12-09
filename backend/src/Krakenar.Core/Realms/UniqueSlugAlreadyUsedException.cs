namespace Krakenar.Core.Realms;

public sealed class UniqueSlugAlreadyUsedException : Exception
{
  public UniqueSlugAlreadyUsedException(Guid realmId, Guid conflictId, string attemptedValue, string propertyName)
    : base("The specified unique slug is already used.")
  {
    Data["RealmId"] = realmId;
    Data["ConflictId"] = conflictId;
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
