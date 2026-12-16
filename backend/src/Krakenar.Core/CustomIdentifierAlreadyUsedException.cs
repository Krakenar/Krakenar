using Krakenar.Core.Users;

namespace Krakenar.Core;

public sealed class CustomIdentifierAlreadyUsedException : ConflictException
{
  public CustomIdentifierAlreadyUsedException(User user, UserId conflictId, Identifier attemptedKey, CustomIdentifierValue attemptedValue)
    : base("The specified custom identifier is already used.")
  {
    RealmMismatchException.ThrowIfMismatch(user, conflictId);

    Data["RealmId"] = user.RealmId?.ToGuid();
    Data["EntityType"] = User.EntityType;
    Data["EntityId"] = user.EntityId;
    Data["ConflictId"] = conflictId.EntityId;
    Data["AttemptedKey"] = attemptedKey.Value;
    Data["AttemptedValue"] = attemptedValue.Value;
  }
}
