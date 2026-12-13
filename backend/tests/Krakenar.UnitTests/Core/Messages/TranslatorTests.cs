using Krakenar.Core.Localization;

namespace Krakenar.Core.Messages;

[Trait(Traits.Category, Categories.Unit)]
public class TranslatorTests
{
  [Fact(DisplayName = "Translate: it should return the key when no translations are configured.")]
  public void Given_EmptyTranslator_When_Translate_Then_KeyReturned()
  {
    Translator translator = new();

    Assert.Equal("Greeting", translator.Translate("Greeting"));
    Assert.Equal("Greeting", translator.Translate(new Identifier("Greeting")));
  }

  [Fact(DisplayName = "ctor: it should apply default, fallback parent, then target locale translations.")]
  public void Given_Languages_When_Constructed_Then_TargetOverridesFallbackAndDefault()
  {
    Language english = new(LanguageId.NewId(null), new Locale("en"), isDefault: true);
    english.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [new Identifier("Greeting")] = new TranslationValue("Hello"),
      [new Identifier("Farewell")] = new TranslationValue("Goodbye")
    });

    Language french = new(LanguageId.NewId(null), new Locale("fr"));
    french.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [new Identifier("Greeting")] = new TranslationValue("Bonjour")
    });

    Language frenchCanada = new(LanguageId.NewId(null), new Locale("fr-CA"));
    frenchCanada.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [new Identifier("Greeting")] = new TranslationValue("Bonjour du Canada")
    });

    Dictionary<Locale, Language> languages = new()
    {
      [english.Locale] = english,
      [french.Locale] = french,
      [frenchCanada.Locale] = frenchCanada
    };

    Translator translator = new(languages, english.Locale, frenchCanada.Locale);

    Assert.Equal("Bonjour du Canada", translator.Translate("Greeting"));
    Assert.Equal("Bonjour du Canada", translator.Translate("  Greeting  "));
    Assert.Equal("Goodbye", translator.Translate("Farewell"));
    Assert.Equal("  Missing  ", translator.Translate("  Missing  "));
  }

  [Fact(DisplayName = "ctor: it should use only the default language when target locale is null.")]
  public void Given_NullTarget_When_Constructed_Then_DefaultTranslationsUsed()
  {
    Language english = new(LanguageId.NewId(null), new Locale("en"), isDefault: true);
    english.UpdateTranslations(new Dictionary<Identifier, TranslationValue?>
    {
      [new Identifier("Greeting")] = new TranslationValue("Hello")
    });

    Translator translator = new(new Dictionary<Locale, Language> { [english.Locale] = english }, english.Locale);

    Assert.Equal("Hello", translator.Translate("Greeting"));
  }

  [Fact(DisplayName = "ctor: it should ignore missing languages for default, parent, or target locales.")]
  public void Given_MissingLanguages_When_Constructed_Then_NoThrow()
  {
    Locale target = new("fr-CA");
    Translator translator = new(new Dictionary<Locale, Language>(), new Locale("en"), target);

    Assert.Equal("Greeting", translator.Translate("Greeting"));
  }
}
