using Krakenar.Core.Realms;

namespace Krakenar.Core.Passwords;

[Trait(Traits.Category, Categories.Unit)]
public class OneTimePasswordIdTests
{
  [Fact(DisplayName = "ctor: it should round-trip through RealmId, EntityId, string, and StreamId.")]
  public void Given_Parts_When_Constructed_Then_RoundTrips()
  {
    RealmId realmId = RealmId.NewId();
    Guid entityId = Guid.NewGuid();

    OneTimePasswordId fromParts = new(realmId, entityId);
    OneTimePasswordId fromString = new(fromParts.Value);
    OneTimePasswordId fromStreamId = new(fromParts.StreamId);

    Assert.Equal(realmId, fromParts.RealmId);
    Assert.Equal(entityId, fromParts.EntityId);
    Assert.Equal(fromParts, fromString);
    Assert.Equal(fromParts, fromStreamId);

    EntityKey key = fromParts.GetEntityKey();
    Assert.Equal(OneTimePassword.EntityType, key.Type);
    Assert.Equal(entityId, key.Id);
    Assert.Equal(realmId, key.RealmId);
  }

  [Fact(DisplayName = "NewId: it should create ids without a realm when RealmId is null.")]
  public void Given_NullRealm_When_NewId_Then_Created()
  {
    OneTimePasswordId id = OneTimePasswordId.NewId(null);

    Assert.Null(id.RealmId);
    Assert.NotEqual(Guid.Empty, id.EntityId);
  }

  [Theory(DisplayName = "ctor: it should throw ArgumentException for invalid stream values.")]
  [InlineData("")]
  [InlineData("User:00000000-0000-0000-0000-000000000001")]
  public void Given_InvalidValue_When_Constructed_Then_ArgumentException(string value)
  {
    Assert.Throws<ArgumentException>(() => new OneTimePasswordId(value));
  }
}