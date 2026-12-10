using Krakenar.Core.Actors;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Permissions;

public sealed class PermissionDeniedException : Exception
{
  public PermissionDeniedException(ActingParty? party, string action, EntityKey? entity, RealmId? realmId)
    : base("The specified permission was denied.")
  {
    // TODO(fpion): Data["Principal"] = party?.Principal.GetActorId();
    // TODO(fpion): Data["Subject"] = party?.Subject?.GetActorId();
    Data["Action"] = action;
    Data["Resource"] = entity?.ToString();
    Data["RealmId"] = realmId?.ToGuid();
  }
}
