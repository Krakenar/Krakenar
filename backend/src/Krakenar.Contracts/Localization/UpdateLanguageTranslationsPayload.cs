namespace Krakenar.Contracts.Localization;

public record UpdateLanguageTranslationsPayload
{
  public Dictionary<string, string?> Translations { get; set; } = [];
}
