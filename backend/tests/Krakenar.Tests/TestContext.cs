using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Settings;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;

namespace Krakenar;

public sealed class TestContext : IApplicationContext
{
  public ActingParty Party { get; set; } = new ActingParty(ActorId.System, Subject: null);
  public DateTime Timestamp { get; } = DateTime.UtcNow;

  public string BaseUrl { get; set; } = "https://localhost";

  public IEncryptionManager? EncryptionManager { get; set; }

  public Realm? Realm { get; set; }
  RealmDto? IApplicationContext.Realm => Realm is null ? null : new RealmDto
  {
    Id = Realm.Id.ToGuid(),
    UniqueSlug = Realm.UniqueSlug.Value,
    Url = Realm.Url?.Value
  };
  public RealmId? RealmId => Realm?.Id;
  public int? RealmRowId { get; set; }
  public SigningKey SigningKey
  {
    get
    {
      if (Realm is null)
      {
        return new("0123456789abcdef0123456789abcdef");
      }

      IEncryptionManager encryptionManager = EncryptionManager
        ?? throw new InvalidOperationException("The encryption manager has not been initialized.");
      return new SigningKey(encryptionManager.Decrypt(Realm.SigningKey.Value));
    }
  }
  public IUniqueNameSettings UniqueNameSettings => Realm?.UniqueNameSettings ?? new UniqueNameSettings();
  public IPasswordSettings PasswordSettings => Realm?.PasswordSettings ?? new PasswordSettings();
  public bool RequireUniqueEmail => Realm?.RequireUniqueEmail ?? false;
  public bool RequireConfirmedAccount => Realm?.RequireConfirmedAccount ?? false;
}
