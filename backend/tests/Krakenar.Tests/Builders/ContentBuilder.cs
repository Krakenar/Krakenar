using Bogus;
using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;

namespace Krakenar.Builders;

public class ContentBuilder
{
  private readonly Faker _faker = new();

  private ContentType? _contentType;
  private Language? _language;
  private string? _uniqueName;
  private Guid? _id;
  private DateTime? _createdOn;
  private ActingParty? _party;
  private bool _displayNameSet;
  private string? _displayName;
  private bool _descriptionSet;
  private string? _description;

  public ContentBuilder WithContentType(ContentType contentType)
  {
    _contentType = contentType;
    return this;
  }

  public ContentBuilder WithLanguage(Language? language)
  {
    _language = language;
    return this;
  }

  public ContentBuilder WithUniqueName(string uniqueName)
  {
    _uniqueName = uniqueName;
    return this;
  }

  public ContentBuilder WithId(Guid id)
  {
    _id = id;
    return this;
  }

  public ContentBuilder WithCreatedOn(DateTime createdOn)
  {
    _createdOn = createdOn;
    return this;
  }

  public ContentBuilder WithParty(ActingParty? party)
  {
    _party = party;
    return this;
  }

  public ContentBuilder WithDisplayName(string? displayName)
  {
    _displayName = displayName;
    _displayNameSet = true;
    return this;
  }

  public ContentBuilder WithDescription(string? description)
  {
    _description = description;
    _descriptionSet = true;
    return this;
  }

  public Content Build()
  {
    ContentType contentType = _contentType ?? new ContentTypeBuilder()
      .WithUniqueName(_faker.Internet.UserName())
      .WithIsInvariant(_language is null)
      .Build();

    string uniqueName = _uniqueName ?? _faker.Internet.UserName();
    DisplayName? displayName = _displayNameSet ? DisplayName.TryCreate(_displayName) : null;
    Description? description = _descriptionSet ? Description.TryCreate(_description) : null;
    ContentLocale locale = new(TestValues.UniqueName(uniqueName), displayName, description);

    ContentId contentId = new(contentType.RealmId, _id ?? Guid.NewGuid());
    Content content = new(contentId, contentType, locale, _createdOn, _party);
    if (_language is not null)
    {
      content.SetLocale(_language, locale, _createdOn, _party);
    }

    return content;
  }
}
