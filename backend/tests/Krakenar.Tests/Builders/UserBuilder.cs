using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core.Actors;
using Krakenar.Core.Realms;
using Krakenar.Core.Users;

namespace Krakenar.Builders;

public class UserBuilder
{
  private readonly Faker _faker = new();
  private readonly List<CustomAttributeDto> _customAttributes = [];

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
    _customAttributes.Add(new CustomAttributeDto(key, value));
    _customAttributesSet = true;
    return this;
  }

  public User Build()
  {
    string uniqueName = _uniqueName ?? _faker.Internet.UserName();
    User user = new(uniqueName, _realm, _id, _createdOn, _party);
    if (_addressSet || _emailSet || _phoneSet || _firstNameSet || _lastNameSet || _customAttributesSet)
    {
      user.Update(
        _addressSet ? new Optional<AddressPayload>(_address) : null,
        _emailSet ? new Optional<EmailPayload>(_email) : null,
        _phoneSet ? new Optional<PhonePayload>(_phone) : null,
        _firstNameSet ? new Optional<string>(_firstName) : null,
        null,
        _lastNameSet ? new Optional<string>(_lastName) : null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        null,
        _customAttributesSet ? _customAttributes : null,
        null,
        _party);
    }

    return user;
  }
}
