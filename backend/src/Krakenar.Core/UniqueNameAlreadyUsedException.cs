using Krakenar.Core.Contents;
using Krakenar.Core.Fields;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.Core.Templates;
using Krakenar.Core.Users;

namespace Krakenar.Core;

public sealed class UniqueNameAlreadyUsedException : ConflictException
{
  public UniqueNameAlreadyUsedException(ContentType contentType, ContentTypeId conflictId)
    : this(contentType.RealmId, ContentType.EntityType, contentType.EntityId, conflictId.EntityId, contentType.UniqueName.Value, nameof(ContentType.UniqueName))
  {
    RealmMismatchException.ThrowIfMismatch(contentType, conflictId);
  }

  public UniqueNameAlreadyUsedException(FieldType fieldType, FieldTypeId conflictId)
    : this(fieldType.RealmId, FieldType.EntityType, fieldType.EntityId, conflictId.EntityId, fieldType.UniqueName.Value, nameof(FieldType.UniqueName))
  {
    RealmMismatchException.ThrowIfMismatch(fieldType, conflictId);
  }

  public UniqueNameAlreadyUsedException(Role role, RoleId conflictId)
    : this(role.RealmId, Role.EntityType, role.EntityId, conflictId.EntityId, role.UniqueName.Value, nameof(Role.UniqueName))
  {
    RealmMismatchException.ThrowIfMismatch(role, conflictId);
  }

  public UniqueNameAlreadyUsedException(Template template, TemplateId conflictId)
    : this(template.RealmId, Template.EntityType, template.EntityId, conflictId.EntityId, template.UniqueName.Value, nameof(Template.UniqueName))
  {
    RealmMismatchException.ThrowIfMismatch(template, conflictId);
  }

  public UniqueNameAlreadyUsedException(User user, UserId conflictId)
  : this(user.RealmId, User.EntityType, user.EntityId, conflictId.EntityId, user.UniqueName.Value, nameof(User.UniqueName))
  {
    RealmMismatchException.ThrowIfMismatch(user, conflictId);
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
