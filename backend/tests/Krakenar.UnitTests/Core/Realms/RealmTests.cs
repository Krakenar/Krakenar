using Bogus;
using Krakenar.Builders;
using Krakenar.Contracts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms.Events;
using Krakenar.Core.Settings;
using Krakenar.Core.Tokens;
using Krakenar.Core.Users;

namespace Krakenar.Core.Realms;

[Trait(Traits.Category, Categories.Unit)]
public class RealmTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct a realm from its id, slug, signing key, and settings.")]
  public void Given_Arguments_When_ctor_Then_Realm()
  {
    RealmId id = RealmId.NewId();
    DateTime createdOn = new(2026, 2, 3, 4, 5, 6, DateTimeKind.Utc);
    ActorId principal = new(UserId.NewId(null));
    ActingParty party = new ActingPartyBuilder().WithPrincipal(principal).Build();
    UniqueNameSettings uniqueNameSettings = new("abc");
    PasswordSettings passwordSettings = new(10, 3, false, true, false, true, "PBKDF2");
    SigningKey signingKey = new(Guid.NewGuid().ToString("N"));

    Realm realm = new(
      id,
      new Slug("  Acme-Corp  "),
      signingKey,
      uniqueNameSettings,
      passwordSettings,
      requireUniqueEmail: false,
      requireConfirmedAccount: false,
      createdOn,
      party);

    Assert.Equal(id, realm.Id);
    Assert.Equal("acme-corp", realm.UniqueSlug.Value);
    Assert.Equal(signingKey, realm.SigningKey);
    Assert.Equal(uniqueNameSettings, realm.UniqueNameSettings);
    Assert.Equal(passwordSettings, realm.PasswordSettings);
    Assert.False(realm.RequireUniqueEmail);
    Assert.False(realm.RequireConfirmedAccount);
    Assert.Null(realm.DisplayName);
    Assert.Null(realm.Description);
    Assert.Null(realm.Url);
    Assert.Empty(realm.CustomAttributes);
    Assert.Equal(1, realm.Version);
    Assert.Equal(createdOn, realm.CreatedOn);
    Assert.Equal(principal, realm.CreatedBy);

    EntityKey entity = realm.GetEntityKey();
    Assert.Equal(Realm.EntityType, entity.Type);
    Assert.Equal(id.ToGuid(), entity.Id);
    Assert.Null(entity.RealmId);

    RealmCreated created = Assert.IsType<RealmCreated>(Assert.Single(realm.Changes));
    Assert.Equal("acme-corp", created.UniqueSlug.Value);
    Assert.Equal(signingKey, created.SigningKey);
    Assert.Equal(uniqueNameSettings, created.UniqueNameSetings);
    Assert.Equal(passwordSettings, created.PasswordSettings);
    Assert.False(created.RequireUniqueEmail);
    Assert.False(created.RequireConfirmedAccount);
  }

  [Fact(DisplayName = "It should generate an identifier and use default settings when none are supplied.")]
  public void Given_Defaults_When_ctor_Then_GeneratedIdAndDefaultSettings()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("defaults").Build();

    Assert.NotEqual(Guid.Empty, realm.Id.ToGuid());
    Assert.Equal(new UniqueNameSettings(), realm.UniqueNameSettings);
    Assert.Equal(new PasswordSettings(), realm.PasswordSettings);
    Assert.True(realm.RequireUniqueEmail);
    Assert.True(realm.RequireConfirmedAccount);
    Assert.Null(realm.GetEntityKey().RealmId);
  }

  [Fact(DisplayName = "SetUniqueSlug: it should ignore a value that is unchanged once normalized.")]
  public void Given_SameSlug_When_SetUniqueSlug_Then_Ignored()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.ClearChanges();

    realm.SetUniqueSlug(new Slug("  ACME  "));

    Assert.False(realm.HasChanges);
    Assert.Equal("acme", realm.UniqueSlug.Value);
  }

  [Fact(DisplayName = "SetUniqueSlug: it should change the unique slug and record an event.")]
  public void Given_NewSlug_When_SetUniqueSlug_Then_Changed()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("old-slug").Build();
    realm.ClearChanges();
    DateTime changedOn = new(2026, 4, 5, 6, 7, 8, DateTimeKind.Utc);
    ActorId principal = new(UserId.NewId(null));
    ActingParty party = new ActingPartyBuilder().WithPrincipal(principal).Build();

    realm.SetUniqueSlug(new Slug("New-Slug"), changedOn, party);

    Assert.Equal("new-slug", realm.UniqueSlug.Value);
    Assert.Equal(changedOn, realm.UpdatedOn);
    Assert.Equal(principal, realm.UpdatedBy);
    RealmUniqueSlugChanged changed = Assert.IsType<RealmUniqueSlugChanged>(Assert.Single(realm.Changes));
    Assert.Equal("new-slug", changed.UniqueSlug.Value);
  }

  [Fact(DisplayName = "RotateSigningKey: it should ignore an identical signing key.")]
  public void Given_SameSigningKey_When_RotateSigningKey_Then_Ignored()
  {
    SigningKey signingKey = new(Guid.NewGuid().ToString("N"));
    Realm realm = new RealmBuilder().WithSigningKey(signingKey).Build();
    realm.ClearChanges();

    realm.RotateSigningKey(signingKey);

    Assert.False(realm.HasChanges);
    Assert.Same(signingKey, realm.SigningKey);
  }

  [Fact(DisplayName = "RotateSigningKey: it should replace the signing key and record an event.")]
  public void Given_NewSigningKey_When_RotateSigningKey_Then_Changed()
  {
    Realm realm = new RealmBuilder().WithSigningKey(new SigningKey(Guid.NewGuid().ToString("N"))).Build();
    realm.ClearChanges();
    DateTime rotatedOn = new(2026, 8, 7, 6, 5, 4, DateTimeKind.Utc);
    ActorId principal = new(UserId.NewId(null));
    ActingParty party = new ActingPartyBuilder().WithPrincipal(principal).Build();
    SigningKey newKey = new(Guid.NewGuid().ToString("N"));

    realm.RotateSigningKey(newKey, rotatedOn, party);

    Assert.Same(newKey, realm.SigningKey);
    Assert.Equal(principal, realm.UpdatedBy);
    Assert.Equal(rotatedOn, realm.UpdatedOn);
    RealmSigningKeyRotated rotated = Assert.IsType<RealmSigningKeyRotated>(Assert.Single(realm.Changes));
    Assert.Same(newKey, rotated.SigningKey);
  }

  [Fact(DisplayName = "Update: it should ignore absent optionals and identical settings.")]
  public void Given_NoMeaningfulChanges_When_Update_Then_Ignored()
  {
    Realm realm = new RealmBuilder().WithUniqueSlug("acme").Build();
    realm.Update(
      new Optional<DisplayName>(new DisplayName("Acme")),
      description: null,
      url: null,
      uniqueNameSettings: null,
      passwordSettings: null,
      requireUniqueEmail: null,
      requireConfirmedAccount: null,
      customAttributes: null);
    realm.ClearChanges();

    realm.Update(
      displayName: null,
      description: null,
      url: null,
      realm.UniqueNameSettings,
      realm.PasswordSettings,
      realm.RequireUniqueEmail,
      realm.RequireConfirmedAccount,
      customAttributes: null);

    Assert.False(realm.HasChanges);
    Assert.Equal("Acme", realm.DisplayName?.Value);
  }

  [Fact(DisplayName = "Equals/GetHashCode/ToString: it should compare by identifier.")]
  public void Given_SameId_When_Equals_Then_True()
  {
    Guid id = _faker.Random.Guid();
    Realm left = new RealmBuilder().WithId(id).WithUniqueSlug("left").Build();
    Realm right = new RealmBuilder().WithId(id).WithUniqueSlug("right").Build();

    Assert.True(left.Equals(right));
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.Contains(left.Id.ToString(), left.ToString());
    Assert.Contains("left", left.ToString());
    Assert.False(left.Equals(new RealmBuilder().Build()));
  }
}
