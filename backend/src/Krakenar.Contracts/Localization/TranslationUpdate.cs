namespace Krakenar.Contracts.Localization;

public record TranslationUpdate
{
  public string Key { get; set; } = string.Empty;
  public string? Value { get; set; }

  public TranslationUpdate()
  {
  }

  public TranslationUpdate(KeyValuePair<string, string> pair)
  {
    Key = pair.Key;
    Value = pair.Value;
  }

  public TranslationUpdate(string key, string? value = null)
  {
    Key = key;
    Value = value;
  }
}
