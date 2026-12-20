namespace Krakenar.Contracts.Roles;

public record CreateOrReplaceRolePayload
{
  public string UniqueName { get; set; } = string.Empty;
  public string? DisplayName { get; set; }
  public string? Description { get; set; }

  public Dictionary<string, string> CustomAttributes { get; set; } = [];

  public CreateOrReplaceRolePayload()
  {
  }

  public CreateOrReplaceRolePayload(string uniqueName)
  {
    UniqueName = uniqueName;
  }
}
