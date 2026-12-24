namespace Krakenar.Contracts.Contents;

public record SaveContentLocalePayload
{
  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public Dictionary<string, string> FieldValues { get; set; } = [];

  public SaveContentLocalePayload()
  {
  }

  public SaveContentLocalePayload(string uniqueName)
  {
    UniqueName = uniqueName;
  }
}
