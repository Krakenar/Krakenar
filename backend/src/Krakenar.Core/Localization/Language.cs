using Krakenar.Core.Actors;
using Krakenar.Core.Localization.Events;
using Krakenar.Core.Realms;

namespace Krakenar.Core.Localization;

public sealed class Language : AggregateRoot, IEntityProvider
{
  public const string EntityType = "Language";

  public new LanguageId Id => new(base.Id);
  public RealmId? RealmId => Id.RealmId;
  public Guid EntityId => Id.EntityId;

  public bool IsDefault { get; private set; }

  private Locale? _locale = null;
  public Locale Locale => _locale ?? throw new InvalidOperationException("The language has not been initialized.");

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

  public override string ToString() => $"{Locale} | {base.ToString()}";
}
