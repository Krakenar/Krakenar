using Krakenar.Core.Realms;
using Krakenar.Core.Roles;

namespace Krakenar.Core;

public sealed class UniqueNameAlreadyUsedException : Exception
{
  public UniqueNameAlreadyUsedException(Role role, RoleId conflictId)
    : this(role.RealmId, Role.EntityType, role.EntityId, conflictId.EntityId, role.UniqueName.Value, nameof(Role.UniqueName))
  {
    RealmMismatchException.ThrowIfMismatch(role, conflictId);
  }

  private UniqueNameAlreadyUsedException(RealmId? realmId, string entityType, Guid entityId, Guid conflictId, string attemptedValue, string propertyName)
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
