namespace Krakenar.Core;

public sealed class EntityNotFoundException : Exception
{
  public EntityNotFoundException(IEntityProvider2 provider, string propertyName)
    : this(provider.GetEntityKey(), propertyName)
  {
  }

  public EntityNotFoundException(EntityKey entity, string propertyName)
    : this(entity.RealmId?.ToGuid(), entity.Type, entity.Id, propertyName)
  {
  }

  public EntityNotFoundException(Guid? realmId, string type, Guid id, string propertyName) // TODO(fpion): remove this
    : this(realmId, type, id.ToString(), propertyName)
  {
  }

  public EntityNotFoundException(Guid? realmId, string type, string attemptedValue, string propertyName) // TODO(fpion): remove this
    : base("The specified entity was not found.")
  {
    Data["RealmId"] = realmId;
    Data["EntityType"] = type;
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
