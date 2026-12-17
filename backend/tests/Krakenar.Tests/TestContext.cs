using Krakenar.Contracts.Settings;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;

namespace Krakenar;

public sealed class TestContext : IApplicationContext
{
  public ActingParty Party { get; set; } = new ActingParty(ActorId.System, Subject: null);
  public DateTime Timestamp { get; } = DateTime.Now;

  public Realm? Realm { get; set; }
  public RealmId? RealmId => Realm?.Id;
  public int? RealmRowId { get; set; }
  public SigningKey SigningKey => Realm?.SigningKey ?? new("0123456789abcdef0123456789abcdef");
  public IUniqueNameSettings UniqueNameSettings => Realm?.UniqueNameSettings ?? new UniqueNameSettings();
  public IPasswordSettings PasswordSettings => Realm?.PasswordSettings ?? new PasswordSettings();
  public bool RequireUniqueEmail => Realm?.RequireUniqueEmail ?? false;
  public bool RequireConfirmedAccount => Realm?.RequireConfirmedAccount ?? false;
}
