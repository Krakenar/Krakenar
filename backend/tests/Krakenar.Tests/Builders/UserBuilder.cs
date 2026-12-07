using Bogus;
using Krakenar.Contracts;
using Krakenar.Contracts.Contacts;
using Krakenar.Core;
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
    User user = new(TestValues.UniqueName(uniqueName), _realm, _id, _createdOn, _party);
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
        _customAttributesSet ? _customAttributes.ToValueObjects() : null,
        updatedOn: null,
        _party);
    }

    if (_addressSet)
    {
      Set(user, nameof(User.AddressStreet), Clean(_address?.Street));
      Set(user, nameof(User.AddressLocality), Clean(_address?.Locality));
      Set(user, nameof(User.AddressPostalCode), Clean(_address?.PostalCode));
      Set(user, nameof(User.AddressRegion), Clean(_address?.Region));
      Set(user, nameof(User.AddressCountry), Clean(_address?.Country));
      Set(user, nameof(User.AddressVerifiedBy), _address?.IsVerified == true ? "arranged" : null);
      Set(user, nameof(User.AddressVerifiedOn), _address?.IsVerified == true ? DateTime.UnixEpoch : null);
    }

    if (_emailSet)
    {
      string? address = Clean(_email?.Address);
      Set(user, nameof(User.EmailAddress), address);
      Set(user, nameof(User.EmailAddressNormalized), address?.ToUpperInvariant());
      Set(user, nameof(User.EmailVerifiedBy), _email?.IsVerified == true ? "arranged" : null);
      Set(user, nameof(User.EmailVerifiedOn), _email?.IsVerified == true ? DateTime.UnixEpoch : null);
    }

    if (_phoneSet)
    {
      Set(user, nameof(User.PhoneCountryCode), Clean(_phone?.CountryCode));
      Set(user, nameof(User.PhoneNumber), Clean(_phone?.Number));
      Set(user, nameof(User.PhoneExtension), Clean(_phone?.Extension));
      Set(user, nameof(User.PhoneVerifiedBy), _phone?.IsVerified == true ? "arranged" : null);
      Set(user, nameof(User.PhoneVerifiedOn), _phone?.IsVerified == true ? DateTime.UnixEpoch : null);
    }

    return user;
  }

  private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

  private static void Set(User user, string propertyName, object? value)
  {
    typeof(User).GetProperty(propertyName)!.SetValue(user, value);
  }
}
