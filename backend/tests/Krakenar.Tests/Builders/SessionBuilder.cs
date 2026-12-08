using Bogus;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Passwords;
using Krakenar.Core.Sessions;
using Krakenar.Core.Users;

namespace Krakenar.Builders;

public class SessionBuilder
{
  private readonly Faker _faker = new();
  private readonly List<CustomAttribute> _customAttributes = [];

  private User? _user;
  private Password? _secret;
  private Guid? _id;
  private DateTime? _createdOn;
  private ActingParty? _party;

  public SessionBuilder WithUser(User user)
  {
    _user = user;
    return this;
  }

  public SessionBuilder WithSecret(Password? secret)
  {
    _secret = secret;
    return this;
  }

  public SessionBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public SessionBuilder WithCreatedOn(DateTime createdOn)
  {
    _createdOn = createdOn;
    return this;
  }

  public SessionBuilder WithParty(ActingParty? party)
  {
    _party = party;
    return this;
  }

  public SessionBuilder WithCustomAttribute(string key, string value)
  {
    _customAttributes.Add(new CustomAttribute(new Identifier(key), value));
    return this;
  }

  public Session Build()
  {
    User user = _user ?? new UserBuilder().WithUniqueName(_faker.Internet.UserName()).WithParty(_party).Build();
    return new Session(
      user,
      _secret,
      _customAttributes.Count == 0 ? null : _customAttributes,
      _id,
      _createdOn,
      _party);
  }
}
