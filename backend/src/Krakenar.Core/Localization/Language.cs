using Krakenar.Core.Localization.Events;

namespace Krakenar.Core.Localization;

public sealed class Language : EventSourcing.AggregateRoot
{
  public new LanguageId Id => new(base.Id);

  public bool IsDefault { get; private set; }

  private Locale? _locale = null;
  public Locale Locale => _locale ?? throw new InvalidOperationException("The language has not been initialized.");

  public Language(Locale locale, bool isDefault = false, DateTime? createdOn = null, EventSourcing.ActingParty? party = null)
  {
    Raise(new LanguageCreated(isDefault, locale), createdOn, party);
  }
  private void Handle(LanguageCreated @event)
  {
    IsDefault = @event.IsDefault;

    _locale = @event.Locale;
  }

  public void Delete(DateTime? deletedOn = null, EventSourcing.ActingParty? party = null)
  {
    if (!IsDeleted)
    {
      Raise(new LanguageDeleted(), deletedOn, party);
    }
  }

  public void SetDefault(bool isDefault = true, DateTime? changedOn = null, EventSourcing.ActingParty? party = null)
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

  public void SetLocale(Locale locale, DateTime? changedOn = null, EventSourcing.ActingParty? party = null)
  {
    if (!Locale.Equals(locale))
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
