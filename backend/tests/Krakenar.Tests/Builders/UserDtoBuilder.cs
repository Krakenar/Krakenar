using Bogus;
using Krakenar.Contracts.Realms;
using Krakenar.Contracts.Users;

namespace Krakenar.Builders;

public class UserDtoBuilder
{
  private readonly Faker _faker = new();

  private Guid? _id;
  private RealmDto? _realm;
  private bool _realmSet;
  private string? _uniqueName;

  public UserDtoBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public UserDtoBuilder WithRealm(RealmDto? realm)
  {
    _realm = realm;
    _realmSet = true;
    return this;
  }

  public UserDtoBuilder WithRealmId(Guid? realmId)
  {
    _realmSet = true;
    _realm = realmId.HasValue
      ? new RealmDto
      {
        Id = realmId.Value,
        UniqueSlug = _faker.Internet.DomainWord()
      }
      : null;
    return this;
  }

  public UserDtoBuilder WithUniqueName(string uniqueName)
  {
    _uniqueName = uniqueName;
    return this;
  }

  public UserDto Build()
  {
    return new UserDto
    {
      Id = _id ?? Guid.NewGuid(),
      Realm = _realmSet ? _realm : null,
      UniqueName = _uniqueName ?? _faker.Internet.UserName(),
      FullName = _faker.Person.FullName
    };
  }
}
