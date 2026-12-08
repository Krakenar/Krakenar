using Krakenar.Contracts.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;

namespace Krakenar.Core;

public interface IApplicationContext
{
  ActingParty Party { get; }

  Realm? Realm { get; }
  IUniqueNameSettings UniqueNameSettings { get; }
  IPasswordSettings PasswordSettings { get; }
  bool RequireUniqueEmail { get; }
  bool RequireConfirmedAccount { get; }

  Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
