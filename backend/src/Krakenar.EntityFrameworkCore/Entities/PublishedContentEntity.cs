using Krakenar.Core.Actors;
using Krakenar.Core.Contents.Events;
using Krakenar.EntityFrameworkCore.Projectors;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class PublishedContentEntity
{
  public ContentLocaleEntity? ContentLocale { get; private set; }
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
  public string? PublishedBy { get; private set; }
  public DateTime PublishedOn { get; private set; }

  public PublishedContentEntity(ContentLocaleEntity contentLocale, ContentLocalePublished @event)
  {
    ContentLocale = contentLocale;
    ContentLocaleId = contentLocale.ContentLocaleId;

    ContentType = contentLocale.ContentType;
    ContentTypeId = contentLocale.ContentTypeId;

    Content = contentLocale.Content;
    ContentId = contentLocale.ContentId;

    Language = contentLocale.Language;
    LanguageId = contentLocale.LanguageId;

    Update(contentLocale, @event);
  }

  private PublishedContentEntity()
  {
  }

  public IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = [];
    if (PublishedBy is not null)
    {
      actorIds.Add(new ActorId(PublishedBy));
    }
    return actorIds;
  }

  public void Update(ContentLocaleEntity contentLocale, ContentLocalePublished @event)
  {
    UniqueName = contentLocale.UniqueName;
    UniqueNameNormalized = contentLocale.UniqueNameNormalized;
    DisplayName = contentLocale.DisplayName;
    Description = contentLocale.Description;

    FieldValues = contentLocale.FieldValues;

    Version = contentLocale.Version;
    PublishedBy = @event.GetActorId();
    PublishedOn = @event.OccurredOn.AsUniversalTime();
  }

  public override bool Equals(object? obj) => obj is PublishedContentEntity published && published.ContentLocaleId == ContentLocaleId;
  public override int GetHashCode() => ContentLocaleId.GetHashCode();
  public override string ToString() => $"{DisplayName ?? UniqueName} | {base.ToString()} (ContentLocaleId={ContentLocaleId})";
}
