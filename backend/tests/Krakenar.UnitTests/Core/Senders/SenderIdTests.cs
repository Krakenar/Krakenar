using Krakenar.Core.Realms;

namespace Krakenar.Core.Senders;

[Trait(Traits.Category, Categories.Unit)]
public class SenderIdTests
{
  [Fact(DisplayName = "ctor: it should construct from RealmId and EntityId and round-trip through string and StreamId.")]
  public void Given_RealmAndEntityId_When_Constructed_Then_RoundTrips()
  {
    RealmId realmId = RealmId.NewId();
    Guid entityId = Guid.NewGuid();

    SenderId fromParts = new(realmId, entityId);
    SenderId fromString = new(fromParts.Value);
    SenderId fromStreamId = new(fromParts.StreamId);

    Assert.Equal(realmId, fromParts.RealmId);
    Assert.Equal(entityId, fromParts.EntityId);
    Assert.Equal(fromParts, fromString);
    Assert.Equal(fromParts, fromStreamId);
    Assert.Equal(fromParts.GetHashCode(), fromString.GetHashCode());
    Assert.Equal(fromParts.Value, fromParts.ToString());

    EntityKey key = fromParts.GetEntityKey();
    Assert.Equal(Sender.EntityType, key.Type);
    Assert.Equal(entityId, key.Id);
    Assert.Equal(realmId, key.RealmId);
  }

  [Fact(DisplayName = "NewId: it should create a unique SenderId with optional null RealmId.")]
  public void Given_NullRealmId_When_NewId_Then_CreatedWithoutRealm()
  {
    SenderId id1 = SenderId.NewId(realmId: null);
    SenderId id2 = SenderId.NewId(realmId: null);

    Assert.Null(id1.RealmId);
    Assert.NotEqual(Guid.Empty, id1.EntityId);
    Assert.NotEqual(id1, id2);
  }

  [Theory(DisplayName = "ctor: it should throw ArgumentException when parsing an invalid stream value.")]
  [InlineData("")]
  [InlineData("Template:00000000-0000-0000-0000-000000000001")]
  [InlineData("invalid-value")]
  public void Given_InvalidValue_When_Constructed_Then_ArgumentException(string value)
  {
    Assert.Throws<ArgumentException>(() => new SenderId(value));
  }
}
