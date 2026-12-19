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

  public ContentTypeId ContentTypeId { get; private set; } = null!;

  private ContentLocale? _invariant = null;
  public ContentLocale Invariant => _invariant ?? throw new InvalidOperationException("The content has not been initialized.");

  private readonly Dictionary<LanguageId, ContentLocale> _locales = [];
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
    ContentTypeId = @event.ContentTypeId;

    _invariant = @event.Invariant;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new ContentDeleted(), deletedOn, party);
    }
  }

  public ContentLocale FindLocale(LanguageId languageId) => TryGetLocale(languageId)
    ?? throw new InvalidOperationException($"The content locale 'LanguageId={languageId}' could not be found.");

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public bool HasLocale(LanguageId languageId) => _locales.ContainsKey(languageId);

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
    }
    else
    {
      _locales[@event.LanguageId] = @event.Locale;
    }
  }

  public ContentLocale? TryGetLocale(LanguageId languageId) => _locales.TryGetValue(languageId, out ContentLocale? locale) ? locale : null;

  public override string ToString() => $"{Invariant.DisplayName?.Value ?? Invariant.UniqueName.Value} | {base.ToString()}";
}
