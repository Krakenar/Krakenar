namespace Krakenar.Contracts;

public record CustomIdentifierDto
{
  public string Key { get; set; } = string.Empty;
  public string Value { get; set; } = string.Empty;

  public CustomIdentifierDto()
  {
  }

  public CustomIdentifierDto(KeyValuePair<string, string> pair)
  {
    Key = pair.Key;
    Value = pair.Value;
  }

  public CustomIdentifierDto(string key, string value)
  {
    Key = key;
    Value = value;
  }
}
