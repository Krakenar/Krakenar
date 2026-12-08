using Krakenar.Core.Actors;

namespace Krakenar.Core.Permissions;

public sealed class PermissionDeniedException : Exception
{
  public PermissionDeniedException(ActingParty? party, string action, EntityId? entity, Guid? realmId)
    : base("The specified permission was denied.")
  {
    Data["Principal"] = party?.Principal.GetActorId();
    Data["Subject"] = party?.Subject?.GetActorId();
    Data["Action"] = action;
    Data["Resource"] = entity?.ToString();
    Data["RealmId"] = realmId;
  }
}
