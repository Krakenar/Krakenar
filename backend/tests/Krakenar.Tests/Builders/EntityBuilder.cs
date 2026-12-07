using Bogus;
using Krakenar.Core;

namespace Krakenar.Builders;

public class EntityIdBuilder
{
  private readonly Faker _faker = new();

  private string? _type;
  private Guid? _id;
  private Guid? _realmId;
  private bool _realmIdSet;

  public EntityIdBuilder WithType(string type)
  {
    _type = type;
    return this;
  }

  public EntityIdBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public EntityIdBuilder WithRealmId(Guid? realmId)
  {
    _realmId = realmId;
    _realmIdSet = true;
    return this;
  }

  public EntityId Build()
  {
    string type = _type ?? _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
    Guid id = _id ?? Guid.NewGuid();
    return new EntityId(type, id, _realmIdSet ? _realmId : null);
  }
}
