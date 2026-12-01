namespace Krakenar.Contracts;

public record CustomAttributeDto
{
  public string Key { get; set; } = string.Empty;
  public string Value { get; set; } = string.Empty;

  public CustomAttributeDto()
  {
  }

  public CustomAttributeDto(KeyValuePair<string, string> pair)
  {
    Key = pair.Key;
    Value = pair.Value;
  }

  public CustomAttributeDto(string key, string value)
  {
    Key = key;
    Value = value;
  }
}
