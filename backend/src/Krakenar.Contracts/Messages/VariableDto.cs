namespace Krakenar.Contracts.Messages;

public record VariableDto
{
  public string Key { get; set; } = string.Empty;
  public string Value { get; set; } = string.Empty;

  public VariableDto()
  {
  }

  public VariableDto(KeyValuePair<string, string> pair)
  {
    Key = pair.Key;
    Value = pair.Value;
  }

  public VariableDto(string key, string value)
  {
    Key = key;
    Value = value;
  }
}
