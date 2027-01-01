using Krakenar.Contracts.Actors;
using Krakenar.Contracts.Contents;
using Krakenar.Contracts.Fields;
using Krakenar.Contracts.Fields.Settings;
using Krakenar.Contracts.Localization;
using Krakenar.Core.Actors;
using Krakenar.Core.Fields;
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

  public static PublishedContentTypeDto ToContentType(ContentTypeEntity source)
  {
    PublishedContentTypeDto destination = new()
    {
      Id = source.Id,
      IsInvariant = source.IsInvariant,
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      FieldCount = source.FieldCount
    };

    foreach (FieldDefinitionEntity field in source.Fields)
    {
      destination.Fields.Add(ToFieldDefinition(field));
    }

    return destination;
  }

  public static PublishedFieldDefinitionDto ToFieldDefinition(FieldDefinitionEntity source)
  {
    FieldTypeEntity fieldType = source.FieldType ?? throw new ArgumentException("The field type is required.", nameof(source));
    return new PublishedFieldDefinitionDto
    {
      Id = source.Id,
      Order = source.Order,
      FieldType = ToFieldType(fieldType),
      IsInvariant = source.IsInvariant,
      IsRequired = source.IsRequired,
      IsIndexed = source.IsIndexed,
      IsUnique = source.IsUnique,
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      Placeholder = source.Placeholder
    };
  }

  public static PublishedFieldTypeDto ToFieldType(FieldTypeEntity source)
  {
    PublishedFieldTypeDto destination = new()
    {
      Id = source.Id,
      UniqueName = source.UniqueName,
      DisplayName = source.DisplayName,
      Description = source.Description,
      DataType = source.DataType
    };

    if (source.Settings is not null)
    {
      switch (source.DataType)
      {
        case DataType.Boolean:
          destination.Boolean = JsonSerializer.Deserialize<BooleanSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Boolean settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.DateTime:
          DateTimeSettingsDto dateTime = JsonSerializer.Deserialize<DateTimeSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The DateTime settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          dateTime.MinimumValue = dateTime.MinimumValue?.AsUniversalTime();
          dateTime.MaximumValue = dateTime.MaximumValue?.AsUniversalTime();
          destination.DateTime = dateTime;
          break;
        case DataType.Number:
          destination.Number = JsonSerializer.Deserialize<NumberSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Number settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.RelatedContent:
          destination.RelatedContent = JsonSerializer.Deserialize<RelatedContentSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The RelatedContent settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.RichText:
          destination.RichText = JsonSerializer.Deserialize<RichTextSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The RichText settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.Select:
          destination.Select = JsonSerializer.Deserialize<SelectSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Select settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.String:
          destination.String = JsonSerializer.Deserialize<StringSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The String settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        case DataType.Tags:
          destination.Tags = JsonSerializer.Deserialize<TagsSettingsDto>(source.Settings)
            ?? throw new InvalidOperationException($"The Tags settings for field type 'StreamId={source.StreamId}' could not be deserialized.");
          break;
        default:
          throw new DataTypeNotSupportedException(source.DataType);
      }
    }

    return destination;
  }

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
