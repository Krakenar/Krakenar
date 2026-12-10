using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Realms;
using Logitar;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class EntityKeyTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct an entity key from its type, identifier and realm.")]
  public void Given_Arguments_When_ctor_Then_EntityKey()
  {
    string type = _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
    Guid id = _faker.Random.Guid();
    RealmId realmId = RealmId.NewId();

    EntityKey entity = new EntityKeyBuilder().WithType(type).WithId(id).WithRealmId(realmId).Build();

    Assert.Equal(type, entity.Type);
    Assert.Equal(id, entity.Id);
    Assert.Equal(realmId, entity.RealmId);
  }

  [Fact(DisplayName = "Equals: it should compare the realm, the type and the identifier.")]
  public void Given_Entities_When_Equals_Then_Compared()
  {
    string type = _faker.Random.String2(6, "abcdefghijklmnopqrstuvwxyz");
    Guid id = _faker.Random.Guid();
    RealmId realmId = RealmId.NewId();
    EntityKey left = new EntityKeyBuilder().WithType(type).WithId(id).WithRealmId(realmId).Build();
    EntityKey right = new EntityKeyBuilder().WithType(type).WithId(id).WithRealmId(realmId).Build();

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.True(left.Equals(left));
    Assert.False(left.Equals(null));
    Assert.False(left.Equals(type));
    Assert.NotEqual(left, new EntityKeyBuilder().WithType(type + "x").WithId(id).WithRealmId(realmId).Build());
    Assert.NotEqual(left, new EntityKeyBuilder().WithType(type).WithId(_faker.Random.Guid()).WithRealmId(realmId).Build());
    Assert.NotEqual(left, new EntityKeyBuilder().WithType(type).WithId(id).Build());
  }

  [Theory(DisplayName = "ToString: it should return the realm scope and the entity reference.")]
  [InlineData(false)]
  [InlineData(true)]
  public void Given_EntityKey_When_ToString_Then_Reference(bool hasRealm)
  {
    string type = "Role";
    Guid id = _faker.Random.Guid();
    RealmId? realmId = hasRealm ? RealmId.NewId() : null;
    EntityKeyBuilder builder = new EntityKeyBuilder().WithType(type).WithId(id);
    if (hasRealm)
    {
      builder.WithRealmId(realmId);
    }
    EntityKey entity = builder.Build();

    string reference = string.Join(
      EntityKey.EntitySeparator,
      type,
      Convert.ToBase64String(id.ToByteArray()).ToUriSafeBase64());
    string expected = realmId is not null
      ? string.Join(EntityKey.ScopeSeparator, realmId, reference)
      : reference;

    Assert.Equal(expected, entity.ToString());
    Assert.DoesNotContain('+', entity.ToString());
    Assert.DoesNotContain('/', entity.ToString());
    Assert.DoesNotContain('=', entity.ToString());
  }

  [Fact(DisplayName = "Equals: it should distinguish the type casing and an empty realm identifier.")]
  public void Given_Boundaries_When_Equals_Then_Compared()
  {
    Guid id = _faker.Random.Guid();
    EntityKey lower = new EntityKeyBuilder().WithType("role").WithId(id).Build();
    EntityKey upper = new EntityKeyBuilder().WithType("Role").WithId(id).Build();
    EntityKey emptyRealm = new EntityKeyBuilder().WithType("Role").WithId(id).WithRealmId(new RealmId(Guid.Empty)).Build();
    EntityKey noRealm = new EntityKeyBuilder().WithType("Role").WithId(id).Build();

    Assert.NotEqual(lower, upper);
    Assert.NotEqual(emptyRealm, noRealm);
    Assert.Equal(Guid.Empty, new EntityKeyBuilder().WithType("Role").WithId(Guid.Empty).Build().Id);
  }

  [Fact(DisplayName = "ToString: it should keep separator characters that belong to the type.")]
  public void Given_TypeWithSeparators_When_ToString_Then_NotEscaped()
  {
    Guid id = _faker.Random.Guid();
    EntityKey entity = new EntityKeyBuilder().WithType($"Role{EntityKey.EntitySeparator}Extra").WithId(id).Build();

    Assert.StartsWith($"Role{EntityKey.EntitySeparator}Extra{EntityKey.EntitySeparator}", entity.ToString());
    Assert.StartsWith(EntityKey.EntitySeparator.ToString(), new EntityKeyBuilder().WithType(string.Empty).WithId(id).Build().ToString());
  }
}
