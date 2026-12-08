namespace Krakenar.Core;

public sealed class UniqueNameAlreadyUsedException : Exception
{
  public UniqueNameAlreadyUsedException(Guid? realmId, string entityType, Guid entityId, Guid conflictId, string attemptedValue, string propertyName)
    : base("The specified unique name is already used.")
  {
    Data["RealmId"] = realmId;
    Data["EntityType"] = entityType;
    Data["EntityId"] = entityId;
    Data["ConflictId"] = conflictId;
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
