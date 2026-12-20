namespace Krakenar.Contracts.Roles;

public record UpdateRolePayload
{
  public string? UniqueName { get; set; }
  public Optional<string>? DisplayName { get; set; }
  public Optional<string>? Description { get; set; }

  public Dictionary<string, string>? CustomAttributes { get; set; }
}
