namespace Krakenar.Core;

public sealed class EntityNotFoundException : Exception
{
  public EntityNotFoundException(Guid? realmId, string type, Guid id, string propertyName)
    : this(realmId, type, id.ToString(), propertyName)
  {
  }
  public EntityNotFoundException(Guid? realmId, string type, string attemptedValue, string propertyName)
    : base("The specified entity was not found.")
  {
    Data["RealmId"] = realmId;
    Data["EntityType"] = type;
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
