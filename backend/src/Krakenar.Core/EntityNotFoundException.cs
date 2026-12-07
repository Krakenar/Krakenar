namespace Krakenar.Core;

public class EntityNotFoundException : Exception
{
  public EntityNotFoundException(Guid? realmId, string type, Guid id, string propertyName)
    : base("The specified entity was not found.")
  {
    Data["RealmId"] = realmId;
    Data["EntityType"] = type;
    Data["EntityId"] = id;
    Data["PropertyName"] = propertyName;
  }
}
