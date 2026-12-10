using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core;
using Krakenar.Core.Contacts;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;
using Krakenar.EventSourcing;

namespace Krakenar.Builders;

public class UserBuilder
{
  private readonly Faker _faker = new();
  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];

  private string? _uniqueName;
  private Realm? _realm;
  private Guid? _id;
  private DateTime? _createdOn;
  private ActingParty? _party;
  private bool _addressSet;
  private AddressPayload? _address;
  private bool _emailSet;
  private EmailPayload? _email;
  private bool _phoneSet;
  private PhonePayload? _phone;
  private bool _firstNameSet;
  private string? _firstName;
  private bool _lastNameSet;
  private string? _lastName;
  private bool _customAttributesSet;

  public UserBuilder WithUniqueName(string uniqueName)
  {
    _uniqueName = uniqueName;
    return this;
  }

  public UserBuilder WithRealm(Realm? realm)
  {
    _realm = realm;
    return this;
  }

  public UserBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public UserBuilder WithCreatedOn(DateTime createdOn)
  {
    _createdOn = createdOn;
    return this;
  }

  public UserBuilder WithParty(ActingParty? party)
  {
    _party = party;
    return this;
  }

  public UserBuilder WithAddress(AddressPayload? address)
  {
    _address = address;
    _addressSet = true;
    return this;
  }

  public UserBuilder WithEmail(EmailPayload? email)
  {
    _email = email;
    _emailSet = true;
    return this;
  }

  public UserBuilder WithPhone(PhonePayload? phone)
  {
    _phone = phone;
    _phoneSet = true;
    return this;
  }

  public UserBuilder WithFirstName(string? firstName)
  {
    _firstName = firstName;
    _firstNameSet = true;
    return this;
  }

  public UserBuilder WithLastName(string? lastName)
  {
    _lastName = lastName;
    _lastNameSet = true;
    return this;
  }

  public UserBuilder WithCustomAttribute(string key, string value)
  {
    _customAttributes[new Identifier(key)] = new CustomAttributeValue(value);
    _customAttributesSet = true;
    return this;
  }

  public User Build()
  {
    string uniqueName = _uniqueName ?? _faker.Internet.UserName();
    RealmId? realmId = _realm is null ? null : new RealmId(_realm.Id);
    UserId userId = new(realmId, _id ?? Guid.NewGuid());
    User user = new(userId, TestValues.UniqueName(uniqueName), password: null, _createdOn, _party);
    if (_firstNameSet || _lastNameSet || _customAttributesSet)
    {
      user.Update(
        _firstNameSet ? new Optional<PersonName>(PersonName.TryCreate(_firstName)) : null,
        middleName: null,
        _lastNameSet ? new Optional<PersonName>(PersonName.TryCreate(_lastName)) : null,
        nickname: null,
        birthdate: null,
        gender: null,
        locale: null,
        timeZone: null,
        picture: null,
        profile: null,
        website: null,
        _customAttributesSet ? _customAttributes : null,
        updatedOn: null,
        _party);
    }

    if (_addressSet)
    {
      user.SetAddress(Address.TryCreate(_address), changedOn: null, _party);
    }
    if (_emailSet)
    {
      user.SetEmail(Email.TryCreate(_email), changedOn: null, _party);
    }
    if (_phoneSet)
    {
      user.SetPhone(Phone.TryCreate(_phone), changedOn: null, _party);
    }

    return user;
  }
}
