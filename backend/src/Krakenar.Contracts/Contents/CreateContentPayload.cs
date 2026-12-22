namespace Krakenar.Contracts.Contents;

public record CreateContentPayload
{
  public Guid? Id { get; set; }

  public string ContentType { get; set; } = string.Empty;
  public string? Language { get; set; }

  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public Dictionary<string, string> FieldValues { get; set; } = [];

  public CreateContentPayload()
  {
  }

  public CreateContentPayload(string contentType, string uniqueName)
  {
    ContentType = contentType;
    UniqueName = uniqueName;
  }
}
