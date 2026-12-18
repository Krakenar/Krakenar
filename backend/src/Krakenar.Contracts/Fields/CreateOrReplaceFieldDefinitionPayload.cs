namespace Krakenar.Contracts.Fields;

public record CreateOrReplaceFieldDefinitionPayload
{
  public string FieldType { get; set; } = string.Empty;

  public bool IsInvariant { get; set; }
  public bool IsRequired { get; set; }
  public bool IsIndexed { get; set; }
  public bool IsUnique { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }
  public string? Placeholder { get; set; }

  public CreateOrReplaceFieldDefinitionPayload()
  {
  }

  public CreateOrReplaceFieldDefinitionPayload(string fieldType, string uniqueName)
  {
    FieldType = fieldType;
    UniqueName = uniqueName;
  }
}
