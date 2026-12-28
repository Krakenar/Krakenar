using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Tokens;

namespace Krakenar.Core;

public interface IApplicationContext
{
  ActingParty Party { get; }
  DateTime Timestamp { get; }

  string BaseUrl { get; }

  RealmDto? Realm { get; }
  RealmId? RealmId { get; }
  int? RealmRowId { get; }
  SigningKey SigningKey { get; }
  IUniqueNameSettings UniqueNameSettings { get; }
  IPasswordSettings PasswordSettings { get; }
  bool RequireUniqueEmail { get; }
  bool RequireConfirmedAccount { get; }
}
