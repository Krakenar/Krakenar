using Krakenar.Core.Localization;

namespace Krakenar.Core.Messages;

public interface ITranslator
{
  string Translate(Identifier key);
  string Translate(string key);
}

public class Translator : ITranslator
{
  private readonly Dictionary<string, string> _translations = [];

  public Translator()
  {
  }

  public Translator(IReadOnlyDictionary<Locale, Language> languages, Locale defaultLocale, Locale? targetLocale = null)
  {
    Language? defaultLanguage = languages.GetValueOrDefault(defaultLocale);
    if (defaultLanguage is not null)
    {
      Apply(defaultLanguage);
    }

    Locale? fallbackLocale = targetLocale?.Parent;
    if (fallbackLocale is not null)
    {
      Language? fallbackLanguage = languages.GetValueOrDefault(fallbackLocale);
      if (fallbackLanguage is not null)
      {
        Apply(fallbackLanguage);
      }
    }

    if (targetLocale is not null)
    {
      Language? targetLanguage = languages.GetValueOrDefault(targetLocale);
      if (targetLanguage is not null)
      {
        Apply(targetLanguage);
      }
    }
  }
  private void Apply(Language language)
  {
    foreach (KeyValuePair<Identifier, TranslationValue> translation in language.Translations)
    {
      _translations[translation.Key.Value] = translation.Value.Value;
    }
  }

  public string Translate(Identifier key) => Translate(key.Value);
  public string Translate(string key) => _translations.GetValueOrDefault(key.Trim()) ?? key;
}
