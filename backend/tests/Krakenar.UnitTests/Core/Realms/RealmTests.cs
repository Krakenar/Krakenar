using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Encryption;
using Krakenar.Core.Realms.Events;
using Krakenar.Core.Settings;
using Logitar;

namespace Krakenar.Core.Realms;

[Trait(Traits.Category, Categories.Unit)]
public class RealmTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct a realm from its slug, secret, settings and identifier.")]
  public void Given_Arguments_When_ctor_Then_Realm()
  {
    Guid id = _faker.Random.Guid();
    DateTime createdOn = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Local);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();
    UniqueNameSettings uniqueNameSettings = new("abc");
    PasswordSettings passwordSettings = new(10, 3, false, true, false, true, "PBKDF2");

    Realm realm = new(
      new Slug("  Acme-Corp  "),
      new EncryptedString("encrypted-secret"),
      uniqueNameSettings,
      passwordSettings,
      requireUniqueEmail: false,
      requireConfirmedAccount: false,
      id,
      createdOn,
      party);

    Assert.Equal(id, realm.Id);
    Assert.Equal("acme-corp", realm.UniqueSlug);
    Assert.Equal("encrypted-secret", realm.EncryptedSecret);
    Assert.Equal("abc", realm.AllowedUniqueNameCharacters);
    Assert.Equal(10, realm.RequiredPasswordLength);
    Assert.Equal(3, realm.RequiredPasswordUniqueChars);
    Assert.False(realm.PasswordsRequireNonAlphanumeric);
    Assert.True(realm.PasswordsRequireLowercase);
    Assert.False(realm.PasswordsRequireUppercase);
    Assert.True(realm.PasswordsRequireDigit);
    Assert.Equal("PBKDF2", realm.PasswordHashingStrategy);
    Assert.False(realm.RequireUniqueEmail);
    Assert.False(realm.RequireConfirmedAccount);
    Assert.Null(realm.DisplayName);
    Assert.Null(realm.Description);
    Assert.Null(realm.Url);
    Assert.Null(realm.CustomAttributes);
    Assert.Equal(realm.GetEntityId().ToString(), realm.EntityId);
    Assert.Equal(1, realm.Version);
    Assert.Equal(createdOn.AsUniversalTime(), realm.CreatedOn);
    Assert.Equal(DateTimeKind.Utc, realm.CreatedOn.Kind);
    Assert.Equal(party.Principal.GetActorId(), realm.CreatedBy);
    Assert.Equal(party.Principal.GetActorId(), realm.SecretChangedBy);
    Assert.Equal(createdOn.AsUniversalTime(), realm.SecretChangedOn);

    EntityId entity = realm.GetEntityId();
    Assert.Equal(Realm.EntityType, entity.Type);
    Assert.Equal(id, entity.Id);
    Assert.Null(entity.RealmId);

    RealmCreated created = Assert.IsType<RealmCreated>(Assert.Single(realm.Changes));
    Assert.Equal("acme-corp", created.UniqueSlug);
    Assert.Equal("abc", created.AllowedUniqueNameCharacters);
    Assert.Equal(10, created.RequiredPasswordLength);
    Assert.False(created.RequireUniqueEmail);
    Assert.False(created.RequireConfirmedAccount);
  }

  [Fact(DisplayName = "It should generate an identifier and use default settings when none are supplied.")]
  public void Given_Defaults_When_ctor_Then_GeneratedIdAndDefaultSettings()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("defaults").Build();

    Assert.NotEqual(Guid.Empty, realm.Id);
    Assert.Equal(new UniqueNameSettings().AllowedCharacters, realm.AllowedUniqueNameCharacters);
    Assert.Equal(8, realm.RequiredPasswordLength);
    Assert.True(realm.RequireUniqueEmail);
    Assert.True(realm.RequireConfirmedAccount);
    Assert.Null(realm.GetEntityId().RealmId);
  }

  [Fact(DisplayName = "SetUniqueSlug: it should ignore a value that is unchanged once normalized.")]
  public void Given_SameSlug_When_SetUniqueSlug_Then_Ignored()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.ClearChanges();

    realm.SetUniqueSlug(new Slug("  ACME  "));

    Assert.False(realm.HasChanges);
    Assert.Equal("acme", realm.UniqueSlug);
  }

  [Fact(DisplayName = "SetUniqueSlug: it should change the unique slug and record an event.")]
  public void Given_NewSlug_When_SetUniqueSlug_Then_Changed()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("old-slug").Build();
    realm.ClearChanges();
    DateTime changedOn = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Unspecified);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();

    realm.SetUniqueSlug(new Slug("New-Slug"), changedOn, party);

    Assert.Equal("new-slug", realm.UniqueSlug);
    Assert.Equal(changedOn.AsUniversalTime(), realm.UpdatedOn);
    Assert.Equal(party.Principal.GetActorId(), realm.UpdatedBy);
    RealmUniqueSlugChanged changed = Assert.IsType<RealmUniqueSlugChanged>(Assert.Single(realm.Changes));
    Assert.Equal("old-slug", changed.UniqueSlug.Old);
    Assert.Equal("new-slug", changed.UniqueSlug.New);
  }

  [Fact(DisplayName = "SetSecret: it should ignore an identical secret.")]
  public void Given_SameSecret_When_SetSecret_Then_Ignored()
  {
    Realm realm = new RealmBuilder().WithSecret("same-secret").Build();
    string? secretChangedBy = realm.SecretChangedBy;
    DateTime secretChangedOn = realm.SecretChangedOn;
    realm.ClearChanges();

    realm.SetSecret(new EncryptedString("same-secret"));

    Assert.False(realm.HasChanges);
    Assert.Equal("same-secret", realm.EncryptedSecret);
    Assert.Equal(secretChangedBy, realm.SecretChangedBy);
    Assert.Equal(secretChangedOn, realm.SecretChangedOn);
  }

  [Fact(DisplayName = "SetSecret: it should replace the secret and record an event.")]
  public void Given_NewSecret_When_SetSecret_Then_Changed()
  {
    Realm realm = new RealmBuilder().WithSecret("old-secret").Build();
    realm.ClearChanges();
    DateTime changedOn = new(2026, 8, 7, 6, 5, 4, DateTimeKind.Utc);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsSystem().Build()).Build();

    realm.SetSecret(new EncryptedString("new-secret"), changedOn, party);

    Assert.Equal("new-secret", realm.EncryptedSecret);
    Assert.Equal(party.Principal.GetActorId(), realm.SecretChangedBy);
    Assert.Equal(changedOn, realm.SecretChangedOn);
    Assert.IsType<RealmSecretChanged>(Assert.Single(realm.Changes));
  }

  [Fact(DisplayName = "Update: it should apply profile, settings and custom attributes.")]
  public void Given_Changes_When_Update_Then_Applied()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.ClearChanges();
    string displayName = _faker.Company.CompanyName().Trim();
    string description = _faker.Lorem.Sentence().Trim();
    string key = Key();
    string value = $"  {_faker.Commerce.Product()}  ";
    UniqueNameSettings uniqueNameSettings = new("xyz");
    PasswordSettings passwordSettings = new(12, 5, true, true, true, false, "PBKDF2");
    DateTime updatedOn = new(2026, 1, 2, 3, 4, 5, DateTimeKind.Local);
    ActingParty party = new ActingPartyBuilder().WithPrincipal(new ActorDtoBuilder().AsUser().Build()).Build();

    realm.Update(
      new Optional<DisplayName>(new DisplayName($"  {displayName}  ")),
      new Optional<Description>(new Description($"  {description}  ")),
      new Optional<Url>(new Url("https://example.com/realm")),
      uniqueNameSettings,
      passwordSettings,
      requireUniqueEmail: false,
      requireConfirmedAccount: false,
      [new CustomAttribute(new Identifier(key), value)],
      updatedOn,
      party);

    Assert.Equal(displayName, realm.DisplayName);
    Assert.Equal(description, realm.Description);
    Assert.Equal("https://example.com/realm", realm.Url);
    Assert.Equal("xyz", realm.AllowedUniqueNameCharacters);
    Assert.Equal(12, realm.RequiredPasswordLength);
    Assert.Equal(5, realm.RequiredPasswordUniqueChars);
    Assert.True(realm.PasswordsRequireNonAlphanumeric);
    Assert.False(realm.PasswordsRequireDigit);
    Assert.False(realm.RequireUniqueEmail);
    Assert.False(realm.RequireConfirmedAccount);
    Assert.Equal(value.Trim(), CustomAttributesHelper.Decode(realm.CustomAttributes)[key]);
    Assert.Equal(updatedOn.AsUniversalTime(), realm.UpdatedOn);
    Assert.Equal(party.Principal.GetActorId(), realm.UpdatedBy);

    RealmUpdated updated = Assert.IsType<RealmUpdated>(Assert.Single(realm.Changes));
    Assert.True(updated.HasChanges);
    Assert.Null(updated.DisplayName!.Old);
    Assert.Equal(displayName, updated.DisplayName.New);
    Assert.Equal("xyz", updated.AllowedUniqueNameCharacters!.New);
    Assert.False(updated.RequireUniqueEmail!.New);
    Assert.Equal(value.Trim(), updated.CustomAttributes!.New![key]);
  }

  [Fact(DisplayName = "Update: it should ignore absent optionals and identical settings.")]
  public void Given_NoMeaningfulChanges_When_Update_Then_Ignored()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(new Optional<DisplayName>(new DisplayName("Acme")), description: null, url: null);
    realm.ClearChanges();
    string? allowedCharacters = realm.AllowedUniqueNameCharacters;
    int requiredLength = realm.RequiredPasswordLength;

    realm.Update(
      displayName: null,
      description: null,
      url: null,
      new UniqueNameSettings(allowedCharacters),
      new PasswordSettings(
        realm.RequiredPasswordLength,
        realm.RequiredPasswordUniqueChars,
        realm.PasswordsRequireNonAlphanumeric,
        realm.PasswordsRequireLowercase,
        realm.PasswordsRequireUppercase,
        realm.PasswordsRequireDigit,
        realm.PasswordHashingStrategy),
      realm.RequireUniqueEmail,
      realm.RequireConfirmedAccount);

    Assert.False(realm.HasChanges);
    Assert.Equal("Acme", realm.DisplayName);
    Assert.Equal(allowedCharacters, realm.AllowedUniqueNameCharacters);
    Assert.Equal(requiredLength, realm.RequiredPasswordLength);
  }

  [Fact(DisplayName = "Update: it should clear text fields and custom attributes when asked.")]
  public void Given_ClearingPayload_When_Update_Then_Cleared()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(
      new Optional<DisplayName>(new DisplayName("Acme")),
      new Optional<Description>(new Description("Desc")),
      new Optional<Url>(new Url("https://example.com")),
      customAttributes: [new CustomAttribute(new Identifier(Key()), "value")]);
    realm.ClearChanges();

    realm.Update(
      new Optional<DisplayName>(null),
      new Optional<Description>(null),
      new Optional<Url>(null),
      customAttributes: []);

    Assert.Null(realm.DisplayName);
    Assert.Null(realm.Description);
    Assert.Null(realm.Url);
    Assert.Null(realm.CustomAttributes);
    RealmUpdated updated = Assert.IsType<RealmUpdated>(Assert.Single(realm.Changes));
    Assert.Null(updated.DisplayName!.New);
    Assert.Null(updated.Description!.New);
    Assert.Null(updated.Url!.New);
    Assert.Empty(updated.CustomAttributes!.New!);
  }

  [Fact(DisplayName = "Equals/GetHashCode/ToString: it should compare by identifier.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    Guid id = _faker.Random.Guid();
    Realm left = new RealmBuilder().WithId(id).WithUniqueSlug("left").Build();
    Realm right = new RealmBuilder().WithId(id).WithUniqueSlug("right").Build();

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Contains(id.ToString(), left.ToString());
    Assert.Contains("left", left.ToString());
    Assert.False(left.Equals(new RealmBuilder().Build()));
  }

  private string Key() => _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
}
