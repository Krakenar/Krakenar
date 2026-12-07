using Bogus;
using Krakenar.Builders;
using Krakenar.Core.Realms;
using Logitar;

namespace Krakenar.Core;

[Trait(Traits.Category, Categories.Unit)]
public class EntityIdTests
{
  private readonly Faker _faker = new();

  [Fact(DisplayName = "It should construct an entity from its type, identifier and realm.")]
  public void Given_Arguments_When_ctor_Then_EntityId()
  {
    string type = _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
    Guid id = _faker.Random.Guid();
    Guid realmId = _faker.Random.Guid();

    EntityId entity = new EntityIdBuilder().WithType(type).WithId(id).WithRealmId(realmId).Build();

    Assert.Equal(type, entity.Type);
    Assert.Equal(id, entity.Id);
    Assert.Equal(realmId, entity.RealmId);
  }

  [Fact(DisplayName = "Equals: it should compare the realm, the type and the identifier.")]
  public void Given_Entities_When_Equals_Then_Compared()
  {
    string type = _faker.Random.String2(6, "abcdefghijklmnopqrstuvwxyz");
    Guid id = _faker.Random.Guid();
    Guid realmId = _faker.Random.Guid();
    EntityId left = new EntityIdBuilder().WithType(type).WithId(id).WithRealmId(realmId).Build();
    EntityId right = new EntityIdBuilder().WithType(type).WithId(id).WithRealmId(realmId).Build();

    Assert.Equal(left, right);
    Assert.Equal(left.GetHashCode(), right.GetHashCode());
    Assert.True(left.Equals(left));
    Assert.False(left.Equals(null));
    Assert.False(left.Equals(type));
    Assert.NotEqual(left, new EntityIdBuilder().WithType(type + "x").WithId(id).WithRealmId(realmId).Build());
    Assert.NotEqual(left, new EntityIdBuilder().WithType(type).WithId(_faker.Random.Guid()).WithRealmId(realmId).Build());
    Assert.NotEqual(left, new EntityIdBuilder().WithType(type).WithId(id).Build());
  }

  [Theory(DisplayName = "ToString: it should return the realm scope and the entity reference.")]
  [InlineData(false)]
  [InlineData(true)]
  public void Given_EntityId_When_ToString_Then_Reference(bool hasRealm)
  {
    string type = "Role";
    Guid id = _faker.Random.Guid();
    Guid? realmId = hasRealm ? _faker.Random.Guid() : null;
    EntityIdBuilder builder = new EntityIdBuilder().WithType(type).WithId(id);
    if (hasRealm)
    {
      builder.WithRealmId(realmId);
    }
    EntityId entity = builder.Build();

    string reference = string.Join(
      EntityId.ResourceSeparator,
      type,
      Convert.ToBase64String(id.ToByteArray()).ToUriSafeBase64());
    string expected = realmId.HasValue
      ? string.Join(EntityId.ScopeSeparator, new EntityId(Realm.EntityType, realmId.Value), reference)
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
    EntityId lower = new EntityIdBuilder().WithType("role").WithId(id).Build();
    EntityId upper = new EntityIdBuilder().WithType("Role").WithId(id).Build();
    EntityId emptyRealm = new EntityIdBuilder().WithType("Role").WithId(id).WithRealmId(Guid.Empty).Build();
    EntityId noRealm = new EntityIdBuilder().WithType("Role").WithId(id).Build();

    Assert.NotEqual(lower, upper);
    Assert.NotEqual(emptyRealm, noRealm);
    Assert.Equal(Guid.Empty, new EntityIdBuilder().WithType("Role").WithId(Guid.Empty).Build().Id);
  }

  [Fact(DisplayName = "ToString: it should keep separator characters that belong to the type.")]
  public void Given_TypeWithSeparators_When_ToString_Then_NotEscaped()
  {
    Guid id = _faker.Random.Guid();
    EntityId entity = new EntityIdBuilder().WithType($"Role{EntityId.ResourceSeparator}Extra").WithId(id).Build();

    Assert.StartsWith($"Role{EntityId.ResourceSeparator}Extra{EntityId.ResourceSeparator}", entity.ToString());
    Assert.StartsWith(EntityId.ResourceSeparator.ToString(), new EntityIdBuilder().WithType(string.Empty).WithId(id).Build().ToString());
  }
}
