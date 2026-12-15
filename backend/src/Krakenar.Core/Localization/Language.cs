using Krakenar.Core.Actors;
using Krakenar.Core.Localization.Events;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Localization;

public sealed class Language : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Language";

  public new LanguageId Id => new(base.Id);
  public StreamId StreamId => Id.StreamId;
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  public bool IsDefault { get; private set; }

  private Locale? _locale = null;
  public Locale Locale => _locale ?? throw new InvalidOperationException("The language has not been initialized.");

  private readonly Dictionary<Identifier, TranslationValue> _translations = [];
  public IReadOnlyDictionary<Identifier, TranslationValue> Translations => _translations.AsReadOnly();

  public Language() : base()
  {
  }

  public Language(LanguageId languageId, Locale locale, bool isDefault = false, DateTime? createdOn = null, ActingParty? party = null)
    : base(languageId.StreamId)
  {
    Raise(new LanguageCreated(isDefault, locale), createdOn, party);
  }
  private void Handle(LanguageCreated @event)
  {
    IsDefault = @event.IsDefault;

    _locale = @event.Locale;
  }

  public void Delete(DateTime? deletedOn = null, ActingParty? party = null)
  {
    if (IsDefault)
    {
      throw new CannotDeleteDefaultLanguageException(this);
    }

    if (!IsDeleted)
    {
      Raise(new LanguageDeleted(), deletedOn, party);
    }
  }

  public EntityKey GetEntityKey() => new(EntityType, EntityId, RealmId);

  public void SetDefault(bool isDefault = true, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (IsDefault != isDefault)
    {
      Raise(new LanguageDefaultChanged(isDefault), changedOn, party);
    }
  }
  private void Handle(LanguageDefaultChanged @event)
  {
    IsDefault = @event.IsDefault;
  }

  public void SetLocale(Locale locale, DateTime? changedOn = null, ActingParty? party = null)
  {
    if (!Equals(Locale, locale))
    {
      Raise(new LanguageLocaleChanged(locale), changedOn, party);
    }
  }
  private void Handle(LanguageLocaleChanged èvent)
  {
    _locale = èvent.Locale;
  }

  public void UpdateTranslations(IReadOnlyDictionary<Identifier, TranslationValue?> translations, DateTime? updatedOn = null, ActingParty? party = null)
  {
    Dictionary<Identifier, TranslationValue?> changes = new(capacity: translations.Count);
    foreach (KeyValuePair<Identifier, TranslationValue?> translation in translations)
    {
      if (translation.Value is null)
      {
        if (_translations.ContainsKey(translation.Key))
        {
          changes[translation.Key] = translation.Value;
        }
      }
      else if (!_translations.TryGetValue(translation.Key, out TranslationValue? existingValue) || !Equals(existingValue, translation.Value))
      {
        changes[translation.Key] = translation.Value;
      }
    }

    if (changes.Count > 0)
    {
      Raise(new LanguageTranslationsUpdated(changes.AsReadOnly()), updatedOn, party);
    }
  }
  private void Handle(LanguageTranslationsUpdated @event)
  {
    foreach (KeyValuePair<Identifier, TranslationValue?> translation in @event.Translations)
    {
      if (translation.Value is null)
      {
        _translations.Remove(translation.Key);
      }
      else
      {
        _translations[translation.Key] = translation.Value;
      }
    }
  }

  public override string ToString() => $"{Locale} | {base.ToString()}";
}
