using Bogus;
using Krakenar.Core;
using Krakenar.Core.Passwords;
using Krakenar.Core.Sessions;
using Krakenar.Core.Users;
using Krakenar.EventSourcing;

namespace Krakenar.Builders;

public class SessionBuilder
{
  private readonly Faker _faker = new();
  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];

  private UserAggregate? _user;
  private Password? _secret;
  private Guid? _id;
  private DateTime? _createdOn;
  private ActingParty? _party;

  public SessionBuilder WithUser(UserAggregate user)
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
    _customAttributes[new Identifier(key)] = new CustomAttributeValue(value);
    return this;
  }

  public Session Build()
  {
    UserAggregate user = _user ?? new UserAggregate(UserId.NewId(realmId: null), TestValues.UniqueName(_faker.Internet.UserName()), createdOn: _createdOn, party: _party);
    SessionId sessionId = new(user.RealmId, _id ?? Guid.NewGuid());
    return new Session(
      sessionId,
      user,
      _secret,
      _customAttributes.Count == 0 ? null : _customAttributes,
      _createdOn,
      _party);
  }
}
