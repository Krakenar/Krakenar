using Krakenar.Core.Actors;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Permissions;

public sealed class PermissionDeniedException : Exception
{
  public PermissionDeniedException(ActingParty? party, string action, EntityKey? entity, RealmId? realmId)
    : base("The specified permission was denied.")
  {
    Data["Principal"] = party?.Principal.Value;
    Data["Subject"] = party?.Subject?.Value;
    Data["Action"] = action;
    Data["Resource"] = entity?.ToString();
    Data["RealmId"] = realmId?.ToGuid();
  }
}
