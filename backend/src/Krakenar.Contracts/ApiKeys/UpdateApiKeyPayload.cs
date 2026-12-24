namespace Krakenar.Contracts.ApiKeys;

public record UpdateApiKeyPayload
{
  public string? DisplayName { get; set; }
  public Optional<string>? Description { get; set; }

  public Optional<DateTime?>? ExpiresOn { get; set; }

  public Dictionary<string, string>? CustomAttributes { get; set; }
}
