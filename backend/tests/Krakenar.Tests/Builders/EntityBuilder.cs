using Bogus;
using Krakenar.Core;
using Krakenar.Core.Realms;

namespace Krakenar.Builders;

public class EntityKeyBuilder
{
  private readonly Faker _faker = new();

  private string? _type;
  private Guid? _id;
  private RealmId? _realmId;
  private bool _realmIdSet;

  public EntityKeyBuilder WithType(string type)
  {
    _type = type;
    return this;
  }

  public EntityKeyBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public EntityKeyBuilder WithRealmId(RealmId? realmId)
  {
    _realmId = realmId;
    _realmIdSet = true;
    return this;
  }

  public EntityKey Build()
  {
    string type = _type ?? _faker.Random.String2(8, "abcdefghijklmnopqrstuvwxyz");
    Guid id = _id ?? Guid.NewGuid();
    return new EntityKey(type, id, _realmIdSet ? _realmId : null);
  }
}
