namespace Krakenar.Contracts.ApiKeys;

public record CreateOrReplaceApiKeyPayload
{
  public string DisplayName { get; set; } = string.Empty;
  public string? Description { get; set; }

  public DateTime? ExpiresOn { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public CreateOrReplaceApiKeyPayload()
  {
  }

  public CreateOrReplaceApiKeyPayload(string displayName)
  {
    DisplayName = displayName;
  }
}
