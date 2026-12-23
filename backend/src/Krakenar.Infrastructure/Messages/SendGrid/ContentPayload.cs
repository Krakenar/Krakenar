namespace Krakenar.Infrastructure.Messages.SendGrid;

public record ContentPayload
{
  [JsonPropertyName("type")]
  public string Type { get; set; } = string.Empty;

  [JsonPropertyName("value")]
  public string Value { get; set; } = string.Empty;

  public ContentPayload()
  {
  }

  public ContentPayload(string type, string value)
  {
    Type = type;
    Value = value;
  }
}
