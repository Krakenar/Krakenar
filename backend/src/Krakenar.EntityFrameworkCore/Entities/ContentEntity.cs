using Krakenar.Core.Actors;
using Krakenar.Core.Contents;
using Krakenar.Core.Contents.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class ContentEntity : AggregateEntity, IRealmScopedEntity
{
  public int ContentId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public ContentTypeEntity? ContentType { get; private set; }
  public int ContentTypeId { get; private set; }

  public List<ContentLocaleEntity> Locales { get; private set; } = [];

  public ContentEntity(ContentId contentId, ContentTypeEntity contentType, ContentCreated @event)
    : base(contentId.StreamId, @event)
  {
    Realm = contentType.Realm;
    RealmId = contentType.RealmId;
    Id = contentId.EntityId;

    ContentType = contentType;
    ContentTypeId = contentType.ContentTypeId;

    Locales.Add(new ContentLocaleEntity(this, language: null, @event.Invariant, @event));
  }

  private ContentEntity() : base()
  {
  }

  public ContentLocaleEntity Apply(LanguageEntity? language, ContentLocaleChanged @event)
  {
    base.Apply(@event);

    ContentLocaleEntity? locale = Locales.SingleOrDefault(x => Equals(x.LanguageId, language?.LanguageId));
    if (locale is null)
    {
      locale = new ContentLocaleEntity(this, language, @event.Locale, @event);
      Locales.Add(locale);
    }
    else
    {
      locale.Apply(@event.Locale, @event);
    }
    return locale;
  }

  public ContentLocaleEntity? Apply(ContentLocalePublished @event)
  {
    base.Apply(@event);

    ContentLocaleEntity? locale = Locales.SingleOrDefault(x => x.Language?.StreamId == @event.LanguageId?.Value);
    locale?.Apply(@event);
    return locale;
  }

  public ContentLocaleEntity? Apply(ContentLocaleRemoved @event)
  {
    base.Apply(@event);

    ContentLocaleEntity? locale = Locales.SingleOrDefault(x => x.Language is not null && x.Language.StreamId == @event.LanguageId.Value);
    if (locale is not null)
    {
      Locales.Remove(locale);
    }
    return locale;
  }

  public ContentLocaleEntity? Apply(ContentLocaleUnpublished @event)
  {
    base.Apply(@event);

    ContentLocaleEntity? locale = Locales.SingleOrDefault(x => x.Language?.StreamId == @event.LanguageId?.Value);
    locale?.Apply(@event);
    return locale;
  }

  public override IReadOnlyCollection<ActorId> GetActorIds() => GetActorIds(skipLocales: false);
  public IReadOnlyCollection<ActorId> GetActorIds(bool skipLocales)
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    if (ContentType is not null)
    {
      actorIds.AddRange(ContentType.GetActorIds());
    }
    if (!skipLocales)
    {
      foreach (ContentLocaleEntity locale in Locales)
      {
        actorIds.AddRange(locale.GetActorIds(skipContent: true));
      }
    }
    return actorIds;
  }

  public override string ToString()
  {
    ContentLocaleEntity? invariant = Locales.SingleOrDefault(locale => locale.Language is null);
    return invariant is null ? base.ToString() : $"{invariant.DisplayName ?? invariant.UniqueName} | {base.ToString()}";
  }
}
