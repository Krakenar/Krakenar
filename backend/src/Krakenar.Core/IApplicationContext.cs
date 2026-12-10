using Krakenar.Contracts.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;

namespace Krakenar.Core;

public interface IApplicationContext
{
  ActingParty Party { get; }
  DateTime Timestamp { get; }

  RealmId? RealmId { get; }
  IUniqueNameSettings UniqueNameSettings { get; }
  IPasswordSettings PasswordSettings { get; }
  bool RequireUniqueEmail { get; }
  bool RequireConfirmedAccount { get; }
}
