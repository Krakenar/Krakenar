namespace Krakenar.Contracts.Contents;

public record CreateOrReplaceContentPayload
{
  public string ContentType { get; set; } = string.Empty;

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public Dictionary<string, string> FieldValues { get; set; } = [];

  public CreateOrReplaceContentPayload()
  {
  }

  public CreateOrReplaceContentPayload(string contentType, string uniqueName)
  {
    ContentType = contentType;
    UniqueName = uniqueName;
  }
}
