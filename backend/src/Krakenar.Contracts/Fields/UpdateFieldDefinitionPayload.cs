namespace Krakenar.Contracts.Fields;

public record UpdateFieldDefinitionPayload
{
  public bool? IsInvariant { get; set; }
  public bool? IsRequired { get; set; }
  public bool? IsIndexed { get; set; }
  public bool? IsUnique { get; set; }

  public string? UniqueName { get; set; }
  public Optional<string>? DisplayName { get; set; }
  public Optional<string>? Description { get; set; }
  public Optional<string>? Placeholder { get; set; }
}
