using Krakenar.Core.Localization.Events;

namespace Krakenar.Core.Localization;

[Trait(Traits.Category, Categories.Unit)]
public class LanguageTests
{
  [Theory(DisplayName = "Constructor: it should create a language and raise LanguageCreated.")]
  [InlineData(false)]
  [InlineData(true)]
  public void Given_ValidArguments_When_Constructed_Then_LanguageCreated(bool isDefault)
  {
    Locale locale = new("en");
    DateTime createdOn = new(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

    Language language = new(LanguageId.NewId(realmId: null), locale, isDefault, createdOn);

    Assert.Equal(locale, language.Locale);
    Assert.Equal(isDefault, language.IsDefault);
    Assert.False(language.IsDeleted);
    Assert.Equal(1, language.Version);
    Assert.Equal(createdOn, language.CreatedOn);
    Assert.Equal(createdOn, language.UpdatedOn);

    LanguageCreated @event = Assert.IsType<LanguageCreated>(Assert.Single(language.Changes));
    Assert.Equal(isDefault, @event.IsDefault);
    Assert.Equal(locale, @event.Locale);
  }

  [Fact(DisplayName = "Delete: it should delete the language and raise LanguageDeleted.")]
  public void Given_NotDeleted_When_Delete_Then_Deleted()
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("fr"));
    language.ClearChanges();
    DateTime deletedOn = new(2026, 12, 9, 13, 0, 0, DateTimeKind.Utc);

    language.Delete(deletedOn);

    Assert.True(language.IsDeleted);
    Assert.Equal(2, language.Version);
    Assert.Equal(deletedOn, language.UpdatedOn);
    Assert.IsType<LanguageDeleted>(Assert.Single(language.Changes));
  }

  [Fact(DisplayName = "Delete: it should be a no-op when the language is already deleted.")]
  public void Given_AlreadyDeleted_When_Delete_Then_NoChanges()
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("fr"));
    language.Delete();
    language.ClearChanges();

    language.Delete();

    Assert.True(language.IsDeleted);
    Assert.Equal(2, language.Version);
    Assert.Empty(language.Changes);
  }

  [Theory(DisplayName = "SetDefault: it should update IsDefault and raise LanguageDefaultChanged when the value changes.")]
  [InlineData(false, true)]
  [InlineData(true, false)]
  public void Given_DifferentDefault_When_SetDefault_Then_Updated(bool initial, bool next)
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("en-CA"), initial);
    language.ClearChanges();
    DateTime changedOn = new(2026, 12, 9, 14, 0, 0, DateTimeKind.Utc);

    language.SetDefault(next, changedOn);

    Assert.Equal(next, language.IsDefault);
    Assert.Equal(2, language.Version);
    Assert.Equal(changedOn, language.UpdatedOn);

    LanguageDefaultChanged @event = Assert.IsType<LanguageDefaultChanged>(Assert.Single(language.Changes));
    Assert.Equal(next, @event.IsDefault);
  }

  [Theory(DisplayName = "SetDefault: it should not raise an event when IsDefault is unchanged.")]
  [InlineData(false)]
  [InlineData(true)]
  public void Given_SameDefault_When_SetDefault_Then_NoChanges(bool isDefault)
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("en-CA"), isDefault);
    language.ClearChanges();

    language.SetDefault(isDefault);

    Assert.Equal(isDefault, language.IsDefault);
    Assert.Equal(1, language.Version);
    Assert.Empty(language.Changes);
  }

  [Fact(DisplayName = "SetLocale: it should update the locale and raise LanguageLocaleChanged.")]
  public void Given_DifferentLocale_When_SetLocale_Then_Updated()
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("en"));
    language.ClearChanges();
    Locale nextLocale = new("fr-CA");
    DateTime changedOn = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);

    language.SetLocale(nextLocale, changedOn);

    Assert.Equal(nextLocale, language.Locale);
    Assert.Equal(2, language.Version);
    Assert.Equal(changedOn, language.UpdatedOn);

    LanguageLocaleChanged @event = Assert.IsType<LanguageLocaleChanged>(Assert.Single(language.Changes));
    Assert.Equal(nextLocale, @event.Locale);
  }

  [Fact(DisplayName = "SetLocale: it should not raise an event when the locale is equal.")]
  public void Given_EqualLocale_When_SetLocale_Then_NoChanges()
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("fr-CA"));
    language.ClearChanges();

    language.SetLocale(new Locale("fr-CA"));

    Assert.Equal(1, language.Version);
    Assert.Empty(language.Changes);
  }

  [Fact(DisplayName = "UpdateTranslations: it should add, update, and remove translations and raise LanguageTranslationsUpdated.")]
  public void Given_TranslationChanges_When_UpdateTranslations_Then_Updated()
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("en"));
    Identifier keepKey = new("Keep");
    Identifier updateKey = new("Update");
    Identifier removeKey = new("Remove");
    Identifier addKey = new("Add");
    Identifier missingRemoveKey = new("Missing");

    language.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [keepKey] = new("Same"),
      [updateKey] = new("Old"),
      [removeKey] = new("ToDelete")
    });
    language.ClearChanges();

    DateTime updatedOn = new(2026, 12, 10, 16, 0, 0, DateTimeKind.Utc);
    language.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [keepKey] = new("Same"),
      [updateKey] = new("New"),
      [removeKey] = null,
      [addKey] = new("Added"),
      [missingRemoveKey] = null
    }, updatedOn);

    Assert.Equal(3, language.Version);
    Assert.Equal(updatedOn, language.UpdatedOn);
    Assert.Equal(3, language.Translations.Count);
    Assert.Equal(new TranslationValue("Same"), language.Translations[keepKey]);
    Assert.Equal(new TranslationValue("New"), language.Translations[updateKey]);
    Assert.Equal(new TranslationValue("Added"), language.Translations[addKey]);
    Assert.False(language.Translations.ContainsKey(removeKey));

    LanguageTranslationsUpdated @event = Assert.IsType<LanguageTranslationsUpdated>(Assert.Single(language.Changes));
    Assert.Equal(3, @event.Translations.Count);
    Assert.Equal(new TranslationValue("New"), @event.Translations[updateKey]);
    Assert.Null(@event.Translations[removeKey]);
    Assert.Equal(new TranslationValue("Added"), @event.Translations[addKey]);
  }

  [Fact(DisplayName = "UpdateTranslations: it should not raise an event when there are no effective changes.")]
  public void Given_NoEffectiveChanges_When_UpdateTranslations_Then_NoChanges()
  {
    Language language = new(LanguageId.NewId(realmId: null), new Locale("en"));
    Identifier existingKey = new("Greeting");
    language.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [existingKey] = new("Hello")
    });
    language.ClearChanges();

    language.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [existingKey] = new("Hello"),
      [new Identifier("Unknown")] = null
    });

    Assert.Equal(2, language.Version);
    Assert.Empty(language.Changes);
  }

  [Fact(DisplayName = "ToString: it should include the locale and stream identifier.")]
  public void Given_Language_When_ToString_Then_FormattedString()
  {
    Locale locale = new("en-US");
    Language language = new(LanguageId.NewId(realmId: null), locale);

    string result = language.ToString();

    Assert.StartsWith($"{locale} | ", result);
    Assert.Contains(typeof(Language).FullName!, result);
  }
}
