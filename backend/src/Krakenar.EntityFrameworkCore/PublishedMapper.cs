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

  public PublishedContentDto ToPublishedContent(IEnumerable<PublishedContentEntity> sources)
  {
    PublishedContentDto destination = new();

    // TODO(fpion): ContentType

    HashSet<Guid> ids = new(capacity: sources.Count());
    foreach (PublishedContentEntity source in sources)
    {
      ContentEntity content = source.Content ?? throw new ArgumentException("The content is required.", nameof(sources));
      ids.Add(content.Id);

      PublishedContentLocaleDto locale = ToPublishedContentLocale(source);
      if (source.LanguageId.HasValue)
      {
        destination.Locales.Add(locale);
      }
      else
      {
        destination.Invariant = locale;
      }
    }
    destination.Id = ids.Single();

    return destination;
  }

  public PublishedContentLocaleDto ToPublishedContentLocale(PublishedContentEntity source)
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

    // TODO(fpion): Content

    if (source.Language is not null)
    {
      destination.Language = ToPublishedLanguage(source.Language);
    }
    else if (source.LanguageId.HasValue)
    {
      throw new ArgumentException("The language is required.", nameof(source));
    }

    return destination;
  }

  public static PublishedLanguageDto ToPublishedLanguage(LanguageEntity source)
  {
    PublishedLanguageDto destination = new()
    {
      Id = source.Id,
      IsDefault = source.IsDefault,
      Locale = new LocaleDto(source.Code)
    };

    return destination;
  }

  private ActorDto FindActor(string? value) => FindActor(value is null ? null : new ActorId(value));
  private ActorDto FindActor(ActorId? id) => TryFindActor(id) ?? _system;
  private ActorDto? TryFindActor(string? value) => TryFindActor(value is null ? null : new ActorId(value));
  private ActorDto? TryFindActor(ActorId? id) => id is null ? null : _actors.GetValueOrDefault(id);
}
