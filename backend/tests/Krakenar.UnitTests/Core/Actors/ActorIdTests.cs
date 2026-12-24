using Krakenar.Contracts.Actors;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Actors;

[Trait(Traits.Category, Categories.Unit)]
public class ActorIdTests
{
  [Fact(DisplayName = "ctor: it should parse a trimmed actor identifier and store the canonical value.")]
  public void Given_PaddedValue_When_Constructed_Then_CanonicalValue()
  {
    ActorId expected = new(ActorType.ApiKey, Guid.NewGuid());

    ActorId actorId = new($"  {expected.Value}  ");

    Assert.Equal(expected, actorId);
    Assert.Equal(expected.Value, actorId.Value);
    Assert.Equal(ActorType.ApiKey, actorId.Type);
    Assert.Equal(expected.Id, actorId.Id);
    Assert.Null(actorId.RealmId);
  }

  [Fact(DisplayName = "ctor: it should parse a realm-scoped actor identifier.")]
  public void Given_RealmScopedValue_When_Constructed_Then_RealmTypeAndId()
  {
    RealmId realmId = RealmId.NewId();
    Guid id = Guid.NewGuid();
    ActorId expected = new(ActorType.User, id, realmId);

    ActorId actorId = new(expected.Value);

    Assert.Equal(realmId, actorId.RealmId);
    Assert.Equal(ActorType.User, actorId.Type);
    Assert.Equal(id, actorId.Id);
    Assert.Equal(expected.Value, actorId.Value);
  }

  [Fact(DisplayName = "ctor: it should throw ArgumentOutOfRangeException when the actor type is not defined.")]
  public void Given_UndefinedType_When_Constructed_Then_ArgumentOutOfRangeException()
  {
    ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(
      () => new ActorId((ActorType)999, Guid.NewGuid()));

    Assert.Equal("type", exception.ParamName);
  }

  [Theory(DisplayName = "ctor: it should throw ArgumentException when the actor type is not valid.")]
  [InlineData("Realm")]
  [InlineData("Unknown")]
  public void Given_InvalidType_When_Constructed_Then_ArgumentException(string type)
  {
    string value = new EntityKey(type, Guid.NewGuid()).ToString();

    ArgumentException exception = Assert.Throws<ArgumentException>(() => new ActorId(value));

    Assert.Equal("value", exception.ParamName);
    Assert.Contains(type, exception.Message);
  }

  [Theory(DisplayName = "ctor: it should throw ArgumentException when the value is not a valid entity identifier.")]
  [InlineData("")]
  [InlineData("User")]
  [InlineData("a|b|User:aaaaaaaaaaaaaaaaaaaaaa")]
  public void Given_InvalidValue_When_Constructed_Then_ArgumentException(string value)
  {
    Assert.Throws<ArgumentException>(() => new ActorId(value));
  }
}
