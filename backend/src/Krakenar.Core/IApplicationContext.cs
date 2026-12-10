using Krakenar.Contracts.Settings;
using Krakenar.Core.Realms;
using Krakenar.EventSourcing;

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
