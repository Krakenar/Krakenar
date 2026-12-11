namespace Krakenar.Contracts.Localization;

public record UpdateLanguageTranslationsPayload
{
  public List<TranslationUpdate> Translations { get; set; } = [];
}
