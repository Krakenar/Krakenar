using Bogus;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;

namespace Krakenar.Builders;

public class RealmBuilder
{
  private readonly Faker _faker = new();

  private string? _uniqueSlug;
  private SigningKey? _signingKey;
  private UniqueNameSettings? _uniqueNameSettings;
  private PasswordSettings? _passwordSettings;
  private bool? _requireUniqueEmail;
  private bool? _requireConfirmedAccount;
  private Guid? _id;
  private DateTime? _createdOn;
  private ActingParty? _party;

  public RealmBuilder WithUniqueSlug(string uniqueSlug)
  {
    _uniqueSlug = uniqueSlug;
    return this;
  }

  public RealmBuilder WithSigningKey(SigningKey signingKey)
  {
    _signingKey = signingKey;
    return this;
  }

  public RealmBuilder WithUniqueNameSettings(UniqueNameSettings settings)
  {
    _uniqueNameSettings = settings;
    return this;
  }

  public RealmBuilder WithPasswordSettings(PasswordSettings settings)
  {
    _passwordSettings = settings;
    return this;
  }

  public RealmBuilder WithRequireUniqueEmail(bool requireUniqueEmail)
  {
    _requireUniqueEmail = requireUniqueEmail;
    return this;
  }

  public RealmBuilder WithRequireConfirmedAccount(bool requireConfirmedAccount)
  {
    _requireConfirmedAccount = requireConfirmedAccount;
    return this;
  }

  public RealmBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public RealmBuilder WithCreatedOn(DateTime createdOn)
  {
    _createdOn = createdOn;
    return this;
  }

  public RealmBuilder WithParty(ActingParty party)
  {
    _party = party;
    return this;
  }

  public Realm Build()
  {
    RealmId realmId = new(_id ?? Guid.NewGuid());
    Slug uniqueSlug = new(_uniqueSlug ?? _faker.Internet.DomainWord());
    SigningKey signingKey = _signingKey ?? new SigningKey(Guid.NewGuid().ToString("N"));
    return new Realm(
      realmId,
      uniqueSlug,
      signingKey,
      _uniqueNameSettings,
      _passwordSettings,
      _requireUniqueEmail ?? true,
      _requireConfirmedAccount ?? true,
      _createdOn,
      _party);
  }
}
