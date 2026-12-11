namespace Krakenar.Contracts.Localization;

public record TranslationDto
{
  public string Key { get; set; } = string.Empty;
  public string Value { get; set; } = string.Empty;

  public TranslationDto()
  {
  }

  public TranslationDto(KeyValuePair<string, string> pair)
  {
    Key = pair.Key;
    Value = pair.Value;
  }

  public TranslationDto(string key, string value)
  {
    Key = key;
    Value = value;
  }
}
