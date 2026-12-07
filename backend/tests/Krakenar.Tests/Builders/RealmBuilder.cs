using Bogus;
using Krakenar.Core.Realms;

namespace Krakenar.Builders;

public class RealmBuilder
{
  private readonly Faker _faker = new();

  private string? _uniqueSlug;
  private string? _secret;
  private Guid? _id;
  private DateTime? _createdOn;

  public RealmBuilder WithUniqueSlug(string uniqueSlug)
  {
    _uniqueSlug = uniqueSlug;
    return this;
  }

  public RealmBuilder WithSecret(string secret)
  {
    _secret = secret;
    return this;
  }

  public RealmBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public RealmBuilder WithCreatedOn(DateTime createdOn)
  {
    _createdOn = createdOn;
    return this;
  }

  public Realm Build()
  {
    string uniqueSlug = _uniqueSlug ?? _faker.Internet.DomainWord();
    string secret = _secret ?? _faker.Random.AlphaNumeric(32);
    return new Realm(uniqueSlug, secret, _id, _createdOn);
  }
}
