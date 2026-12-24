using Krakenar.Contracts.Settings;

namespace Krakenar.Contracts.Realms;

public record UpdateRealmPayload
{
  public string? UniqueSlug { get; set; }
  public Optional<string>? DisplayName { get; set; }
  public Optional<string>? Description { get; set; }
  public Optional<string>? Url { get; set; }

  public UniqueNameSettingsDto? UniqueNameSettings { get; set; }
  public PasswordSettingsDto? PasswordSettings { get; set; }
  public bool? RequireUniqueEmail { get; set; }
  public bool? RequireConfirmedAccount { get; set; }

  public Dictionary<string, string>? CustomAttributes { get; set; }
}
