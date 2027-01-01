using Krakenar.Core.Actors;
using Krakenar.Core.Contents.Events;
using Krakenar.Core.Localization;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Contents;

public sealed class Content : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Content";

  public new ContentId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  private ContentTypeId? _contentTypeId;
  public ContentTypeId ContentTypeId => _contentTypeId ?? throw new InvalidOperationException("The content has not been initialized.");

  private ContentLocale? _invariant;
  private ContentStatus? _invariantStatus;
  public ContentLocale Invariant => _invariant ?? throw new InvalidOperationException("The content has not been initialized.");

  private readonly Dictionary<LanguageId, ContentLocale> _locales = [];
  private readonly Dictionary<LanguageId, ContentStatus> _localeStatuses = [];
  public IReadOnlyDictionary<LanguageId, ContentLocale> Locales => _locales.AsReadOnly();

  public Content() : base()
  {
  }

  public Content(ContentId id, ContentType contentType, ContentLocale invariant, DateTime? createdOn = null, ActingParty? party = null)
    : base(id.StreamId)
  {
    RealmMismatchException.ThrowIfMismatch(this, contentType);

    Raise(new ContentCreated(contentType.Id, invariant), createdOn, party);
  }
  private void Handle(ContentCreated @event)
  {
    _contentTypeId = @event.ContentTypeId;

    _invariant = @event.Invariant;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new ContentDeleted(), deletedOn, party);
    }
  }

  public ContentLocale FindLocale(Language language) => FindLocale(language.Id);
  public ContentLocale FindLocale(LanguageId languageId) => TryGetLocale(languageId)
    ?? throw new InvalidOperationException($"The content locale 'LanguageId={languageId}' was not found.");

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public ContentStatus? GetInvariantStatus() => _invariantStatus;
  public ContentStatus? GetLocaleStatus(Language language) => GetLocaleStatus(language.Id);
  public ContentStatus? GetLocaleStatus(LanguageId languageId) => _localeStatuses.TryGetValue(languageId, out ContentStatus status) ? status : null;
  public ContentStatus? GetStatus(Language? language) => GetStatus(language?.Id);
  public ContentStatus? GetStatus(LanguageId? languageId) => languageId is null ? GetInvariantStatus() : GetLocaleStatus(languageId);

  public bool HasLocale(Language language) => HasLocale(language.Id);
  public bool HasLocale(LanguageId languageId) => _locales.ContainsKey(languageId);

  public bool IsInvariantPublished() => _invariantStatus.HasValue;
  public bool IsLocalePublished(Language language) => IsLocalePublished(language.Id);
  public bool IsLocalePublished(LanguageId languageId) => _localeStatuses.ContainsKey(languageId);
  public bool IsPublished(Language? language) => IsPublished(language?.Id);
  public bool IsPublished(LanguageId? languageId) => languageId is null ? IsInvariantPublished() : IsLocalePublished(languageId);

  public void Publish(DateTime? publishedOn = null, ActingParty? party = null)
  {
    PublishInvariant(publishedOn, party);

    foreach (LanguageId languageId in _locales.Keys)
    {
      PublishLocale(languageId, publishedOn, party);
    }
  }
  public void PublishInvariant(DateTime? publishedOn = null, ActingParty? party = null)
  {
    if (_invariantStatus != ContentStatus.Latest)
    {
      Raise(new ContentLocalePublished(LanguageId: null), publishedOn, party);
    }
  }
  public void PublishLocale(Language language, DateTime? publishedOn = null, ActingParty? party = null) => PublishLocale(language.Id, publishedOn, party);
  public void PublishLocale(LanguageId languageId, DateTime? publishedOn = null, ActingParty? party = null)
  {
    if (!HasLocale(languageId))
    {
      throw new ContentLocaleNotFoundException(this, languageId);
    }
    else if (GetLocaleStatus(languageId) != ContentStatus.Latest)
    {
      Raise(new ContentLocalePublished(languageId), publishedOn, party);
    }
  }
  private void Handle(ContentLocalePublished @event)
  {
    if (@event.LanguageId is null)
    {
      _invariantStatus = ContentStatus.Latest;
    }
    else
    {
      _localeStatuses[@event.LanguageId] = ContentStatus.Latest;
    }
  }

  public void RemoveLocale(Language language, DateTime? removedOn = null, ActingParty? party = null)
    => RemoveLocale(language.Id, removedOn, party);
  public void RemoveLocale(LanguageId languageId, DateTime? removedOn = null, ActingParty? party = null)
  {
    if (!HasLocale(languageId))
    {
      throw new ContentLocaleNotFoundException(this, languageId);
    }

    Raise(new ContentLocaleRemoved(languageId), removedOn, party);
  }
  private void Handle(ContentLocaleRemoved @event)
  {
    _locales.Remove(@event.LanguageId);
    _localeStatuses.Remove(@event.LanguageId);
  }

  public void SetInvariant(ContentLocale invariant, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (_invariant != invariant)
    {
      Raise(new ContentLocaleChanged(LanguageId: null, invariant), changedOn, party);
    }
  }

  public void SetLocale(Language language, ContentLocale locale, DateTime? changedOn = null, ActingParty? party = null)
    => SetLocale(language.Id, locale, changedOn, party);
  public void SetLocale(LanguageId languageId, ContentLocale locale, DateTime? changedOn = null, ActingParty? party = null)
  {
    RealmMismatchException.ThrowIfMismatch(this, languageId);

    ContentLocale? existingLocale = TryGetLocale(languageId);
    if (existingLocale != locale)
    {
      Raise(new ContentLocaleChanged(languageId, locale), changedOn, party);
    }
  }
  private void Handle(ContentLocaleChanged @event)
  {
    if (@event.LanguageId is null)
    {
      _invariant = @event.Locale;

      if (_invariantStatus == ContentStatus.Latest)
      {
        _invariantStatus = ContentStatus.Published;
      }
    }
    else
    {
      _locales[@event.LanguageId] = @event.Locale;

      if (GetLocaleStatus(@event.LanguageId) == ContentStatus.Latest)
      {
        _localeStatuses[@event.LanguageId] = ContentStatus.Published;
      }
    }
  }

  public ContentLocale? TryGetLocale(Language language) => TryGetLocale(language.Id);
  public ContentLocale? TryGetLocale(LanguageId languageId) => _locales.TryGetValue(languageId, out ContentLocale? locale) ? locale : null;

  public void Unpublish(DateTime? unpublishedOn = null, ActingParty? party = null)
  {
    UnpublishInvariant(unpublishedOn, party);

    foreach (LanguageId languageId in _locales.Keys)
    {
      UnpublishLocale(languageId, unpublishedOn, party);
    }
  }
  public void UnpublishInvariant(DateTime? unpublishedOn = null, ActingParty? party = null)
  {
    if (IsInvariantPublished())
    {
      Raise(new ContentLocaleUnpublished(LanguageId: null), unpublishedOn, party);
    }
  }
  public void UnpublishLocale(Language language, DateTime? unpublishedOn = null, ActingParty? party = null) => UnpublishLocale(language.Id, unpublishedOn, party);
  public void UnpublishLocale(LanguageId languageId, DateTime? unpublishedOn = null, ActingParty? party = null)
  {
    if (!HasLocale(languageId))
    {
      throw new ContentLocaleNotFoundException(this, languageId);
    }
    else if (IsLocalePublished(languageId))
    {
      Raise(new ContentLocaleUnpublished(languageId), unpublishedOn, party);
    }
  }
  private void Handle(ContentLocaleUnpublished @event)
  {
    if (@event.LanguageId is null)
    {
      _invariantStatus = null;
    }
    else
    {
      _localeStatuses.Remove(@event.LanguageId);
    }
  }

  public override string ToString() => $"{Invariant.DisplayName?.Value ?? Invariant.UniqueName.Value} | {base.ToString()}";
}
