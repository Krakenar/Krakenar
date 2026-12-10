using Krakenar.Contracts.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;

namespace Krakenar.Core;

public interface IApplicationContext
{
  EventSourcing.ActingParty ActingParty { get; }
  ActingParty Party { get; }
  DateTime Timestamp { get; }

  Realm? Realm { get; }
  RealmId? RealmId { get; }
  IUniqueNameSettings UniqueNameSettings { get; }
  IPasswordSettings PasswordSettings { get; }
  bool RequireUniqueEmail { get; }
  bool RequireConfirmedAccount { get; }

  Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
