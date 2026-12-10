using Bogus;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Realms;
using Krakenar.Core.Roles;
using Krakenar.EventSourcing;

namespace Krakenar.Builders;

public class RoleBuilder
{
  private readonly Faker _faker = new();
  private readonly Dictionary<Identifier, CustomAttributeValue> _customAttributes = [];

  private string? _uniqueName;
  private Realm? _realm;
  private Guid? _id;
  private DateTime? _createdOn;
  private ActingParty? _party;
  private bool _displayNameSet;
  private string? _displayName;
  private bool _descriptionSet;
  private string? _description;
  private bool _customAttributesSet;

  public RoleBuilder WithUniqueName(string uniqueName)
  {
    _uniqueName = uniqueName;
    return this;
  }

  public RoleBuilder WithRealm(Realm? realm)
  {
    _realm = realm;
    return this;
  }

  public RoleBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public RoleBuilder WithCreatedOn(DateTime createdOn)
  {
    _createdOn = createdOn;
    return this;
  }

  public RoleBuilder WithParty(ActingParty? party)
  {
    _party = party;
    return this;
  }

  public RoleBuilder WithDisplayName(string? displayName)
  {
    _displayName = displayName;
    _displayNameSet = true;
    return this;
  }

  public RoleBuilder WithDescription(string? description)
  {
    _description = description;
    _descriptionSet = true;
    return this;
  }

  public RoleBuilder WithCustomAttribute(string key, string value)
  {
    _customAttributes[new Identifier(key)] = new CustomAttributeValue(value);
    _customAttributesSet = true;
    return this;
  }

  public Role Build()
  {
    string uniqueName = _uniqueName ?? _faker.Internet.UserName();
    RealmId? realmId = _realm is null ? null : new RealmId(_realm.Id);
    RoleId roleId = new(realmId, _id ?? Guid.NewGuid());
    Role role = new(roleId, TestValues.UniqueName(uniqueName), _createdOn, _party);
    if (_displayNameSet || _descriptionSet || _customAttributesSet)
    {
      role.Update(
        _displayNameSet ? new Optional<DisplayName>(DisplayName.TryCreate(_displayName)) : null,
        _descriptionSet ? new Optional<Description>(Description.TryCreate(_description)) : null,
        _customAttributesSet ? _customAttributes : null,
        updatedOn: null,
        _party);
    }

    return role;
  }
}
