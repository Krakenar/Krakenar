using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Actors;
using Krakenar.EntityFrameworkCore.Entities;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore;

internal sealed class PublishedMapper
{
  private readonly Dictionary<ActorId, ActorDto> _actors = [];
  private readonly ActorDto _system = new();

  public PublishedMapper()
  {
  }

  public PublishedMapper(IEnumerable<KeyValuePair<ActorId, ActorDto>> actors)
  {
    foreach (KeyValuePair<ActorId, ActorDto> actor in actors)
    {
      _actors[actor.Key] = actor.Value;
    }
    _actors[ActorId.System] = _system;
  }

  public PublishedContentDto ToContent(IEnumerable<PublishedContentEntity> sources, bool mapLocales)
  {
    PublishedContentDto destination = new();

    ContentEntity content;
    Dictionary<Guid, ContentEntity> contents = new(capacity: sources.Count());
    foreach (PublishedContentEntity source in sources)
    {
      content = source.Content ?? throw new ArgumentException("The content is required.", nameof(sources));
      contents[content.Id] = content;

      if (mapLocales)
      {
        PublishedContentLocaleDto locale = ToContentLocale(source, mapContent: false);
        if (source.LanguageId.HasValue)
        {
          destination.Locales.Add(locale);
        }
        else
        {
          destination.Invariant = locale;
        }
      }
    }
    content = contents.Values.Single();
    destination.Id = content.Id;

    ContentTypeEntity contentType = content.ContentType ?? throw new ArgumentException("The content type is required.");
    destination.ContentType = ToContentType(contentType);

    return destination;
  }

  public PublishedContentLocaleDto ToContentLocale(PublishedContentEntity source, bool mapContent)
  {
    PublishedContentLocaleDto destination = new()
    {
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      FieldValues = FieldValuesSerializer.Deserialize(source.FieldValues),
      Version = source.Version,
      PublishedBy = FindActor(source.PublishedBy),
      PublishedOn = source.PublishedOn.AsUniversalTime()
    };

    if (mapContent)
    {
      destination.Content = ToContent([source], mapLocales: false);
    }

    if (source.Language is not null)
    {
      destination.Language = ToLanguage(source.Language);
    }
    else if (source.LanguageId.HasValue)
    {
      throw new ArgumentException("The language is required.", nameof(source));
    }

    return destination;
  }

  public static PublishedContentTypeDto ToContentType(ContentTypeEntity source) => new()
  {
    Id = source.Id,
    IsInvariant = source.IsInvariant,
    UniqueName = source.UniqueName,
    DisplayName = source.DisplayName,
    Description = source.Description
  };

  public static PublishedLanguageDto ToLanguage(LanguageEntity source) => new()
  {
    Id = source.Id,
    IsDefault = source.IsDefault,
    Locale = new LocaleDto(source.Code)
  };

  private ActorDto FindActor(string? value) => FindActor(value is null ? null : new ActorId(value));
  private ActorDto FindActor(ActorId? id) => TryFindActor(id) ?? _system;
  private ActorDto? TryFindActor(string? value) => TryFindActor(value is null ? null : new ActorId(value));
  private ActorDto? TryFindActor(ActorId? id) => id is null ? null : _actors.GetValueOrDefault(id);
}
