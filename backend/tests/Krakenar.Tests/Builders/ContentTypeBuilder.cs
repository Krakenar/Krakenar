using Bogus;
using Krakenar.Contracts;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Realms;

namespace Krakenar.Builders;

public class ContentTypeBuilder
{
  private readonly Faker _faker = new();

  private string? _uniqueName;
  private Realm? _realm;
  private Guid? _id;
  private bool _isInvariant;
  private DateTime? _createdOn;
  private ActingParty? _party;
  private bool _displayNameSet;
  private string? _displayName;
  private bool _descriptionSet;
  private string? _description;

  public ContentTypeBuilder WithUniqueName(string uniqueName)
  {
    _uniqueName = uniqueName;
    return this;
  }

  public ContentTypeBuilder WithRealm(Realm? realm)
  {
    _realm = realm;
    return this;
  }

  public ContentTypeBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public ContentTypeBuilder WithIsInvariant(bool isInvariant = true)
  {
    _isInvariant = isInvariant;
    return this;
  }

  public ContentTypeBuilder WithCreatedOn(DateTime createdOn)
  {
    _createdOn = createdOn;
    return this;
  }

  public ContentTypeBuilder WithParty(ActingParty? party)
  {
    _party = party;
    return this;
  }

  public ContentTypeBuilder WithDisplayName(string? displayName)
  {
    _displayName = displayName;
    _displayNameSet = true;
    return this;
  }

  public ContentTypeBuilder WithDescription(string? description)
  {
    _description = description;
    _descriptionSet = true;
    return this;
  }

  public ContentType Build()
  {
    string uniqueName = _uniqueName ?? _faker.Internet.UserName();
    ContentTypeId contentTypeId = new(_realm?.Id, _id ?? Guid.NewGuid());
    ContentType contentType = new(contentTypeId, TestValues.UniqueName(uniqueName), _isInvariant, _createdOn, _party);
    if (_displayNameSet || _descriptionSet)
    {
      contentType.Update(
        isInvariant: null,
        _displayNameSet ? new Optional<DisplayName>(DisplayName.TryCreate(_displayName)) : null,
        _descriptionSet ? new Optional<Description>(Description.TryCreate(_description)) : null,
        updatedOn: null,
        _party);
    }

    return contentType;
  }
}
