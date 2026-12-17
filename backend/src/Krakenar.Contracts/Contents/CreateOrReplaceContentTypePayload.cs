namespace Krakenar.Contracts.Contents;

public record CreateOrReplaceContentTypePayload
{
  public bool IsInvariant { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public CreateOrReplaceContentTypePayload()
  {
  }

  public CreateOrReplaceContentTypePayload(string uniqueName, bool isInvariant = false)
  {
    UniqueName = uniqueName;
    IsInvariant = isInvariant;
  }
}
