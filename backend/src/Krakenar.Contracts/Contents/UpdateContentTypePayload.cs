namespace Krakenar.Contracts.Contents;

public record UpdateContentTypePayload
{
  public bool? IsInvariant { get; set; }

  public string? UniqueName { get; set; }
  public Optional<string>? DisplayName { get; set; }
  public Optional<string>? Description { get; set; }
}
