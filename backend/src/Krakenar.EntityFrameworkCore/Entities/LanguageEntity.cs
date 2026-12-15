using Krakenar.Core;
using Krakenar.Core.Actors;
using Krakenar.Core.Localization;
using Krakenar.Core.Localization.Events;
using Logitar;

namespace Krakenar.EntityFrameworkCore.Entities;

internal sealed class LanguageEntity : AggregateEntity, IRealmScopedEntity
{
  public int LanguageId { get; private set; }

  public RealmEntity? Realm { get; private set; }
  public int? RealmId { get; private set; }
  public Guid Id { get; private set; }

  public bool IsDefault { get; private set; }

  public string Code { get; private set; } = string.Empty;
  public string CodeNormalized { get; private set; } = string.Empty;
  public string DisplayName { get; private set; } = string.Empty;
  public string EnglishName { get; private set; } = string.Empty;
  public string NativeName { get; private set; } = string.Empty;

  public string? Translations { get; private set; }

  public LanguageEntity(LanguageId languageId, int? realmId, LanguageCreated @event) : base(languageId.StreamId, @event)
  {
    RealmId = realmId;
    Id = languageId.EntityId;

    IsDefault = @event.IsDefault;

    SetLocale(@event.Locale);
  }

  private LanguageEntity() : base()
  {
  }

  public void Apply(LanguageDefaultChanged @event)
  {
    base.Apply(@event);

    IsDefault = @event.IsDefault;
  }

  public void Apply(LanguageLocaleChanged @event)
  {
    base.Apply(@event);

    SetLocale(@event.Locale);
  }

  public void Apply(LanguageTranslationsUpdated @event)
  {
    base.Apply(@event);

    Dictionary<string, string> translations = (Translations is null ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(Translations)) ?? [];
    foreach (KeyValuePair<Identifier, TranslationValue?> translation in @event.Translations)
    {
      if (translation.Value is null)
      {
        translations.Remove(translation.Key.Value);
      }
      else
      {
        translations[translation.Key.Value] = translation.Value.Value;
      }
    }
    Translations = translations.Count < 1 ? null : JsonSerializer.Serialize(translations);
  }

  public override IReadOnlyCollection<ActorId> GetActorIds()
  {
    HashSet<ActorId> actorIds = new(base.GetActorIds());
    if (Realm is not null)
    {
      actorIds.AddRange(Realm.GetActorIds());
    }
    return actorIds;
  }

  private void SetLocale(Locale locale)
  {
    Code = locale.Code;
    CodeNormalized = locale.CodeNormalized;
    DisplayName = locale.Culture.DisplayName;
    EnglishName = locale.Culture.EnglishName;
    NativeName = locale.Culture.NativeName;
  }

  public override string ToString() => $"{DisplayName} ({Code}) | {base.ToString()}";
}
