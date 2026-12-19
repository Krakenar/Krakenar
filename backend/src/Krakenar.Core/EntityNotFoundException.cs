using Krakenar.Core.Realms;

namespace Krakenar.Core;

public sealed class EntityNotFoundException : NotFoundException
{
  public EntityNotFoundException(IEntityProvider provider, string propertyName)
    : this(provider.GetEntityKey(), propertyName)
  {
  }

  public EntityNotFoundException(EntityKey entity, string propertyName)
    : this(entity.RealmId, entity.Type, entity.Id.ToString(), propertyName)
  {
  }

  public EntityNotFoundException(RealmId? realmId, string type, string attemptedValue, string propertyName)
    : base("The specified entity was not found.")
  {
    Data["RealmId"] = realmId?.ToGuid();
    Data["EntityType"] = type;
    Data["AttemptedValue"] = attemptedValue;
    Data["PropertyName"] = propertyName;
  }
}
