using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Krakenar.EntityFrameworkCore.Projectors;
using Krakenar.EntityFrameworkCore.Serializers;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class ContentLocaleEntity
{
  public int ContentLocaleId { get; private set; }

  public ContentTypeEntity? ContentType { get; private set; }
  public int ContentTypeId { get; private set; }

  public ContentEntity? Content { get; private set; }
  public int ContentId { get; private set; }

  public LanguageEntity? Language { get; private set; }
  public int? LanguageId { get; private set; }

  public string UniqueName { get; private set; } = string.Empty;
  public string UniqueNameNormalized { get; private set; } = string.Empty;
  public string? DisplayName { get; private set; }
  public string? Description { get; private set; }

  public string? FieldValues { get; private set; }

  public long Version { get; private set; }

  public string? CreatedBy { get; private set; }
  public DateTime CreatedOn { get; private set; }

  public string? UpdatedBy { get; private set; }
  public DateTime UpdatedOn { get; private set; }

  public PublishedContentEntity? PublishedContent { get; private set; }
  public bool IsPublished { get; private set; }
  public long? PublishedVersion { get; private set; }
  public string? PublishedBy { get; private set; }
  public DateTime? PublishedOn { get; private set; }

  public ContentLocaleEntity(ContentEntity content, LanguageEntity? language, ContentLocale locale, DomainEvent @event)
  {
    ContentType = content.ContentType;
    ContentTypeId = content.ContentTypeId;

    Content = content;
    ContentId = content.ContentId;

    Language = language;
    LanguageId = language?.LanguageId;

    CreatedBy = @event.GetActorId();
    CreatedOn = @event.OccurredOn.AsUniversalTime();

    Apply(locale, @event);
  }

  private ContentLocaleEntity()
  {
  }

  public void Apply(ContentLocale locale, DomainEvent @event)
  {
    Apply(@event);

    UniqueName = locale.UniqueName.Value;
    UniqueNameNormalized = locale.UniqueName.Normalized;
    DisplayName = locale.DisplayName?.Value;
    Description = locale.Description?.Value;
    FieldValues = FieldValuesSerializer.Serialize(locale.FieldValues);
  }

  public void Apply(ContentLocalePublished @event)
  {
    Apply((DomainEvent)@event);

    if (PublishedContent is null)
    {
      PublishedContent = new PublishedContentEntity(this, @event);
    }
    else
    {
      PublishedContent.Update(this, @event);
    }

    IsPublished = true;
    PublishedVersion = @event.Version;
    PublishedBy = @event.GetActorId();
    PublishedOn = @event.OccurredOn.AsUniversalTime();
  }

  public void Apply(ContentLocaleUnpublished @event)
  {
    Apply((DomainEvent)@event);

    PublishedContent = null;

    IsPublished = false;
    PublishedVersion = null;
    PublishedBy = null;
    PublishedOn = null;
  }

  private void Apply(DomainEvent @event)
  {
    Version = @event.Version;
    UpdatedBy = @event.GetActorId();
    UpdatedOn = @event.OccurredOn.AsUniversalTime();
  }

  public IReadOnlyCollection<ActorId> GetActorIds(bool skipContent)
  {
    HashSet<ActorId> actorIds = [];
    if (!skipContent && Content is not null)
    {
      actorIds.AddRange(Content.GetActorIds(skipLocales: true));
    }
    if (Language is not null)
    {
      actorIds.AddRange(Language.GetActorIds());
    }
    if (CreatedBy is not null)
    {
      actorIds.Add(new ActorId(CreatedBy));
    }
    if (UpdatedBy is not null)
    {
      actorIds.Add(new ActorId(UpdatedBy));
    }
    if (PublishedBy is not null)
    {
      actorIds.Add(new ActorId(PublishedBy));
    }
    return actorIds;
  }

  public override bool Equals(object? obj) => obj is ContentLocaleEntity locale && locale.ContentLocaleId == ContentLocaleId;
  public override int GetHashCode() => ContentLocaleId.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (ContentLocaleId={ContentLocaleId})";
}
