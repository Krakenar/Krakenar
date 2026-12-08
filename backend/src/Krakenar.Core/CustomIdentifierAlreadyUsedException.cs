namespace Krakenar.Core;

public sealed class CustomIdentifierAlreadyUsedException : Exception
{
  public CustomIdentifierAlreadyUsedException(Guid? realmId, string entityType, Guid entityId, Guid conflictId, string attemptedKey, string attemptedValue)
    : base("The specified custom identifier is already used.")
  {
    Data["RealmId"] = realmId;
    Data["EntityType"] = entityType;
    Data["EntityId"] = entityId;
    Data["ConflictId"] = conflictId;
    Data["AttemptedKey"] = attemptedKey;
    Data["AttemptedValue"] = attemptedValue;
  }
}
